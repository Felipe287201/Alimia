using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/admin/sedes")]
// Sedes y áreas de trabajo (Administración › Sedes y áreas): crear, editar y desactivar. Es decisión del administrador.
[Authorize(Policy = Politicas.Administrador)]
public class SedesApiController : ControllerBase
{
    private readonly ISedeServicio _sedeServicio;

    public SedesApiController(ISedeServicio sedeServicio)
    {
        _sedeServicio = sedeServicio;
    }

    [HttpPost]
    public async Task<IActionResult> CrearSede(SedeGuardarDto datos)
    {
        await _sedeServicio.CrearSedeAsync(datos);
        return NoContent();
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> ActualizarSede(int id, SedeGuardarDto datos)
    {
        await _sedeServicio.ActualizarSedeAsync(id, datos);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DesactivarSede(int id)
    {
        await _sedeServicio.DesactivarSedeAsync(id);
        return NoContent();
    }

    [HttpPost("areas")]
    public async Task<IActionResult> CrearArea(AreaGuardarDto datos)
    {
        await _sedeServicio.CrearAreaAsync(datos);
        return NoContent();
    }

    [HttpPut("areas/{id:int}")]
    public async Task<IActionResult> ActualizarArea(int id, AreaGuardarDto datos)
    {
        await _sedeServicio.ActualizarAreaAsync(id, datos);
        return NoContent();
    }

    [HttpDelete("areas/{id:int}")]
    public async Task<IActionResult> DesactivarArea(int id)
    {
        await _sedeServicio.DesactivarAreaAsync(id);
        return NoContent();
    }
}
