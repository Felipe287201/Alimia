namespace Alimia.Api.Servicios.Temporadas;

public interface ITemporadaServicio
{
    Task<TemporadaActualDto?> ObtenerActualAsync(CancellationToken cancelacion);
    Task<ImagenTemporadaDto> ObtenerImagenAsync(int id, CancellationToken cancelacion);
    Task<IReadOnlyList<TemporadaDto>> ListarAsync(CancellationToken cancelacion);
    Task<TemporadaDto> CrearAsync(GuardarTemporadaDto datos);
    Task<TemporadaDto> ActualizarAsync(int id, GuardarTemporadaDto datos);
    Task EliminarAsync(int id);
}
