using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/seguridad")]
public class MiSeguridadApiController : ControllerBase
{
    private readonly IMiSeguridadServicio _miSeguridadServicio;

    public MiSeguridadApiController(IMiSeguridadServicio miSeguridadServicio)
    {
        _miSeguridadServicio = miSeguridadServicio;
    }

    [HttpGet("sesion")]
    [Authorize(Policy = Politicas.SesionIniciada)]
    public async Task<ActionResult<SesionDto>> ObtenerSesion() =>
        Ok(await _miSeguridadServicio.ObtenerSesionAsync());

    // Lo de Mi cuenta y seguridad (passkeys y su reconfirmación) es solo de Administrador y Desarrollador.
    [HttpPost("reconfirmar")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> Reconfirmar(CodigoDto datos)
    {
        await _miSeguridadServicio.ReconfirmarAsync(datos);
        return NoContent();
    }

    [HttpPost("passkeys/opciones")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<ActionResult<OpcionesRegistroPasskeyDto>> ObtenerOpcionesRegistro() =>
        Ok(await _miSeguridadServicio.ObtenerOpcionesRegistroAsync());

    [HttpPost("passkeys")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<ActionResult<PasskeyDto>> RegistrarPasskey(RegistroPasskeyDto datos) =>
        Ok(await _miSeguridadServicio.RegistrarPasskeyAsync(datos));

    [HttpDelete("passkeys/{id:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> EliminarPasskey(int id)
    {
        await _miSeguridadServicio.EliminarPasskeyAsync(id);
        return NoContent();
    }

    [HttpPost("aviso-passkey")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> GuardarAvisoPasskey(AvisoPasskeyDto datos)
    {
        await _miSeguridadServicio.GuardarAvisoPasskeyAsync(datos);
        return NoContent();
    }

    [HttpPost("notificaciones/leidas")]
    public async Task<IActionResult> MarcarTodasLeidas()
    {
        await _miSeguridadServicio.MarcarTodasLeidasAsync();
        return NoContent();
    }
}
