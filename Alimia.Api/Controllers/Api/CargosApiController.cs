using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/admin/cargos")]
// Cargos (Administración › Sedes, áreas y cargos): crear, editar y desactivar. Es decisión del administrador.
[Authorize(Policy = Politicas.Administrador)]
public class CargosApiController : ControllerBase
{
    private readonly ICargoServicio _cargoServicio;

    public CargosApiController(ICargoServicio cargoServicio)
    {
        _cargoServicio = cargoServicio;
    }

    [HttpPost]
    public async Task<IActionResult> Crear(CargoGuardarDto datos)
    {
        await _cargoServicio.CrearAsync(datos);
        return NoContent();
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, CargoGuardarDto datos)
    {
        await _cargoServicio.ActualizarAsync(id, datos);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id)
    {
        await _cargoServicio.DesactivarAsync(id);
        return NoContent();
    }
}
