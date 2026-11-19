using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AutenticacionApiController : ControllerBase
{
    private readonly IAutenticacionServicio _autenticacionServicio;

    public AutenticacionApiController(IAutenticacionServicio autenticacionServicio)
    {
        _autenticacionServicio = autenticacionServicio;
    }

    [HttpPost("ingresar")]
    public async Task<ActionResult<RespuestaIngreso>> Ingresar(IngresoDto datos) =>
        Ok(await _autenticacionServicio.IngresarAsync(datos));

    [HttpGet("totp/configuracion")]
    public async Task<ActionResult<ConfiguracionTotpDto>> ObtenerConfiguracionTotp() =>
        Ok(await _autenticacionServicio.ObtenerConfiguracionTotpAsync());

    [HttpPost("totp/configurar")]
    public async Task<ActionResult<RespuestaIngreso>> ConfirmarTotp(CodigoDto datos) =>
        Ok(await _autenticacionServicio.ConfirmarTotpAsync(datos));

    [HttpPost("totp/verificar")]
    public async Task<ActionResult<RespuestaIngreso>> VerificarCodigo(CodigoDto datos) =>
        Ok(await _autenticacionServicio.VerificarCodigoAsync(datos));

    [HttpPost("passkey/opciones")]
    public async Task<ActionResult<OpcionesPasskeyIngresoDto>> ObtenerOpcionesPasskey() =>
        Ok(await _autenticacionServicio.ObtenerOpcionesPasskeyAsync());

    [HttpPost("passkey/verificar")]
    public async Task<ActionResult<RespuestaIngreso>> VerificarPasskey(AsercionPasskeyDto datos) =>
        Ok(await _autenticacionServicio.VerificarPasskeyAsync(datos));

    [HttpPost("solicitar-reinicio")]
    public async Task<IActionResult> SolicitarReinicio(SolicitudReinicioDto datos)
    {
        await _autenticacionServicio.SolicitarReinicioAsync(datos);
        return NoContent();
    }

    [HttpPost("salir")]
    public async Task<IActionResult> Salir()
    {
        await _autenticacionServicio.SalirAsync();
        return NoContent();
    }
}
