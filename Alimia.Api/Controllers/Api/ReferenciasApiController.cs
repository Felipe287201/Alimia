using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/referencias")]
// Lo que la pestaña Referencias hace sin recargar: desactivar. Crear y editar son formularios de ReferenciasController.
[Authorize(Policy = Politicas.Inventario)]
public class ReferenciasApiController : ControllerBase
{
    private readonly IReferenciaServicio _referenciaServicio;

    public ReferenciasApiController(IReferenciaServicio referenciaServicio)
    {
        _referenciaServicio = referenciaServicio;
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id)
    {
        await _referenciaServicio.DesactivarAsync(id);
        return NoContent();
    }
}
