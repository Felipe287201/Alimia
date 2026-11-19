using Alimia.Api.Controllers.Ayudantes;
using Alimia.Api.Models;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>Portada tras ingresar (solo el logo: la navegación es el menú ☰) y la guía «Primeros pasos» de la ayuda «?».</summary>
public class InicioController : PaginaInternaController
{
    public const string RutaPrimerosPasos = "/inicio/primeros-pasos";

    private readonly IInicioServicio _inicioServicio;

    public InicioController(IInicioServicio inicioServicio)
    {
        _inicioServicio = inicioServicio;
    }

    [HttpGet("/")]
    public IActionResult Raiz() => Redirect(Paginas.Inicio);

    /// <summary>El Desarrollador que aún no entra a una empresa no tiene opciones: va a escoger una.</summary>
    [HttpGet(Paginas.Inicio)]
    public IActionResult Index() =>
        User.EmpresaId() is null && User.NivelAcceso() >= NivelesAcceso.Desarrollador ? Redirect(Paginas.Empresas) : View();

    /// <summary>La guía del administrador, que ayuda.js abre con «¿Quieres que te guíe paso a paso?».</summary>
    [HttpGet(RutaPrimerosPasos)]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> PrimerosPasos(CancellationToken cancelacion) =>
        PartialView("_PrimerosPasos", new PrimerosPasosVista(await _inicioServicio.PrimerosPasosAsync(cancelacion)));
}
