using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Views.Ayudantes;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Ventas;

/// <summary>
/// Quincena y comisión del vendedor: fijo (por día que vendió o por quincena) + porcentaje (sobre todo lo vendido o
/// sobre lo cobrado; según el tramo que alcance la quincena) − vales. La forma de pago y el pago los hace el administrador (la API lo exige); al pagar se
/// guarda cómo se calculó y, si hay qué pagar, sale de una caja.
/// </summary>
public class ComisionServicio : IComisionServicio
{
    private const string RecursoVendedor = "El vendedor";

    private readonly AlimiaDbContext _contexto;
    private readonly AccesoCajas _acceso;

    public ComisionServicio(AlimiaDbContext contexto, AccesoCajas acceso)
    {
        _contexto = contexto;
        _acceso = acceso;
    }

    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Today);

    /// <summary>Quien vende: tiene la opción Ventas, está por debajo de administrador y activo.</summary>
    private IQueryable<Usuario> Vendedores() => _contexto.Usuarios.Where(u => u.Activo && u.Ingreso != FormaIngreso.CodigoLocal
        && u.Rol!.NivelAcceso < NivelesAcceso.Supervisor && u.Rol.Modulos.Any(m => m.Modulo == ModulosSistema.Ventas));

    public async Task<IReadOnlyList<VendedorDto>> ListarVendedoresAsync(CancellationToken cancelacion) =>
        await Vendedores().AsNoTracking().OrderBy(u => u.Nombres).ThenBy(u => u.Apellidos)
            .Select(u => new VendedorDto(u.Id, u.Nombres + " " + u.Apellidos)).ToListAsync(cancelacion);

    // ---------------------------------------------------------------- Quincena
    public async Task<QuincenaDto> ObtenerQuincenaAsync(int anio, int mes, int numero, CancellationToken cancelacion)
    {
        var (desde, hasta) = ReglasVentas.Quincena(anio, mes, numero);
        var ids = _acceso.VeTodas ? await VendedoresDeAsync(desde, hasta, cancelacion) : [_acceso.UsuarioId];
        return new QuincenaDto(desde, hasta, Hoy >= hasta, await CalcularAsync(desde, hasta, ids, cancelacion));
    }

    public async Task<ComisionQuincenaDto> ObtenerComisionAsync(int vendedorId, int anio, int mes, int numero, CancellationToken cancelacion)
    {
        var (desde, hasta) = ReglasVentas.Quincena(anio, mes, numero);
        return (await CalcularAsync(desde, hasta, [vendedorId], cancelacion)).FirstOrDefault()
               ?? throw new RecursoNoEncontradoException(RecursoVendedor, vendedorId);
    }

    /// <summary>Quien vendió, tuvo planilla, recibió vales o se le pagó esa quincena, y quien tiene forma de pago.</summary>
    private async Task<List<int>> VendedoresDeAsync(DateOnly desde, DateOnly hasta, CancellationToken cancelacion)
    {
        var (inicio, fin) = Rango(desde, hasta);
        return await _contexto.Ventas.Where(v => v.FechaVenta >= inicio && v.FechaVenta < fin).Select(v => v.UsuarioVendedorId)
            .Union(_contexto.PlanillasRuta.Where(p => p.Fecha >= desde && p.Fecha <= hasta).Select(p => p.UsuarioVendedorId))
            .Union(_contexto.MovimientosCaja.Where(m => m.Motivo == MotivoMovimientoCaja.Vale && m.Fecha >= desde && m.Fecha <= hasta)
                .Select(m => m.UsuarioVendedorId!.Value))
            .Union(_contexto.LiquidacionesComision.Where(l => l.Desde == desde).Select(l => l.UsuarioVendedorId))
            .Union(_contexto.ComisionesVendedores.Select(c => c.UsuarioVendedorId))
            .ToListAsync(cancelacion);
    }

    private static (DateTime Inicio, DateTime Fin) Rango(DateOnly desde, DateOnly hasta) =>
        (desde.ToDateTime(TimeOnly.MinValue), hasta.AddDays(1).ToDateTime(TimeOnly.MinValue));

    /// <summary>Lo vendido, los días, los vales y la comisión de cada vendedor; si ya se pagó, lo que se guardó.</summary>
    private async Task<List<ComisionQuincenaDto>> CalcularAsync(DateOnly desde, DateOnly hasta, List<int> ids, CancellationToken cancelacion)
    {
        var (inicio, fin) = Rango(desde, hasta);
        var ventasValidas = _contexto.Ventas.AsNoTracking()
            .Where(v => ids.Contains(v.UsuarioVendedorId) && !v.Anulada && v.FechaVenta >= inicio && v.FechaVenta < fin);
        var planillas = _contexto.PlanillasRuta.AsNoTracking()
            .Where(p => ids.Contains(p.UsuarioVendedorId) && p.Fecha >= desde && p.Fecha <= hasta);

        var ventas = await ventasValidas.GroupBy(v => v.UsuarioVendedorId)
            .Select(g => new
            {
                Id = g.Key,
                Cantidad = g.Count(),
                Contado = g.Where(v => v.FormaPago != FormaPago.Credito).Sum(v => v.Total),
                Credito = g.Where(v => v.FormaPago == FormaPago.Credito).Sum(v => v.Total)
            })
            .ToDictionaryAsync(x => x.Id, cancelacion);
        var cerradas = await planillas.Where(p => p.Cerrada).GroupBy(p => p.UsuarioVendedorId)
            .Select(g => new { Id = g.Key, Total = g.Sum(p => p.Total) }).ToDictionaryAsync(x => x.Id, x => x.Total, cancelacion);
        // Día trabajado: vendió o tuvo planilla ese día.
        var dias = (await ventasValidas.Select(v => new { v.UsuarioVendedorId, Dia = DateOnly.FromDateTime(v.FechaVenta) })
                .Union(planillas.Select(p => new { p.UsuarioVendedorId, Dia = p.Fecha }))
                .ToListAsync(cancelacion))
            .GroupBy(d => d.UsuarioVendedorId).ToDictionary(g => g.Key, g => g.Count());
        var abonos = await _contexto.MovimientosCaja.AsNoTracking()
            .Where(m => m.Motivo == MotivoMovimientoCaja.Abono && m.Fecha >= desde && m.Fecha <= hasta && !m.Venta!.Anulada
                        && ids.Contains(m.Venta.UsuarioVendedorId))
            .GroupBy(m => m.Venta!.UsuarioVendedorId).Select(g => new { Id = g.Key, Total = g.Sum(m => m.Valor) })
            .ToDictionaryAsync(x => x.Id, x => x.Total, cancelacion);
        var vales = await _contexto.MovimientosCaja.AsNoTracking()
            .Where(m => m.Motivo == MotivoMovimientoCaja.Vale && m.Fecha >= desde && m.Fecha <= hasta && ids.Contains(m.UsuarioVendedorId!.Value))
            .GroupBy(m => m.UsuarioVendedorId!.Value).Select(g => new { Id = g.Key, Total = g.Sum(m => m.Valor) })
            .ToDictionaryAsync(x => x.Id, x => x.Total, cancelacion);
        var formas = await Formas(_contexto.ComisionesVendedores.Where(c => ids.Contains(c.UsuarioVendedorId)))
            .ToDictionaryAsync(f => f.VendedorId, f => f.Forma, cancelacion);
        var pagadas = await _contexto.LiquidacionesComision.AsNoTracking().Where(l => l.Desde == desde && ids.Contains(l.UsuarioVendedorId))
            .ToDictionaryAsync(l => l.UsuarioVendedorId, cancelacion);
        var nombres = await _contexto.Usuarios.AsNoTracking().Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, Nombre = u.Nombres + " " + u.Apellidos }).ToListAsync(cancelacion);

        return nombres.OrderBy(u => u.Nombre).Select(u =>
        {
            var venta = ventas.GetValueOrDefault(u.Id);
            var contado = venta?.Contado ?? 0;
            var credito = venta?.Credito ?? 0;
            var planilla = cerradas.GetValueOrDefault(u.Id);
            var forma = formas.GetValueOrDefault(u.Id);
            if (pagadas.GetValueOrDefault(u.Id) is { } pagada)
                return new ComisionQuincenaDto(u.Id, u.Nombre, venta?.Cantidad ?? 0, contado, credito, planilla, pagada.DiasTrabajados,
                    forma, pagada.Venta, pagada.Porcentaje, pagada.Fijo, pagada.ValorPorcentaje, pagada.Vales, pagada.FechaRegistro);

            var diasTrabajados = dias.GetValueOrDefault(u.Id);
            var baseComision = forma?.Base == BaseComision.Cobrado
                ? contado + planilla + abonos.GetValueOrDefault(u.Id)
                : contado + credito + planilla;
            return new ComisionQuincenaDto(u.Id, u.Nombre, venta?.Cantidad ?? 0, contado, credito, planilla, diasTrabajados,
                forma, baseComision, ReglasComision.PorcentajeAplicado(forma, baseComision), ReglasComision.Fijo(forma, diasTrabajados),
                ReglasComision.ValorPorcentaje(forma, baseComision),
                vales.GetValueOrDefault(u.Id), null);
        }).ToList();
    }

    // ---------------------------------------------------------------- Forma de pago
    public async Task<FormaVendedorDto> ObtenerFormaAsync(int vendedorId, CancellationToken cancelacion)
    {
        var nombre = await NombreAsync(vendedorId, cancelacion);
        var forma = await Formas(_contexto.ComisionesVendedores.Where(c => c.UsuarioVendedorId == vendedorId))
            .Select(f => f.Forma).FirstOrDefaultAsync(cancelacion);
        return new FormaVendedorDto(vendedorId, nombre, forma);
    }

    /// <summary>La forma de pago de cada vendedor, con sus tramos de menor a mayor.</summary>
    private static IQueryable<FormaDeVendedor> Formas(IQueryable<ComisionVendedor> comisiones) =>
        comisiones.AsNoTracking().Select(c => new FormaDeVendedor(c.UsuarioVendedorId, new FormaComisionDto(c.TipoFijo, c.ValorFijo,
            c.Porcentaje, c.BasePorcentaje,
            c.Tramos.OrderBy(t => t.Desde).Select(t => new TramoComisionDto { Desde = t.Desde, Porcentaje = t.Porcentaje }).ToList())));

    private sealed record FormaDeVendedor(int VendedorId, FormaComisionDto Forma);

    public async Task GuardarFormaAsync(int vendedorId, ComisionGuardarDto datos)
    {
        await NombreAsync(vendedorId, CancellationToken.None);
        if (datos.Tramos.GroupBy(t => t.Desde).Any(g => g.Count() > 1))
            throw new ReglaNegocioException("Dos tramos empiezan desde el mismo valor: deja uno.");
        var forma = await _contexto.ComisionesVendedores.Include(c => c.Tramos).FirstOrDefaultAsync(c => c.UsuarioVendedorId == vendedorId);
        if (forma is null) _contexto.ComisionesVendedores.Add(forma = new ComisionVendedor { UsuarioVendedorId = vendedorId });
        forma.TipoFijo = datos.TipoFijo;
        forma.ValorFijo = datos.ValorFijo;
        forma.Porcentaje = datos.Porcentaje;
        forma.BasePorcentaje = datos.BasePorcentaje;
        forma.FechaModificacion = DateTime.Now;
        forma.Tramos.Clear();
        forma.Tramos.AddRange(datos.Tramos.Select(t => new ComisionTramo { Desde = t.Desde, Porcentaje = t.Porcentaje }));
        await _contexto.SaveChangesAsync();
    }

    private async Task<string> NombreAsync(int usuarioId, CancellationToken cancelacion) =>
        await _contexto.Usuarios.AsNoTracking().Where(u => u.Id == usuarioId && u.Activo)
            .Select(u => u.Nombres + " " + u.Apellidos).FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException(RecursoVendedor, usuarioId);

    // ---------------------------------------------------------------- Pagar
    public async Task<ComisionQuincenaDto> PagarAsync(PagarComisionDto datos)
    {
        var (desde, hasta) = ReglasVentas.Quincena(datos.Anio, datos.Mes, datos.Numero);
        if (Hoy < hasta) throw new ReglaNegocioException($"La quincena termina el {Formatos.Dia(hasta)}: se paga desde ese día.");
        await NombreAsync(datos.VendedorId, CancellationToken.None);
        var comision = await ObtenerComisionAsync(datos.VendedorId, datos.Anio, datos.Mes, datos.Numero, CancellationToken.None);
        if (comision.Pagada is not null) throw new ConflictoException($"La quincena de {comision.Vendedor} ya se pagó.");

        var liquidacion = new LiquidacionComision
        {
            UsuarioVendedorId = datos.VendedorId,
            Desde = desde,
            Hasta = hasta,
            DiasTrabajados = comision.Dias,
            Venta = comision.Base,
            Fijo = comision.Fijo,
            Porcentaje = comision.Porcentaje,
            ValorPorcentaje = comision.ValorPorcentaje,
            Vales = comision.Vales,
            Total = comision.Total,
            UsuarioRegistroId = _acceso.UsuarioId
        };
        if (comision.Total > 0)
        {
            if (datos.CajaId is not { } cajaId) throw new ReglaNegocioException("Elige de qué caja sale la plata.");
            var caja = await _acceso.VisibleAsync(cajaId);
            await _acceso.ValidarAlcanzaAsync(caja, comision.Total);
            liquidacion.CajaId = caja.Id;
            _contexto.MovimientosCaja.Add(new MovimientoCaja
            {
                CajaId = caja.Id,
                Tipo = TipoMovimientoCaja.Egreso,
                Motivo = MotivoMovimientoCaja.Comision,
                Valor = comision.Total,
                Fecha = Hoy,
                Descripcion = $"Quincena del {Formatos.Dia(desde)} al {Formatos.Dia(hasta)}",
                UsuarioVendedorId = datos.VendedorId,
                Liquidacion = liquidacion,
                UsuarioRegistroId = _acceso.UsuarioId
            });
        }
        _contexto.LiquidacionesComision.Add(liquidacion);
        // Un solo SaveChanges: la quincena pagada y la salida de la caja, juntas o nada.
        await _contexto.SaveChangesAsync();
        return comision;
    }
}
