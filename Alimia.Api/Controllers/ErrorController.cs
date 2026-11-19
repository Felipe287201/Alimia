using Alimia.Api.Excepciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Página de error de las vistas (la API y las vistas parciales responden JSON). Llega aquí una excepción
/// (UseExceptionHandler) o una página que no existe (UseStatusCodePagesWithReExecute).
/// </summary>
[Route("error")]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class ErrorController : Controller
{
    public record ErrorVista(int Codigo, string Mensaje);

    private const string NoExiste = "La página o el dato que buscas no existe.";
    private const string Inesperado = "Ocurrió un error inesperado. Inténtalo de nuevo; si sigue pasando, avisa al administrador.";

    [Route("")]
    public IActionResult Excepcion()
    {
        var excepcion = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
        var codigo = excepcion is null ? StatusCodes.Status500InternalServerError : ManejadorExcepcionesGlobal.Clasificar(excepcion).Codigo;
        return Mostrar(codigo, excepcion is ExcepcionNegocio negocio ? negocio.Message : Inesperado);
    }

    [Route("{codigo:int}")]
    public IActionResult Codigo(int codigo) =>
        Mostrar(codigo, codigo == StatusCodes.Status404NotFound ? NoExiste : Inesperado);

    private ViewResult Mostrar(int codigo, string mensaje)
    {
        Response.StatusCode = codigo;
        return View("Error", new ErrorVista(codigo, mensaje));
    }
}
