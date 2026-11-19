namespace Alimia.Api.Servicios.Resultados;

public interface IResultadoServicio
{
    Task<EstadoResultadosDto> ObtenerEstadoAsync(DateOnly desde, DateOnly hasta, CancellationToken cancelacion);
    /// <summary>Insumos y producto terminado al empezar y al terminar el período, a su costo de hoy.</summary>
    Task<InventarioValorizadoDto> ObtenerInventarioAsync(DateOnly desde, DateOnly hasta, CancellationToken cancelacion);
}
