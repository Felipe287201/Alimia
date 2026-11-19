namespace Alimia.Api.Models.Dtos;

/// <summary>Un renglón del estado de resultados: qué es y cuánto vale.</summary>
public record LineaResultadoDto(string Concepto, decimal Valor);

/// <summary>Lo vendido por un vendedor en el período: a clientes y en planillas cerradas (sin anuladas).</summary>
public record VentaVendedorDto(string Vendedor, decimal Clientes, decimal Planillas)
{
    public decimal Total => Clientes + Planillas;
}

/// <summary>Los gastos de un área, por categoría.</summary>
public record GastosAreaDto(AreaCaja Area, IReadOnlyList<LineaResultadoDto> Lineas)
{
    public decimal Total => Lineas.Sum(l => l.Valor);
}

/// <summary>
/// Estado de resultados de un período: ventas − costo de lo vendido (por receta) − pérdidas y ajustes − costos anotados
/// en Caja = utilidad bruta; − gastos por área + otros ingresos = utilidad del período. Las ventas se ven por vendedor y
/// por cliente (las planillas de ruta van en un solo renglón: no son de un cliente).
/// </summary>
public record EstadoResultadosDto(
    DateOnly Desde, DateOnly Hasta, IReadOnlyList<VentaVendedorDto> Ventas, IReadOnlyList<LineaResultadoDto> PorCliente,
    decimal CostoVendido,
    IReadOnlyList<LineaResultadoDto> Perdidas, IReadOnlyList<LineaResultadoDto> Costos, IReadOnlyList<GastosAreaDto> Gastos,
    IReadOnlyList<LineaResultadoDto> OtrosIngresos)
{
    public decimal TotalVentas => Ventas.Sum(v => v.Total);
    public decimal TotalPerdidas => Perdidas.Sum(l => l.Valor);
    public decimal TotalCostos => Costos.Sum(l => l.Valor);
    public decimal UtilidadBruta => TotalVentas - CostoVendido - TotalPerdidas - TotalCostos;
    public decimal TotalGastos => Gastos.Sum(g => g.Total);
    public decimal TotalOtrosIngresos => OtrosIngresos.Sum(l => l.Valor);
    public decimal Utilidad => UtilidadBruta - TotalGastos + TotalOtrosIngresos;

    /// <summary>Qué parte de las ventas es un valor (vacío si no hubo ventas).</summary>
    public decimal? PorcentajeDeVentas(decimal valor) => TotalVentas == 0 ? null : valor / TotalVentas * 100;
}

/// <summary>Un insumo o una referencia con lo que había al empezar y al terminar el período, a su costo de hoy.</summary>
public record FilaInventarioDto(string Codigo, string Nombre, string Unidad, decimal Costo, decimal Inicial, decimal Final)
{
    public decimal ValorInicial => Inicial * Costo;
    public decimal ValorFinal => Final * Costo;
}

public record InventarioValorizadoDto(
    DateOnly Desde, DateOnly Hasta, IReadOnlyList<FilaInventarioDto> ProductoTerminado, IReadOnlyList<FilaInventarioDto> Insumos)
{
    public decimal TerminadoInicial => ProductoTerminado.Sum(f => f.ValorInicial);
    public decimal TerminadoFinal => ProductoTerminado.Sum(f => f.ValorFinal);
    public decimal InsumosInicial => Insumos.Sum(f => f.ValorInicial);
    public decimal InsumosFinal => Insumos.Sum(f => f.ValorFinal);
}
