namespace Alimia.Api.Servicios.Referencias;

public interface IReferenciaServicio
{
    Task<IReadOnlyList<ReferenciaDto>> ListarAsync(CancellationToken cancelacion);
    Task<ReferenciaGuardarDto> ObtenerParaEditarAsync(int id, CancellationToken cancelacion);
    Task<IReadOnlyList<InsumoRecetaDto>> ListarInsumosAsync(CancellationToken cancelacion);
    Task<ReferenciaDto> CrearAsync(ReferenciaGuardarDto datos);
    Task<ReferenciaDto> ActualizarAsync(int id, ReferenciaGuardarDto datos);
    Task DesactivarAsync(int id);
}
