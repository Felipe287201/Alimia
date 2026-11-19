using Alimia.Api.Models.Vistas;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Mi cuenta y seguridad: contraseña, app autenticadora y passkeys. Agregar o quitar una passkey se hace desde
/// seguridad.js con la API, porque la passkey solo se crea en el navegador; la lista la pinta el servidor.
/// </summary>
[Route("seguridad")]
public class SeguridadController : PaginaInternaController
{
    private readonly IMiSeguridadServicio _miSeguridadServicio;

    public SeguridadController(IMiSeguridadServicio miSeguridadServicio)
    {
        _miSeguridadServicio = miSeguridadServicio;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancelacion) => View(await PasskeysAsync(cancelacion));

    [HttpGet("passkeys")]
    public async Task<IActionResult> Passkeys(CancellationToken cancelacion) => PartialView("_Passkeys", await PasskeysAsync(cancelacion));

    /// <summary>Lista de la ventana de notificaciones del encabezado (la abre sesion.js).</summary>
    [HttpGet("notificaciones")]
    public async Task<IActionResult> Notificaciones(CancellationToken cancelacion) =>
        PartialView("_Notificaciones", await _miSeguridadServicio.ListarNotificacionesAsync(cancelacion));

    private async Task<PasskeysVista> PasskeysAsync(CancellationToken cancelacion)
    {
        var sesion = (SesionDto)ViewData[DatosSesionFiltro.Clave]!;
        return new PasskeysVista(await _miSeguridadServicio.ListarPasskeysAsync(cancelacion), sesion.PasskeysHabilitado, sesion.DobleFactorActivo);
    }
}
