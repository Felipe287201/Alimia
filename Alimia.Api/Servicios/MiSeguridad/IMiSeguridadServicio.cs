
namespace Alimia.Api.Servicios.MiSeguridad;

public interface IMiSeguridadServicio
{
    Task<SesionDto> ObtenerSesionAsync();
    Task CambiarClaveAsync(CambiarClaveDto datos);
    Task ReconfirmarAsync(CodigoDto datos);
    Task<IReadOnlyList<PasskeyDto>> ListarPasskeysAsync(CancellationToken cancelacion);
    Task<OpcionesRegistroPasskeyDto> ObtenerOpcionesRegistroAsync();
    Task<PasskeyDto> RegistrarPasskeyAsync(RegistroPasskeyDto datos);
    Task EliminarPasskeyAsync(int id);
    Task GuardarAvisoPasskeyAsync(AvisoPasskeyDto datos);
    Task<IReadOnlyList<NotificacionDto>> ListarNotificacionesAsync(CancellationToken cancelacion);
    Task MarcarTodasLeidasAsync();
}
