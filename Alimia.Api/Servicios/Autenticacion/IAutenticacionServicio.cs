
namespace Alimia.Api.Servicios.Autenticacion;

public interface IAutenticacionServicio
{
    Task<RespuestaIngreso> IngresarAsync(IngresoDto datos);
    Task<ConfiguracionTotpDto> ObtenerConfiguracionTotpAsync();
    Task<RespuestaIngreso> ConfirmarTotpAsync(CodigoDto datos);
    Task<RespuestaIngreso> VerificarCodigoAsync(CodigoDto datos);
    Task<OpcionesPasskeyIngresoDto> ObtenerOpcionesPasskeyAsync();
    Task<RespuestaIngreso> VerificarPasskeyAsync(AsercionPasskeyDto datos);
    Task SolicitarReinicioAsync(SolicitudReinicioDto datos);
    Task SolicitarCambioClaveAsync(SolicitudClaveDto datos);
    Task SalirAsync();
}
