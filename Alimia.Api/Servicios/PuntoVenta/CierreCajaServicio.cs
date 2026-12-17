using System.Linq.Expressions;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>
/// La caja del Punto de venta. No lleva cuentas propias: lee lo que cada cobro, devolución y anulación ya movió en Caja
/// desde el último cierre de hoy (o desde el comienzo del día), por forma de pago. Lo único que alguien escribe es la
/// base (el efectivo con que se abre) y quién tiene la caja. Cerrar guarda eso y esas cuentas para imprimirlas y la caja
/// vuelve a empezar.
/// </summary>
public class CierreCajaServicio : ICierreCajaServicio
{
    private const string Recurso = "El cierre de caja";

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;
    private readonly IVentaServicio _ventas;

    public CierreCajaServicio(AlimiaDbContext contexto, IHttpContextAccessor http, IVentaServicio ventas)
    {
        _contexto = contexto;
        _http = http;
        _ventas = ventas;
    }

    private int UsuarioId => (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User.UsuarioId();

    public async Task<CajaAbiertaDto> CajaAbiertaAsync(CancellationToken cancelacion)
    {
        var desde = await DesdeAsync(cancelacion);
        return new CajaAbiertaDto(desde, await CuentasAsync(desde, DateTime.Now, cancelacion), await EncargadoAsync(desde, cancelacion),
            await _ventas.ListarVendedoresAsync(cancelacion));
    }

    public async Task RegistrarBaseAsync(BaseCajaDto datos)
    {
        if ((await _ventas.ListarVendedoresAsync(CancellationToken.None)).All(p => p.Id != datos.EncargadoId))
            throw new ReglaNegocioException("Esa persona ya no está activa. Recarga la página y elige quién tiene la caja.");
        var desde = await DesdeAsync(CancellationToken.None);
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

    public async Task<int> CerrarAsync()
    {
        var hasta = DateTime.Now;
        var desde = await DesdeAsync(CancellationToken.None);
        var encargadoId = await EncargadoAsync(desde, CancellationToken.None)
                          ?? throw new ReglaNegocioException("Antes de cerrar, elige quién tiene la caja y guarda la base.");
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
        return new TiqueteCierreDto(await Tienda.Actual(_contexto).AsNoTracking().Select(e => e.Nombre).FirstAsync(cancelacion), cierre,
            await EliminadoDespuesAsync(cierre, cancelacion));
    }

    /// <summary>Lo que ese cierre contó y se reversó después de cerrar: explica por qué lo impreso y lo vendido ya no coinciden.</summary>
    private async Task<IReadOnlyList<EliminadoCierreDto>> EliminadoDespuesAsync(CierreCajaDto cierre, CancellationToken cancelacion)
    {
        var contadas = _contexto.MovimientosCaja.Where(m => m.Motivo == MotivoMovimientoCaja.Venta && m.VentaId != null
            && m.FechaRegistro >= cierre.Desde && m.FechaRegistro < cierre.FechaCierre).Select(m => m.VentaId);
        return await _contexto.MovimientosCaja.AsNoTracking()
            .Where(m => m.Motivo == MotivoMovimientoCaja.Reverso && m.FechaRegistro >= cierre.FechaCierre && contadas.Contains(m.VentaId))
            .GroupBy(m => m.Venta!.FormaPago)
            .Select(g => new EliminadoCierreDto(g.Key, g.Select(m => m.VentaId).Distinct().Count(),
                g.Sum(m => m.Tipo == TipoMovimientoCaja.Egreso ? m.Valor : -m.Valor)))
            .ToListAsync(cancelacion);
    }

    // Los cierres de antes de pedir quién tenía la caja muestran a quien los registró.
    private static readonly Expression<Func<CierreCaja, CierreCajaDto>> ADto = c => new CierreCajaDto(c.Id, c.Desde, c.FechaCierre,
        c.Encargado != null ? c.Encargado.Nombres + " " + c.Encargado.Apellidos : c.Registro!.Nombres + " " + c.Registro.Apellidos,
        new CuentasCajaDto(c.CantidadVentas, c.Base, c.Efectivo, c.Transferencias, c.Tarjetas));

    /// <summary>La caja de hoy empieza en el último cierre de hoy o, si aún no se ha cerrado, al comienzo del día.</summary>
    private async Task<DateTime> DesdeAsync(CancellationToken cancelacion)
    {
        var hoy = DateTime.Today;
        return await _contexto.CierresCaja.Where(c => c.FechaCierre >= hoy).MaxAsync(c => (DateTime?)c.FechaCierre, cancelacion) ?? hoy;
    }

    /// <summary>La base registrada en la caja que empezó en <paramref name="desde"/> (a lo sumo una: corregirla la cambia).</summary>
    private IQueryable<BaseCaja> BasesDesde(DateTime desde) => _contexto.BasesCaja.Where(b => b.FechaRegistro >= desde);

    private Task<int?> EncargadoAsync(DateTime desde, CancellationToken cancelacion) =>
        BasesDesde(desde).Select(b => b.UsuarioCajaId).FirstOrDefaultAsync(cancelacion);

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
        var porForma = await periodo.GroupBy(m => m.Venta!.FormaPago)
            .Select(g => new { FormaPago = g.Key, Neto = g.Sum(m => m.Tipo == TipoMovimientoCaja.Ingreso ? m.Valor : -m.Valor) })
            .ToDictionaryAsync(f => f.FormaPago, f => f.Neto, cancelacion);
        var ventas = await periodo.Where(m => m.Motivo == MotivoMovimientoCaja.Venta && !m.Venta!.Anulada).Select(m => m.VentaId).Distinct().CountAsync(cancelacion);
        var baseCaja = await BasesDesde(desde).Where(b => b.FechaRegistro < hasta).Select(b => (decimal?)b.Valor).FirstOrDefaultAsync(cancelacion) ?? 0;
        return new CuentasCajaDto(ventas, baseCaja, porForma.GetValueOrDefault(FormaPago.Efectivo),
            porForma.GetValueOrDefault(FormaPago.Transferencia), porForma.GetValueOrDefault(FormaPago.Tarjeta));
    }
}
