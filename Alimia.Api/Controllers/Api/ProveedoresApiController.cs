using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/proveedores")]
// Inventario › Proveedores: crear, editar y desactivar sin recargar. La lista y el formulario los pinta ProductosController.
[Authorize(Policy = Politicas.Inventario)]
public class ProveedoresApiController : ControllerBase
{
    private readonly IProveedorServicio _proveedorServicio;

    public ProveedoresApiController(IProveedorServicio proveedorServicio)
    {
        _proveedorServicio = proveedorServicio;
    }

    [HttpPost]
    public async Task<ActionResult<ProveedorDto>> Crear(ProveedorGuardarDto datos) =>
        Ok(await _proveedorServicio.CrearAsync(datos));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProveedorDto>> Actualizar(int id, ProveedorGuardarDto datos) =>
        Ok(await _proveedorServicio.ActualizarAsync(id, datos));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id)
    {
        await _proveedorServicio.DesactivarAsync(id);
        return NoContent();
    }
}
