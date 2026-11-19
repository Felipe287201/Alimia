using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Alimia.Api.Controllers;

/// <summary>
/// Base de las páginas con menú y encabezado. Exige sesión completa (la política por defecto) y entrega a la
/// plantilla los datos de la sesión.
/// </summary>
[Authorize]
[ServiceFilter(typeof(DatosSesionFiltro))]
public abstract class PaginaInternaController : Controller;

/// <summary>Nombre, rol, opciones del menú, notificaciones y avisos de la sesión, para la plantilla _Layout.</summary>
public class DatosSesionFiltro : IAsyncActionFilter
{
    public const string Clave = "Sesion";

    private readonly IMiSeguridadServicio _miSeguridadServicio;

    public DatosSesionFiltro(IMiSeguridadServicio miSeguridadServicio)
    {
        _miSeguridadServicio = miSeguridadServicio;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext contexto, ActionExecutionDelegate siguiente)
    {
        if (contexto.Controller is Controller controlador)
            controlador.ViewData[Clave] = await _miSeguridadServicio.ObtenerSesionAsync();
        await siguiente();
    }
}
