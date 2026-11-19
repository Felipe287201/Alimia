using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Resultados (solo lectura): la página con el estado de resultados y el inventario valorizado del mes en curso, y las
/// vistas parciales que pide resultados.js al cambiar el período.
/// </summary>
[Route("resultados")]
[Authorize(Policy = Politicas.Resultados)]
public class ResultadosController : PaginaInternaController
{
    private readonly IResultadoServicio _resultadoServicio;

    public ResultadosController(IResultadoServicio resultadoServicio)
    {
        _resultadoServicio = resultadoServicio;
    }

    /// <summary>Del primer día del mes hasta hoy.</summary>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancelacion)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var desde = new DateOnly(hoy.Year, hoy.Month, 1);
        return View(new ResultadosVista(
            await _resultadoServicio.ObtenerEstadoAsync(desde, hoy, cancelacion),
            await _resultadoServicio.ObtenerInventarioAsync(desde, hoy, cancelacion)));
    }

    [HttpGet("estado")]
    public async Task<IActionResult> Estado([FromQuery] DateOnly desde, [FromQuery] DateOnly hasta, CancellationToken cancelacion) =>
        PartialView("_Estado", await _resultadoServicio.ObtenerEstadoAsync(desde, hasta, cancelacion));

    [HttpGet("inventario")]
    public async Task<IActionResult> Inventario([FromQuery] DateOnly desde, [FromQuery] DateOnly hasta, CancellationToken cancelacion) =>
        PartialView("_Inventario", await _resultadoServicio.ObtenerInventarioAsync(desde, hasta, cancelacion));
}
