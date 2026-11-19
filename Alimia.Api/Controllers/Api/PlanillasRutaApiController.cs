using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/ventas/planillas")]
// Lo que la planilla de ruta cambia sin recargar: abrirla, los cargues, cerrarla y reabrirla (esto último, el administrador).
[Authorize(Policy = Politicas.Ventas)]
public class PlanillasRutaApiController : ControllerBase
{
    private readonly IPlanillaRutaServicio _planillaServicio;

    public PlanillasRutaApiController(IPlanillaRutaServicio planillaServicio)
    {
        _planillaServicio = planillaServicio;
    }

    [HttpPost]
    public async Task<ActionResult<AvisoDto>> Abrir(AbrirPlanillaDto datos)
    {
        await _planillaServicio.AbrirAsync(datos);
        return Ok(new AvisoDto("Planilla abierta. Lo que quedó en la planilla anterior aparece en «Ayer»."));
    }

    [HttpPost("{id:int}/cargues")]
    public async Task<ActionResult<AvisoDto>> Cargar(int id, CarguePlanillaDto datos)
    {
        var numero = await _planillaServicio.RegistrarCargueAsync(id, datos);
        return Ok(new AvisoDto($"Cargue {numero} registrado. El producto salió de la planta."));
    }

    [HttpPost("{id:int}/cerrar")]
    public async Task<ActionResult<AvisoDto>> Cerrar(int id, CerrarPlanillaDto datos)
    {
        var total = await _planillaServicio.CerrarAsync(id, datos);
        return Ok(new AvisoDto($"Planilla cerrada. Total: {Formatos.Pesos(total)}."));
    }

    /// <summary>Reabrir es decisión del administrador: las devoluciones salen otra vez de la planta.</summary>
    [HttpPost("{id:int}/reabrir")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> Reabrir(int id)
    {
        await _planillaServicio.ReabrirAsync(id);
        return NoContent();
    }
}
