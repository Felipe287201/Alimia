using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Resultados;

/// <summary>
/// Resultados de un período, solo lectura. Ventas: a clientes y planillas cerradas, sin anuladas. Costo de lo vendido:
/// el costo por receta guardado en cada venta y planilla. Pérdidas: insumos usados fuera de producción, perdidos o
/// vencidos, cambios en ruta y ajustes por conteo. Costos, gastos y otros ingresos: lo anotado en Caja con su
/// categoría, más las comisiones pagadas (gasto de ventas). Los pagos a proveedores no cuentan: ya están en el costo.
/// </summary>
public class ResultadoServicio : IResultadoServicio
{
    /// <summary>Un período largo hace la consulta pesada y no se lee bien.</summary>
    private const int DiasMaximos = 366;
    /// <summary>El producto terminado se cuenta por unidades.</summary>
    private const string UnidadReferencia = "und";
    private const string SinCliente = "Sin cliente";
    private const string PlanillasDeRuta = "Planillas de ruta";

    private readonly AlimiaDbContext _contexto;

    public ResultadoServicio(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    private static (DateTime Inicio, DateTime Fin) Rango(DateOnly desde, DateOnly hasta)
    {
        if (hasta < desde) throw new ReglaNegocioException("La fecha final no puede ser anterior a la inicial.");
        if (hasta.DayNumber - desde.DayNumber >= DiasMaximos) throw new ReglaNegocioException($"El período puede ser de hasta {DiasMaximos} días.");
        return (desde.ToDateTime(TimeOnly.MinValue), hasta.AddDays(1).ToDateTime(TimeOnly.MinValue));
    }

    // ---------------------------------------------------------------- Estado de resultados
    public async Task<EstadoResultadosDto> ObtenerEstadoAsync(DateOnly desde, DateOnly hasta, CancellationToken cancelacion)
    {
        var (inicio, fin) = Rango(desde, hasta);
        var ventas = _contexto.Ventas.AsNoTracking().Where(v => !v.Anulada && v.FechaVenta >= inicio && v.FechaVenta < fin);
        var planillas = _contexto.PlanillasRuta.AsNoTracking().Where(p => p.Cerrada && p.Fecha >= desde && p.Fecha <= hasta);

        // Ventas por vendedor.
        var aClientes = await ventas.GroupBy(v => new { v.UsuarioVendedorId, v.Vendedor!.Nombres, v.Vendedor.Apellidos })
            .Select(g => new { g.Key.UsuarioVendedorId, Nombre = g.Key.Nombres + " " + g.Key.Apellidos, Total = g.Sum(v => v.Total) })
            .ToListAsync(cancelacion);
        var enPlanillas = await planillas.GroupBy(p => new { p.UsuarioVendedorId, p.Vendedor!.Nombres, p.Vendedor.Apellidos })
            .Select(g => new { g.Key.UsuarioVendedorId, Nombre = g.Key.Nombres + " " + g.Key.Apellidos, Total = g.Sum(p => p.Total) })
            .ToListAsync(cancelacion);
        var porVendedor = aClientes.Select(v => v.UsuarioVendedorId).Union(enPlanillas.Select(p => p.UsuarioVendedorId))
            .Select(id => new VentaVendedorDto(
                aClientes.FirstOrDefault(v => v.UsuarioVendedorId == id)?.Nombre ?? enPlanillas.First(p => p.UsuarioVendedorId == id).Nombre,
                aClientes.FirstOrDefault(v => v.UsuarioVendedorId == id)?.Total ?? 0,
                enPlanillas.FirstOrDefault(p => p.UsuarioVendedorId == id)?.Total ?? 0))
            .OrderByDescending(v => v.Total).ToList();

        // Ventas por cliente; lo de las planillas va en un renglón aparte.
        var porCliente = (await ventas.GroupBy(v => v.Cliente != null ? v.Cliente.Nombre : null)
                .Select(g => new { Cliente = g.Key, Total = g.Sum(v => v.Total) }).ToListAsync(cancelacion))
            .Select(c => new LineaResultadoDto(c.Cliente ?? SinCliente, c.Total))
            .Append(new LineaResultadoDto(PlanillasDeRuta, enPlanillas.Sum(p => p.Total)))
            .Where(c => c.Valor != 0).OrderByDescending(c => c.Valor).ToList();

        // Costo de lo vendido: referencias por receta; insumos vendidos, a su costo.
        var lineasPlanilla = _contexto.PlanillasRutaReferencias.AsNoTracking()
            .Where(l => l.PlanillaRuta!.Cerrada && l.PlanillaRuta.Fecha >= desde && l.PlanillaRuta.Fecha <= hasta);
        var costoVendido =
            await _contexto.VentasReferencias.AsNoTracking()
                .Where(l => !l.Venta!.Anulada && l.Venta.FechaVenta >= inicio && l.Venta.FechaVenta < fin)
                .SumAsync(l => l.Cantidad * l.CostoUnitario, cancelacion)
            + await _contexto.VentasProductos.AsNoTracking()
                .Where(l => !l.Venta!.Anulada && l.Venta.FechaVenta >= inicio && l.Venta.FechaVenta < fin)
                .SumAsync(l => (l.Cantidad - l.CantidadDevuelta) * l.CostoUnitario, cancelacion)
            + await lineasPlanilla
                .SumAsync(l => (l.Ayer + l.Cargue1 + l.Cargue2 + l.Cargue3 - l.Devoluciones - l.Cambios - l.Queda - l.VendidoClientes)
                               * l.CostoUnitario, cancelacion);

        return new EstadoResultadosDto(desde, hasta, porVendedor, porCliente, costoVendido,
            await PerdidasAsync(inicio, fin, lineasPlanilla, cancelacion),
            await CajaPorCategoriaAsync(desde, hasta, ClasificacionCaja.Costo, cancelacion),
            await GastosAsync(desde, hasta, cancelacion),
            await CajaPorCategoriaAsync(desde, hasta, ClasificacionCaja.Ingreso, cancelacion));
    }

    /// <summary>Lo que se perdió o no cuadró, a su costo. Un ajuste negativo es un sobrante (resta pérdida).</summary>
    private async Task<IReadOnlyList<LineaResultadoDto>> PerdidasAsync(DateTime inicio, DateTime fin,
        IQueryable<PlanillaRutaReferencia> lineasPlanilla, CancellationToken cancelacion)
    {
        // Lo que un cliente devolvió de una venta (con VentaId) ya se descuenta del costo de lo vendido.
        var insumos = await _contexto.MovimientosInventario.AsNoTracking()
            .Where(m => m.FechaMovimiento >= inicio && m.FechaMovimiento < fin && m.VentaId == null)
            .GroupBy(m => new { m.Tipo, m.Motivo })
            .Select(g => new { g.Key.Tipo, g.Key.Motivo, Valor = g.Sum(m => m.Cantidad * m.CostoUnitario) })
            .ToListAsync(cancelacion);
        decimal Insumos(TipoMovimiento tipo, params MotivoMovimiento[] motivos) =>
            insumos.Where(i => i.Tipo == tipo && motivos.Contains(i.Motivo)).Sum(i => i.Valor);

        var terminado = await _contexto.MovimientosReferencias.AsNoTracking()
            .Where(m => m.Motivo == MotivoMovimientoReferencia.Ajuste && m.FechaMovimiento >= inicio && m.FechaMovimiento < fin)
            .GroupBy(m => m.Tipo).Select(g => new { Tipo = g.Key, Valor = g.Sum(m => m.Cantidad * m.CostoUnitario) })
            .ToListAsync(cancelacion);
        decimal Terminado(TipoMovimiento tipo) => terminado.Where(t => t.Tipo == tipo).Sum(t => t.Valor);

        var cambios = await lineasPlanilla.SumAsync(l => l.Cambios * l.CostoUnitario, cancelacion);

        return new List<LineaResultadoDto>
        {
            new("Insumos usados fuera de producción",
                Insumos(TipoMovimiento.Salida, MotivoMovimiento.Uso) - Insumos(TipoMovimiento.Entrada, MotivoMovimiento.Devolucion)),
            new("Insumos perdidos o vencidos", Insumos(TipoMovimiento.Salida, MotivoMovimiento.Perdida, MotivoMovimiento.Vencido)),
            new("Ajustes por conteo de insumos",
                Insumos(TipoMovimiento.Salida, MotivoMovimiento.Ajuste) - Insumos(TipoMovimiento.Entrada, MotivoMovimiento.Ajuste)),
            new("Cambios en ruta", cambios),
            new("Ajustes por conteo de producto terminado", Terminado(TipoMovimiento.Salida) - Terminado(TipoMovimiento.Entrada))
        }.Where(l => l.Valor != 0).ToList();
    }

    /// <summary>Lo anotado en Caja con categorías de esa clasificación, por categoría.</summary>
    private async Task<IReadOnlyList<LineaResultadoDto>> CajaPorCategoriaAsync(DateOnly desde, DateOnly hasta,
        ClasificacionCaja clasificacion, CancellationToken cancelacion)
    {
        // Una categoría de ingreso suma lo que entra; una de costo o gasto, lo que sale.
        var suma = clasificacion == ClasificacionCaja.Ingreso ? TipoMovimientoCaja.Ingreso : TipoMovimientoCaja.Egreso;
        return (await MovimientosConCategoria(desde, hasta).Where(m => m.Categoria!.Clasificacion == clasificacion)
                .GroupBy(m => m.Categoria!.Nombre)
                .Select(g => new { Nombre = g.Key, Valor = g.Sum(m => m.Tipo == suma ? m.Valor : -m.Valor) })
                .ToListAsync(cancelacion))
            .Where(c => c.Valor != 0).OrderByDescending(c => c.Valor).Select(c => new LineaResultadoDto(c.Nombre, c.Valor)).ToList();
    }

    /// <summary>
    /// Lo anotado con categoría y sus reversos (los gastos de una planilla que se reabrió): un reverso va en sentido
    /// contrario y resta.
    /// </summary>
    private IQueryable<MovimientoCaja> MovimientosConCategoria(DateOnly desde, DateOnly hasta) =>
        _contexto.MovimientosCaja.AsNoTracking()
            .Where(m => (m.Motivo == MotivoMovimientoCaja.Manual || m.Motivo == MotivoMovimientoCaja.Reverso)
                        && m.Fecha >= desde && m.Fecha <= hasta && m.CategoriaCajaId != null);

    /// <summary>Gastos de Caja por área y categoría; en Ventas, también las comisiones de las quincenas que terminan en el período.</summary>
    private async Task<IReadOnlyList<GastosAreaDto>> GastosAsync(DateOnly desde, DateOnly hasta, CancellationToken cancelacion)
    {
        var gastos = await MovimientosConCategoria(desde, hasta).Where(m => m.Categoria!.Clasificacion == ClasificacionCaja.Gasto)
            .GroupBy(m => new { m.Categoria!.Area, m.Categoria.Nombre })
            .Select(g => new { g.Key.Area, g.Key.Nombre, Valor = g.Sum(m => m.Tipo == TipoMovimientoCaja.Egreso ? m.Valor : -m.Valor) })
            .ToListAsync(cancelacion);
        gastos = gastos.Where(g => g.Valor != 0).ToList();
        var comisiones = await _contexto.LiquidacionesComision.AsNoTracking().Where(l => l.Hasta >= desde && l.Hasta <= hasta)
            .SumAsync(l => l.Fijo + l.ValorPorcentaje, cancelacion);

        return Enum.GetValues<AreaCaja>().Select(area =>
        {
            var lineas = gastos.Where(g => g.Area == area).OrderByDescending(g => g.Valor)
                .Select(g => new LineaResultadoDto(g.Nombre, g.Valor)).ToList();
            if (area == AreaCaja.Ventas && comisiones != 0) lineas.Add(new LineaResultadoDto("Comisiones de vendedores", comisiones));
            return new GastosAreaDto(area, lineas);
        }).Where(g => g.Lineas.Count > 0).ToList();
    }

    // ---------------------------------------------------------------- Inventario valorizado
    public async Task<InventarioValorizadoDto> ObtenerInventarioAsync(DateOnly desde, DateOnly hasta, CancellationToken cancelacion)
    {
        var (inicio, fin) = Rango(desde, hasta);

        // Lo que hay hoy, menos lo que entró y más lo que salió desde ese momento.
        var terminadoDesdeInicio = await NetoReferenciasAsync(inicio, cancelacion);
        var terminadoDesdeFin = await NetoReferenciasAsync(fin, cancelacion);
        var referencias = await _contexto.Referencias.AsNoTracking()
            .Select(r => new { r.Id, r.Codigo, r.Nombre, r.CostoPromedio, r.StockActual }).ToListAsync(cancelacion);
        var terminado = referencias.Select(r => new FilaInventarioDto(r.Codigo, r.Nombre, UnidadReferencia, r.CostoPromedio,
                r.StockActual - terminadoDesdeInicio.GetValueOrDefault(r.Id), r.StockActual - terminadoDesdeFin.GetValueOrDefault(r.Id)))
            .Where(f => f.Inicial != 0 || f.Final != 0).OrderBy(f => f.Nombre).ToList();

        var insumosDesdeInicio = await NetoInsumosAsync(inicio, cancelacion);
        var insumosDesdeFin = await NetoInsumosAsync(fin, cancelacion);
        var productos = await _contexto.Productos.AsNoTracking()
            .Select(p => new { p.Id, p.Codigo, p.Nombre, Unidad = p.UnidadMedida!.Abreviatura, p.PrecioCompra, p.StockActual })
            .ToListAsync(cancelacion);
        var insumos = productos.Select(p => new FilaInventarioDto(p.Codigo, p.Nombre, p.Unidad, p.PrecioCompra,
                p.StockActual - insumosDesdeInicio.GetValueOrDefault(p.Id), p.StockActual - insumosDesdeFin.GetValueOrDefault(p.Id)))
            .Where(f => f.Inicial != 0 || f.Final != 0).OrderBy(f => f.Nombre).ToList();

        return new InventarioValorizadoDto(desde, hasta, terminado, insumos);
    }

    /// <summary>Por referencia: lo que entró menos lo que salió desde ese momento.</summary>
    private async Task<Dictionary<int, decimal>> NetoReferenciasAsync(DateTime desde, CancellationToken cancelacion) =>
        await _contexto.MovimientosReferencias.AsNoTracking().Where(m => m.FechaMovimiento >= desde)
            .GroupBy(m => m.ReferenciaId)
            .Select(g => new { Id = g.Key, Neto = g.Sum(m => m.Tipo == TipoMovimiento.Entrada ? m.Cantidad : -m.Cantidad) })
            .ToDictionaryAsync(x => x.Id, x => x.Neto, cancelacion);

    private async Task<Dictionary<int, decimal>> NetoInsumosAsync(DateTime desde, CancellationToken cancelacion) =>
        await _contexto.MovimientosInventario.AsNoTracking().Where(m => m.FechaMovimiento >= desde)
            .GroupBy(m => m.ProductoId)
            .Select(g => new { Id = g.Key, Neto = g.Sum(m => m.Tipo == TipoMovimiento.Entrada ? m.Cantidad : -m.Cantidad) })
            .ToDictionaryAsync(x => x.Id, x => x.Neto, cancelacion);
}
