using System.Linq.Expressions;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>
/// La caja del Punto de venta. No lleva cuentas propias: lee lo que cada cobro, devolución y anulación ya movió en Caja
/// desde el último cierre de hoy (o desde el comienzo del día), por forma de pago. Lo único que alguien escribe es la
/// base (el efectivo con que se abre), quién tiene la caja y los retiros (quién sacó plata y para qué). Cerrar guarda eso y esas cuentas para imprimirlas y la caja
/// vuelve a empezar. Si un día nadie la cerró, ese turno queda pendiente y se cierra aparte, hasta el final de su día.
/// </summary>
public class CierreCajaServicio : ICierreCajaServicio
{
    private const string Recurso = "El cierre de caja";
    /// <summary>Hasta cuántos días atrás se avisa de un turno sin cerrar.</summary>
    private const int DiasPendientes = 7;

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;
    private readonly IVentaServicio _ventas;
    private readonly ICajaVentas _caja;

    public CierreCajaServicio(AlimiaDbContext contexto, IHttpContextAccessor http, IVentaServicio ventas, ICajaVentas caja)
    {
        _contexto = contexto;
        _http = http;
        _ventas = ventas;
        _caja = caja;
    }

    private int UsuarioId => (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User.UsuarioId();

    public async Task<CajaAbiertaDto> CajaAbiertaAsync(CancellationToken cancelacion)
    {
        var ahora = DateTime.Now;
        var desde = await DesdeAsync(ahora.Date, cancelacion);
        return new CajaAbiertaDto(desde, await CuentasAsync(desde, ahora, cancelacion), await EncargadoAsync(desde, ahora, cancelacion),
            await _ventas.ListarVendedoresAsync(cancelacion), await PendienteAsync(cancelacion));
    }

    public async Task RegistrarBaseAsync(BaseCajaDto datos)
    {
        await ValidarEncargadoAsync(datos.EncargadoId);
        var desde = await DesdeAsync(DateTime.Today, CancellationToken.None);
        var baseCaja = await BasesDesde(desde).FirstOrDefaultAsync();
        if (baseCaja is null)
        {
            baseCaja = new BaseCaja();
            _contexto.BasesCaja.Add(baseCaja);
        }
        baseCaja.Valor = datos.Valor;
        baseCaja.UsuarioCajaId = datos.EncargadoId;
        baseCaja.FechaRegistro = DateTime.Now;
        baseCaja.UsuarioRegistroId = UsuarioId;
        await _contexto.SaveChangesAsync();
    }

    public async Task RetirarAsync(RetirarCajaDto datos)
    {
        await ValidarPersonaAsync(datos.PersonaId, "quién retira la plata");
        var ahora = DateTime.Now;
        var cuentas = await CuentasAsync(await DesdeAsync(ahora.Date, CancellationToken.None), ahora, CancellationToken.None);
        var (hay, donde) = datos.FormaPago == FormaPago.Transferencia
            ? (cuentas.TransferenciasQueQuedan, "de lo vendido por transferencia quedan")
            : (cuentas.EfectivoEnCaja, "en efectivo hay");
        if (datos.Valor > hay) throw new ReglaNegocioException($"No alcanza: {donde} {Formatos.Pesos(Math.Max(hay, 0))}.");
        await _caja.RegistrarRetiroAsync(datos);
        await _contexto.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<RetiroCajaDto>> RetirosAsync(CancellationToken cancelacion)
    {
        var ahora = DateTime.Now;
        return await RetirosAsync(await DesdeAsync(ahora.Date, cancelacion), ahora, cancelacion);
    }

    // Lo de un turno cerrado no se anula: ya se imprimió su resumen.
    public async Task AnularRetiroAsync(int id, string motivo)
    {
        var retiro = await _contexto.MovimientosCaja.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id && m.Motivo == MotivoMovimientoCaja.Retiro)
                     ?? throw new RecursoNoEncontradoException("El retiro", id);
        if (retiro.FechaRegistro < await DesdeAsync(DateTime.Today, CancellationToken.None))
            throw new ReglaNegocioException("Ese retiro es de una caja que ya se cerró: no se puede anular.");
        if (await _contexto.MovimientosCaja.AnyAsync(m => m.MovimientoAnuladoId == id))
            throw new ConflictoException("Ese retiro ya estaba anulado.");
        _caja.AnularRetiro(retiro, motivo);
        await _contexto.SaveChangesAsync();
    }

    private Task ValidarEncargadoAsync(int encargadoId) => ValidarPersonaAsync(encargadoId, "quién tiene la caja");

    private async Task ValidarPersonaAsync(int personaId, string queElegir)
    {
        if ((await _ventas.ListarVendedoresAsync(CancellationToken.None)).All(p => p.Id != personaId))
            throw new ReglaNegocioException($"Esa persona ya no está activa. Recarga la página y elige {queElegir}.");
    }

    public async Task<int> CerrarAsync()
    {
        var hasta = DateTime.Now;
        var desde = await DesdeAsync(hasta.Date, CancellationToken.None);
        var encargadoId = await EncargadoAsync(desde, hasta, CancellationToken.None)
                          ?? throw new ReglaNegocioException("Antes de cerrar, elige quién tiene la caja y guarda la base.");
        return await GuardarCierreAsync(desde, hasta, encargadoId);
    }

    public async Task<int> CerrarPendienteAsync(CerrarPendienteDto datos)
    {
        if ((await PendienteAsync(CancellationToken.None))?.Dia != datos.Dia)
            throw new ConflictoException("Ese turno ya se cerró. Vuelve a abrir la pestaña Caja.");
        await ValidarEncargadoAsync(datos.EncargadoId);
        var dia = datos.Dia.ToDateTime(TimeOnly.MinValue);
        return await GuardarCierreAsync(await DesdeAsync(dia, CancellationToken.None), FinDelDia(dia), datos.EncargadoId);
    }

    /// <summary>El último instante del día: el cierre queda en su día y no en el siguiente.</summary>
    private static DateTime FinDelDia(DateTime dia) => dia.AddDays(1).AddTicks(-1);

    /// <summary>
    /// El día anterior más viejo (de los últimos <see cref="DiasPendientes"/>) con ventas o devoluciones después de su último
    /// cierre; null si no hay o si la empresa no usa la caja (nunca guardó una base ni la cerró).
    /// </summary>
    private async Task<TurnoPendienteDto?> PendienteAsync(CancellationToken cancelacion)
    {
        var hoy = DateTime.Today;
        var limite = hoy.AddDays(-DiasPendientes);
        if (!await _contexto.CierresCaja.AnyAsync(cancelacion) && !await _contexto.BasesCaja.AnyAsync(cancelacion)) return null;

        var movidos = await _contexto.MovimientosCaja
            .Where(m => m.FechaRegistro >= limite && m.FechaRegistro < hoy && m.VentaId != null
                        && (m.Motivo == MotivoMovimientoCaja.Venta || m.Motivo == MotivoMovimientoCaja.Devolucion))
            .GroupBy(m => m.FechaRegistro.Date).Select(g => new { Dia = g.Key, Ultimo = g.Max(m => m.FechaRegistro) })
            .OrderBy(d => d.Dia).ToListAsync(cancelacion);
        var cierres = await _contexto.CierresCaja.Where(c => c.FechaCierre >= limite && c.FechaCierre < hoy)
            .GroupBy(c => c.FechaCierre.Date).Select(g => new { Dia = g.Key, Ultimo = g.Max(c => c.FechaCierre) })
            .ToDictionaryAsync(d => d.Dia, d => d.Ultimo, cancelacion);
        if (movidos.FirstOrDefault(d => d.Ultimo >= cierres.GetValueOrDefault(d.Dia)) is not { } pendiente) return null;

        var desde = await DesdeAsync(pendiente.Dia, cancelacion);
        var hasta = FinDelDia(pendiente.Dia);
        return new TurnoPendienteDto(DateOnly.FromDateTime(pendiente.Dia), await CuentasAsync(desde, hasta, cancelacion),
            await EncargadoAsync(desde, hasta, cancelacion));
    }

    private async Task<int> GuardarCierreAsync(DateTime desde, DateTime hasta, int encargadoId)
    {
        var cuentas = await CuentasAsync(desde, hasta, CancellationToken.None);
        var cierre = new CierreCaja
        {
            Desde = desde,
            FechaCierre = hasta,
            CantidadVentas = cuentas.CantidadVentas,
            Base = cuentas.Base,
            Efectivo = cuentas.Efectivo,
            Transferencias = cuentas.Transferencias,
            Tarjetas = cuentas.Tarjetas,
            UsuarioRegistroId = UsuarioId,
            UsuarioCajaId = encargadoId
        };
        _contexto.CierresCaja.Add(cierre);
        await _contexto.SaveChangesAsync();
        return cierre.Id;
    }

    public async Task<IReadOnlyList<TurnoCajaDto>> TurnosDelDiaAsync(DateOnly dia, CancellationToken cancelacion)
    {
        var inicio = dia.ToDateTime(TimeOnly.MinValue);
        var fin = inicio.AddDays(1);
        var cierres = await _contexto.CierresCaja.AsNoTracking().Where(c => c.FechaCierre >= inicio && c.FechaCierre < fin)
            .OrderBy(c => c.FechaCierre).Select(ADto).ToListAsync(cancelacion);
        return cierres.Select(c => new TurnoCajaDto(c.Id, c.Desde, c.FechaCierre, c.Encargado)).ToList();
    }

    public async Task<TiqueteCierreDto> TiqueteAsync(int id, CancellationToken cancelacion)
    {
        var cierre = await _contexto.CierresCaja.AsNoTracking().Where(c => c.Id == id).Select(ADto).FirstOrDefaultAsync(cancelacion)
                     ?? throw new RecursoNoEncontradoException(Recurso, id);
        cierre = cierre with { Cuentas = cierre.Cuentas with { Retiros = await RetirosAsync(cierre.Desde, cierre.FechaCierre, cancelacion) } };
        var reversos = ReversadoDespues(cierre);
        var eliminado = await reversos.GroupBy(m => m.FormaPago ?? m.Venta!.FormaPago)
            .Select(g => new EliminadoCierreDto(g.Key, g.Sum(m => m.Tipo == TipoMovimientoCaja.Egreso ? m.Valor : -m.Valor)))
            .ToListAsync(cancelacion);
        return new TiqueteCierreDto(await Tienda.Actual(_contexto).AsNoTracking().Select(e => e.Nombre).FirstAsync(cancelacion), cierre,
            eliminado, await reversos.Select(m => m.VentaId).Distinct().CountAsync(cancelacion));
    }

    /// <summary>Lo que ese cierre contó y se reversó después de cerrar: explica por qué lo impreso y lo vendido ya no coinciden.</summary>
    private IQueryable<MovimientoCaja> ReversadoDespues(CierreCajaDto cierre)
    {
        var contadas = _contexto.MovimientosCaja.Where(m => m.Motivo == MotivoMovimientoCaja.Venta && m.VentaId != null
            && m.FechaRegistro >= cierre.Desde && m.FechaRegistro < cierre.FechaCierre).Select(m => m.VentaId);
        return _contexto.MovimientosCaja.AsNoTracking()
            .Where(m => m.Motivo == MotivoMovimientoCaja.Reverso && m.FechaRegistro >= cierre.FechaCierre && contadas.Contains(m.VentaId));
    }

    // Los cierres de antes de pedir quién tenía la caja muestran a quien los registró.
    private static readonly Expression<Func<CierreCaja, CierreCajaDto>> ADto = c => new CierreCajaDto(c.Id, c.Desde, c.FechaCierre,
        c.Encargado != null ? c.Encargado.Nombres + " " + c.Encargado.Apellidos : c.Registro!.Nombres + " " + c.Registro.Apellidos,
        new CuentasCajaDto(c.CantidadVentas, c.Base, c.Efectivo, c.Transferencias, c.Tarjetas));

    /// <summary>La caja de un día empieza en el último cierre de ese día o, si no se ha cerrado, al comienzo del día.</summary>
    private async Task<DateTime> DesdeAsync(DateTime dia, CancellationToken cancelacion)
    {
        var siguiente = dia.AddDays(1);
        return await _contexto.CierresCaja.Where(c => c.FechaCierre >= dia && c.FechaCierre < siguiente)
            .MaxAsync(c => (DateTime?)c.FechaCierre, cancelacion) ?? dia;
    }

    /// <summary>La base registrada en la caja que empezó en <paramref name="desde"/> (a lo sumo una: corregirla la cambia).</summary>
    private IQueryable<BaseCaja> BasesDesde(DateTime desde) => _contexto.BasesCaja.Where(b => b.FechaRegistro >= desde);

    private Task<int?> EncargadoAsync(DateTime desde, DateTime hasta, CancellationToken cancelacion) =>
        BasesDesde(desde).Where(b => b.FechaRegistro < hasta).Select(b => b.UsuarioCajaId).FirstOrDefaultAsync(cancelacion);

    /// <summary>
    /// La base y lo que entró al cobrar menos lo que salió al devolver o anular, por forma de pago (a crédito no mueve caja).
    /// Anular una venta de un turno ya cerrado no le resta a esta caja: esa plata nunca estuvo en ella.
    /// </summary>
    private async Task<CuentasCajaDto> CuentasAsync(DateTime desde, DateTime hasta, CancellationToken cancelacion)
    {
        var periodo = _contexto.MovimientosCaja.AsNoTracking()
            .Where(m => m.FechaRegistro >= desde && m.FechaRegistro < hasta && m.VentaId != null
                        && (m.Motivo == MotivoMovimientoCaja.Venta || m.Motivo == MotivoMovimientoCaja.Devolucion
                            || (m.Motivo == MotivoMovimientoCaja.Reverso && _contexto.MovimientosCaja.Any(v =>
                                v.VentaId == m.VentaId && v.Motivo == MotivoMovimientoCaja.Venta && v.FechaRegistro >= desde))));
        var porForma = await periodo.GroupBy(m => m.FormaPago ?? m.Venta!.FormaPago)
            .Select(g => new { FormaPago = g.Key, Neto = g.Sum(m => m.Tipo == TipoMovimientoCaja.Ingreso ? m.Valor : -m.Valor) })
            .ToDictionaryAsync(f => f.FormaPago, f => f.Neto, cancelacion);
        var ventas = await periodo.Where(m => m.Motivo == MotivoMovimientoCaja.Venta && !m.Venta!.Anulada).Select(m => m.VentaId).Distinct().CountAsync(cancelacion);
        var baseCaja = await BasesDesde(desde).Where(b => b.FechaRegistro < hasta).Select(b => (decimal?)b.Valor).FirstOrDefaultAsync(cancelacion) ?? 0;
        return new CuentasCajaDto(ventas, baseCaja, porForma.GetValueOrDefault(FormaPago.Efectivo),
            porForma.GetValueOrDefault(FormaPago.Transferencia), porForma.GetValueOrDefault(FormaPago.Tarjeta))
        {
            Retiros = await RetirosAsync(desde, hasta, cancelacion)
        };
    }

    private async Task<IReadOnlyList<RetiroCajaDto>> RetirosAsync(DateTime desde, DateTime hasta, CancellationToken cancelacion) =>
        await _contexto.MovimientosCaja.AsNoTracking()
            .Where(m => m.Motivo == MotivoMovimientoCaja.Retiro && m.FechaRegistro >= desde && m.FechaRegistro < hasta)
            .OrderBy(m => m.FechaRegistro)
            .Select(m => new RetiroCajaDto(m.Id, m.FechaRegistro, m.Vendedor!.Nombres + " " + m.Vendedor.Apellidos, m.Descripcion, m.Valor,
                m.FormaPago ?? FormaPago.Efectivo,
                _contexto.MovimientosCaja.Where(a => a.MovimientoAnuladoId == m.Id)
                    .Select(a => new AnulacionRetiroDto(a.FechaRegistro, a.Registro!.Nombres + " " + a.Registro.Apellidos, a.Descripcion))
                    .FirstOrDefault()))
            .ToListAsync(cancelacion);
}
