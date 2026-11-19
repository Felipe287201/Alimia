using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Asistencia. El empleado marca su ingreso (con foto) y su salida; el Administrador solo supervisa: quién trabaja hoy
/// y las tablets de marcación. Marcar, autorizar y desactivar van por la API desde asistencia.js (la foto sale de la
/// cámara del navegador); las partes que cambian son vistas parciales.
/// </summary>
[Route("asistencia")]
[Authorize(Policy = Politicas.Asistencia)]
public class AsistenciaController : PaginaInternaController
{
    private const int TabletsPorPagina = 8;

    private readonly IAsistenciaServicio _asistenciaServicio;

    public AsistenciaController(IAsistenciaServicio asistenciaServicio)
    {
        _asistenciaServicio = asistenciaServicio;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancelacion) =>
        View(User.NivelAcceso() >= NivelesAcceso.Supervisor
            ? new AsistenciaVista(null, await HoyAsync(new Dictionary<string, int>(), cancelacion), await TabletsAsync(1, cancelacion))
            : new AsistenciaVista(await _asistenciaServicio.ObtenerMiEstadoAsync(), null, null));

    [HttpGet("mia")]
    public async Task<IActionResult> Mia() => PartialView("_MiAsistencia", await _asistenciaServicio.ObtenerMiEstadoAsync());

    /// <summary>
    /// Plano y lista de hoy (se refresca cada minuto). sede[] y pagina[] van en pares: la página de la lista en que
    /// estaba cada sede, para no devolverla a la primera al refrescar.
    /// </summary>
    [HttpGet("hoy")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> Hoy([FromQuery] string[] sede, [FromQuery] int[] pagina, CancellationToken cancelacion) =>
        PartialView("_Hoy", await HoyAsync(sede.Zip(pagina).ToDictionary(p => p.First, p => p.Second), cancelacion));

    /// <summary>Otra página de la lista de una sede.</summary>
    [HttpGet("hoy/sede")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> HoySede(string sede, int pagina, CancellationToken cancelacion)
    {
        var hoy = await HoyAsync(new Dictionary<string, int> { [sede] = pagina }, cancelacion);
        return PartialView("_HoyGrupo", hoy.Sedes.FirstOrDefault(s => s.Nombre == sede)
                                       ?? throw new RecursoNoEncontradoException("La sede", sede));
    }

    [HttpGet("tablets")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> Tablets(CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_Tablets", await TabletsAsync(pagina, cancelacion));

    private async Task<HoyAsistenciaVista> HoyAsync(IReadOnlyDictionary<string, int> paginas, CancellationToken cancelacion) =>
        HoyAsistenciaVista.Armar(await _asistenciaServicio.ListarHoyAsync(cancelacion), await _asistenciaServicio.ListarAreasPlanoAsync(cancelacion), paginas);

    private async Task<PaginaResultado<PuntoMarcacionDto>> TabletsAsync(int pagina, CancellationToken cancelacion) =>
        PaginaResultado<PuntoMarcacionDto>.DeLista(await _asistenciaServicio.ListarPuntosAsync(cancelacion), pagina, TabletsPorPagina);
}
