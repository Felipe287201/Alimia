using Alimia.Api.Controllers.Ayudantes;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Excepciones;

public class ManejadorExcepcionesGlobal : IExceptionHandler
{
    private readonly ILogger<ManejadorExcepcionesGlobal> _logger;

    public ManejadorExcepcionesGlobal(ILogger<ManejadorExcepcionesGlobal> logger)
    {
        _logger = logger;
    }

    /// <summary>Código y título de cada error. Los de negocio llevan su mensaje para la persona; los demás, no.</summary>
    public static (int Codigo, string Titulo) Clasificar(Exception excepcion) => excepcion switch
    {
        RecursoNoEncontradoException => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
        ConflictoException => (StatusCodes.Status409Conflict, "Conflicto con datos existentes"),
        ReglaNegocioException => (StatusCodes.Status400BadRequest, "Regla de negocio no cumplida"),
        CredencialesInvalidasException => (StatusCodes.Status401Unauthorized, "No se pudo iniciar sesión"),
        IngresoVencidoException => (StatusCodes.Status401Unauthorized, "Verificación vencida"),
        MembresiaVencidaException => (StatusCodes.Status402PaymentRequired, "Membresía vencida"),
        AccesoDenegadoException => (StatusCodes.Status403Forbidden, "Acceso denegado"),
        DemasiadosIntentosException => (StatusCodes.Status429TooManyRequests, "Demasiados intentos"),
        _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor")
    };

    /// <summary>A la API y a las vistas parciales se les responde con JSON; las páginas pasan a la página de error.</summary>
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception excepcion, CancellationToken cancelacion)
    {
        var (codigoEstado, titulo) = Clasificar(excepcion);
        if (codigoEstado == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(excepcion, "Error no controlado");
        }
        // UseExceptionHandler ya cambió la ruta a /error: se decide con la ruta original de la petición.
        var rutaOriginal = contexto.Features.Get<IExceptionHandlerPathFeature>()?.Path;
        if (!Paginas.EsDeDatos(rutaOriginal is null ? contexto.Request.Path : new PathString(rutaOriginal), contexto.Request)) return false;

        var detalle = new ProblemDetails
        {
            Status = codigoEstado,
            Title = titulo,
            Detail = excepcion is ExcepcionNegocio ? excepcion.Message : null
        };
        if (excepcion is IngresoVencidoException) detalle.Extensions["codigo"] = "ingreso-vencido";

        contexto.Response.StatusCode = codigoEstado;
        await contexto.Response.WriteAsJsonAsync(detalle, cancelacion);
        return true;
    }
}
