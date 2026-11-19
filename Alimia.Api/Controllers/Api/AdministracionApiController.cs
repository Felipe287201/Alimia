using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = Politicas.Administrador)]
public class AdministracionApiController : ControllerBase
{
    private readonly IAdministracionServicio _administracionServicio;

    public AdministracionApiController(IAdministracionServicio administracionServicio)
    {
        _administracionServicio = administracionServicio;
    }

    [HttpPost("solicitudes/{id:int}/aprobar")]
    public async Task<ActionResult<ClaveTemporalDto>> AprobarSolicitud(int id, ResolverSolicitudDto datos)
    {
        var claveTemporal = await _administracionServicio.AprobarSolicitudAsync(id, datos);
        return claveTemporal is null ? NoContent() : Ok(claveTemporal);
    }

    [HttpPost("solicitudes/{id:int}/rechazar")]
    public async Task<IActionResult> RechazarSolicitud(int id, ResolverSolicitudDto datos)
    {
        await _administracionServicio.RechazarSolicitudAsync(id, datos);
        return NoContent();
    }

    [HttpPut("accesos/{rolId:int}")]
    public async Task<IActionResult> GuardarAccesosPerfil(int rolId, GuardarAccesosPerfilDto datos)
    {
        await _administracionServicio.GuardarAccesosPerfilAsync(rolId, datos);
        return NoContent();
    }

    [HttpPost("usuarios")]
    public async Task<ActionResult<ClaveTemporalDto>> CrearUsuario(CrearUsuarioDto datos) =>
        Ok(await _administracionServicio.CrearUsuarioAsync(datos));

    [HttpPut("usuarios/{id:int}")]
    public async Task<IActionResult> EditarUsuario(int id, DatosUsuarioDto datos)
    {
        await _administracionServicio.EditarUsuarioAsync(id, datos);
        return NoContent();
    }

    [HttpPost("usuarios/{id:int}/clave-temporal")]
    public async Task<ActionResult<ClaveTemporalDto>> AsignarClaveTemporal(int id) =>
        Ok(await _administracionServicio.AsignarClaveTemporalAsync(id));

    [HttpPost("usuarios/{id:int}/reiniciar-metodos")]
    public async Task<IActionResult> ReiniciarMetodos(int id)
    {
        await _administracionServicio.ReiniciarMetodosAsync(id);
        return NoContent();
    }

    [HttpPost("usuarios/{id:int}/desbloquear")]
    public async Task<IActionResult> Desbloquear(int id)
    {
        await _administracionServicio.DesbloquearAsync(id);
        return NoContent();
    }

    [HttpPut("usuarios/{id:int}/activo")]
    public async Task<IActionResult> CambiarActivo(int id, CambiarActivoDto datos)
    {
        await _administracionServicio.CambiarActivoAsync(id, datos);
        return NoContent();
    }

    [HttpPut("configuracion/{clave}")]
    [Authorize(Policy = Politicas.Desarrollador)]
    public async Task<ActionResult<ParametroDto>> ActualizarParametro(string clave, ActualizarParametroDto datos) =>
        Ok(await _administracionServicio.ActualizarParametroAsync(clave, datos));
}
