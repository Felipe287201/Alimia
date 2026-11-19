namespace Alimia.Api.Servicios.Consumo;

public interface IConsumoServicio
{
    /// <param name="productoId">Si no se indica, se usa el insumo más consumido en los últimos 90 días.</param>
    /// <returns>null si no se indica y la empresa aún no tiene insumos activos.</returns>
    Task<ConsumoDto?> ObtenerAsync(int? productoId, string periodo, CancellationToken cancelacion);
}
