namespace Alimia.Api.Servicios.Asistencia;

public interface IAsistenciaServicio
{
    Task<EstadoMarcacionDto> ObtenerMiEstadoAsync();
    Task<ResultadoMarcacionDto> MarcarDesdeCelularAsync(MarcarDesdeCelularDto datos);
    Task<IReadOnlyList<AsistenciaHoyDto>> ListarHoyAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<AreaPlanoDto>> ListarAreasPlanoAsync(CancellationToken cancelacion);
    Task<FotoAsistenciaDto> ObtenerFotoAsync(int id, CancellationToken cancelacion);

    Task<EstadoPuntoDto> ObtenerEstadoTabletAsync();
    Task<EstadoMarcacionDto> ConsultarEnTabletAsync(CedulaDto datos);
    Task<ResultadoMarcacionDto> MarcarEnTabletAsync(MarcarEnTabletDto datos);

    Task<IReadOnlyList<PuntoMarcacionDto>> ListarPuntosAsync(CancellationToken cancelacion);
    Task<PuntoMarcacionDto> AutorizarEsteEquipoAsync(CrearPuntoMarcacionDto datos);
    Task DesactivarPuntoAsync(int id);
}
