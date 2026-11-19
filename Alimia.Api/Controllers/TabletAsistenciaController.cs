using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Tablet de la entrada: no tiene sesión; cada persona marca con su cédula. Solo funciona si un Administrador
/// autorizó el equipo (cookie de equipo autorizado, que exige también la API de marcación).
/// </summary>
[Route("asistencia/tablet")]
[AllowAnonymous]
public class TabletAsistenciaController : Controller
{
    private readonly IAsistenciaServicio _asistenciaServicio;

    public TabletAsistenciaController(IAsistenciaServicio asistenciaServicio)
    {
        _asistenciaServicio = asistenciaServicio;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _asistenciaServicio.ObtenerEstadoTabletAsync());
}
