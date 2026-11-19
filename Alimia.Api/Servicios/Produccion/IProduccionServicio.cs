namespace Alimia.Api.Servicios.Produccion;

public interface IProduccionServicio
{
    Task<PlanDto> ObtenerPlanAsync(DateOnly fecha, CancellationToken cancelacion);
    Task GuardarPlanAsync(GuardarPlanDto datos);
    Task<ProducidoDto> RegistrarProducidoAsync(int planId, int referenciaId, decimal cantidad);
    Task<IReadOnlyList<ProductoTerminadoDto>> ListarTerminadoAsync(CancellationToken cancelacion);
    Task<ConteoRegistradoDto> ContarTerminadoAsync(ContarTerminadoDto datos);
}
