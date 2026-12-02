
namespace Alimia.Api.Servicios.Administracion;

public interface IAdministracionServicio
{
    Task<IReadOnlyList<SolicitudReinicioVistaDto>> ListarSolicitudesAsync(string? estado, CancellationToken cancelacion);
    /// <returns>La contraseña temporal si la solicitud era de contraseña; null si era de métodos.</returns>
    Task<ClaveTemporalDto?> AprobarSolicitudAsync(int id, ResolverSolicitudDto datos);
    Task RechazarSolicitudAsync(int id, ResolverSolicitudDto datos);

    Task<IReadOnlyList<UsuarioSeguridadDto>> ListarUsuariosAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<RolOpcionDto>> ListarRolesAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<OpcionDto>> ListarCargosAsync(CancellationToken cancelacion);
    Task<IReadOnlyList<OpcionDto>> ListarAreasTrabajoAsync(CancellationToken cancelacion);
    Task<CamposUsuarioDto> CamposUsuarioAsync(CancellationToken cancelacion);
    Task<AccesosPerfilesDto> ListarAccesosPerfilesAsync(CancellationToken cancelacion);
    Task GuardarAccesosPerfilAsync(int rolId, GuardarAccesosPerfilDto datos);
    Task<ClaveTemporalDto?> CrearUsuarioAsync(CrearUsuarioDto datos);
    Task<UsuarioEdicionDto> ObtenerUsuarioAsync(int id, CancellationToken cancelacion);
    Task<ClaveTemporalDto?> EditarUsuarioAsync(int id, DatosUsuarioDto datos);
    Task<ClaveTemporalDto> AsignarClaveTemporalAsync(int id);
    Task ReiniciarMetodosAsync(int id);
    Task DesbloquearAsync(int id);
    Task CambiarActivoAsync(int id, CambiarActivoDto datos);

    Task<IReadOnlyList<ParametroDto>> ListarParametrosAsync(CancellationToken cancelacion);
    Task<ParametroDto> ActualizarParametroAsync(string clave, ActualizarParametroDto datos);

    Task<PaginaResultado<EventoAuditoriaDto>> ListarAuditoriaAsync(PaginacionFiltro filtro, CancellationToken cancelacion);
}
