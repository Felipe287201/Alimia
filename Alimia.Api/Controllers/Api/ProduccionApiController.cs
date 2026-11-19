using Alimia.Api.Controllers.Ayudantes;
using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/produccion")]
// Lo que la página de Producción cambia sin recargar: guardar el plan, registrar lo producido y contar el producto terminado.
[Authorize(Policy = Politicas.Produccion)]
public class ProduccionApiController : ControllerBase
{
    private readonly IProduccionServicio _produccionServicio;

    public ProduccionApiController(IProduccionServicio produccionServicio)
    {
        _produccionServicio = produccionServicio;
    }

    /// <summary>Decidir qué se produce es del administrador; el empleado registra lo que salió y cuenta.</summary>
    [HttpPut("planes")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> GuardarPlan(GuardarPlanDto datos)
    {
        await _produccionServicio.GuardarPlanAsync(datos);
        return NoContent();
    }

    [HttpPost("planes/{planId:int}/referencias/{referenciaId:int}/producido")]
    public async Task<ActionResult<AvisoDto>> RegistrarProducido(int planId, int referenciaId, RegistrarProducidoDto datos)
    {
        var producido = await _produccionServicio.RegistrarProducidoAsync(planId, referenciaId, datos.Cantidad);
        return Ok(new AvisoDto($"{Formatos.Numero(producido.Cantidad)} {ProduccionServicio.UnidadTerminado} de {producido.Referencia} " +
                               $"a {Formatos.Pesos(producido.CostoUnitario)} cada una. Los insumos ya se descontaron."));
    }

    [HttpPost("conteos")]
    public async Task<ActionResult<AvisoDto>> Contar(ContarTerminadoDto datos) =>
        Ok(new AvisoDto(AvisosConteo.Texto(await _produccionServicio.ContarTerminadoAsync(datos))));
}
