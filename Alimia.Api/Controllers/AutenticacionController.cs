using Alimia.Api.Views.Ayudantes;
using Alimia.Api.Controllers.Ayudantes;
using Alimia.Api.Excepciones;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Pantallas de acceso. El ingreso (contraseña, código o passkey) va por la API desde login.js, porque la passkey
/// solo se puede pedir desde el navegador; recuperar y cambiar la contraseña son formularios que procesa este controlador.
/// </summary>
[Route("autenticacion")]
[AutoValidateAntiforgeryToken]
public class AutenticacionController : Controller
{
    private readonly IAutenticacionServicio _autenticacionServicio;
    private readonly IMiSeguridadServicio _miSeguridadServicio;

    public AutenticacionController(IAutenticacionServicio autenticacionServicio, IMiSeguridadServicio miSeguridadServicio)
    {
        _autenticacionServicio = autenticacionServicio;
        _miSeguridadServicio = miSeguridadServicio;
    }

    [HttpGet("login")]
    [AllowAnonymous]
    public IActionResult Login(string? motivo)
    {
        if (motivo is not null && MotivosSalida.Textos.TryGetValue(motivo, out var texto)) TempData[AvisosPagina.Clave] = texto;
        return View();
    }

    [HttpGet("recuperar")]
    [AllowAnonymous]
    public IActionResult Recuperar() => View(new SolicitudClaveDto());

    /// <summary>
    /// «¿Olvidaste tu contraseña?»: la respuesta es la misma exista o no la cédula,
    /// así nadie puede averiguar quién está registrado.
    /// </summary>
    [HttpPost("recuperar")]
    [AllowAnonymous]
    public async Task<IActionResult> Recuperar(SolicitudClaveDto datos)
    {
        if (!ModelState.IsValid) return View(datos);
        try
        {
            await _autenticacionServicio.SolicitarCambioClaveAsync(datos);
        }
        catch (ExcepcionNegocio error)
        {
            ModelState.AddModelError(string.Empty, error.Message);
            return View(datos);
        }
        return View("SolicitudEnviada");
    }

    [HttpGet("cambiar-clave")]
    [Authorize(Policy = Politicas.SesionIniciada)]
    public IActionResult CambiarClave() => View(new CambiarClaveDto());

    [HttpPost("cambiar-clave")]
    [Authorize(Policy = Politicas.SesionIniciada)]
    public async Task<IActionResult> CambiarClave(CambiarClaveDto datos)
    {
        if (!ModelState.IsValid) return View(datos);
        try
        {
            await _miSeguridadServicio.CambiarClaveAsync(datos);
        }
        catch (ExcepcionNegocio error)
        {
            ModelState.AddModelError(string.Empty, error.Message);
            return View(datos);
        }
        TempData[AvisosPagina.Clave] = "Contraseña cambiada. Se cerraron tus demás sesiones.";
        return Redirect(Paginas.Inicio);
    }

    /// <summary>Cerrar sesión desde un formulario (menú de la cuenta, cierre por inactividad o cambiar contraseña).</summary>
    [HttpPost("salir")]
    [AllowAnonymous]
    public async Task<IActionResult> Salir(string? motivo)
    {
        await _autenticacionServicio.SalirAsync();
        return Redirect(motivo is not null && MotivosSalida.Textos.ContainsKey(motivo) ? $"{Paginas.Ingreso}?motivo={motivo}" : Paginas.Ingreso);
    }
}
