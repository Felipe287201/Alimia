using Alimia.Api.Models;

namespace Alimia.Api.Servicios.Produccion;

/// <summary>
/// Cuánto insumo gasta producir una cantidad de una referencia: la receta es de un lote que rinde «Rendimiento»
/// unidades, así que cada insumo se multiplica por cantidad ÷ rendimiento.
/// </summary>
public static class ReglasProduccion
{
    /// <summary>Las cantidades de insumo se guardan con 2 decimales (MovimientosInventario.Cantidad).</summary>
    private const int DecimalesCantidad = 2;
    /// <summary>Referencias.CostoPromedio guarda 2 decimales.</summary>
    private const int DecimalesCosto = 2;

    public record Gasto(Producto Insumo, decimal Cantidad);

    /// <summary>
    /// Insumos que gasta producir <paramref name="cantidad"/> unidades. Lo que al redondear da 0 (una pizca) no se
    /// descuenta. La referencia debe venir con su receta y cada insumo cargado.
    /// </summary>
    public static IReadOnlyList<Gasto> Gastos(Referencia referencia, decimal cantidad) =>
        referencia.Receta
            .Select(l => new Gasto(l.Producto!, Math.Round(l.Cantidad * cantidad / referencia.Rendimiento, DecimalesCantidad)))
            .Where(g => g.Cantidad > 0)
            .ToList();

    /// <summary>Costo promedio tras sumar lo producido: lo que había a su costo más lo nuevo a lo que costó.</summary>
    public static decimal CostoPromedio(decimal existencias, decimal costoActual, decimal cantidadNueva, decimal costoNuevo) =>
        Math.Round((existencias * costoActual + cantidadNueva * costoNuevo) / (existencias + cantidadNueva), DecimalesCosto);
}
