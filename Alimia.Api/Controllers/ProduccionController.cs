using Alimia.Api.Models;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Producción: la página con el plan del día y el producto terminado. El plan de otra fecha y las listas que cambian
/// tras guardar son vistas parciales que pide produccion.js; guardar, registrar lo producido y contar van por la API.
/// </summary>
[Route("produccion")]
[Authorize(Policy = Politicas.Produccion)]
public class ProduccionController : PaginaInternaController
{
    private readonly IProduccionServicio _produccionServicio;

    public ProduccionController(IProduccionServicio produccionServicio)
    {
        _produccionServicio = produccionServicio;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancelacion) =>
        View(new ProduccionVista(
            await PlanAsync(DateOnly.FromDateTime(DateTime.Today), cancelacion),
            await _produccionServicio.ListarTerminadoAsync(cancelacion)));

    [HttpGet("plan")]
    public async Task<IActionResult> Plan(DateOnly fecha, CancellationToken cancelacion) =>
        PartialView("_Plan", await PlanAsync(fecha, cancelacion));

    /// <summary>El plan lo cambia el administrador (la API también lo exige: Politicas.Administrador).</summary>
    private async Task<PlanVista> PlanAsync(DateOnly fecha, CancellationToken cancelacion) =>
        new(await _produccionServicio.ObtenerPlanAsync(fecha, cancelacion), User.NivelAcceso() >= NivelesAcceso.Total);

    [HttpGet("terminado")]
    public async Task<IActionResult> Terminado(CancellationToken cancelacion) =>
        PartialView("_Terminado", await _produccionServicio.ListarTerminadoAsync(cancelacion));
}
