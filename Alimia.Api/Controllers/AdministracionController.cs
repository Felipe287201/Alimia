using Alimia.Api.Models;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Alimia.Api.Controllers.Ayudantes;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Administración: empresas, solicitudes de seguridad, usuarios, sedes, áreas y cargos, configuraciones, temporadas del login y auditoría.
/// Las listas y formularios son vistas parciales que pide administracion.js; los cambios van por la API
/// (que también audita y exige el nivel de cada acción).
/// </summary>
[Route("administracion")]
[Authorize(Policy = Politicas.Administrador)]
public class AdministracionController : PaginaInternaController
{
    private const int EventosPorPagina = 20;

    private readonly IAdministracionServicio _administracionServicio;
    private readonly ITemporadaServicio _temporadaServicio;
    private readonly ISedeServicio _sedeServicio;
    private readonly ICargoServicio _cargoServicio;
    private readonly IEmpresaServicio _empresaServicio;

    public AdministracionController(IAdministracionServicio administracionServicio, ITemporadaServicio temporadaServicio,
        ISedeServicio sedeServicio, ICargoServicio cargoServicio, IEmpresaServicio empresaServicio)
    {
        _empresaServicio = empresaServicio;
        _administracionServicio = administracionServicio;
        _temporadaServicio = temporadaServicio;
        _sedeServicio = sedeServicio;
        _cargoServicio = cargoServicio;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancelacion)
    {
        // Solo el Desarrollador llega aquí sin empresa (la política lo permite): ve su panel general.
        var enEmpresa = User.EmpresaId() is not null;
        return View(new AdministracionVista(
            enEmpresa ? null : await EmpresasAsync(cancelacion),
            enEmpresa ? await _administracionServicio.ListarSolicitudesAsync(EstadosSolicitud.Pendiente, cancelacion) : null,
            enEmpresa ? await UsuariosAsync(cancelacion) : null,
            enEmpresa ? null : await _administracionServicio.ListarParametrosAsync(cancelacion),
            enEmpresa ? null : await _temporadaServicio.ListarAsync(cancelacion),
            enEmpresa ? await _sedeServicio.ListarAsync(cancelacion) : null,
            enEmpresa ? await _cargoServicio.ListarAsync(cancelacion) : null,
            await AuditoriaAsync(1, cancelacion)));
    }

    /// <summary>Pendientes; con historial, también las resueltas.</summary>
    [HttpGet("solicitudes")]
    public async Task<IActionResult> Solicitudes(bool historial, CancellationToken cancelacion) =>
        PartialView("_Solicitudes", await _administracionServicio.ListarSolicitudesAsync(historial ? null : EstadosSolicitud.Pendiente, cancelacion));

    [HttpGet("usuarios")]
    public async Task<IActionResult> Usuarios(CancellationToken cancelacion) => PartialView("_Usuarios", await UsuariosAsync(cancelacion));

    /// <summary>Campos del formulario de usuario: vacíos para crear o con sus datos para editar.</summary>
    [HttpGet("usuario")]
    public async Task<IActionResult> FormularioUsuario(int? id, CancellationToken cancelacion) =>
        PartialView("_FormularioUsuario", new FormularioUsuarioVista(
            id is { } usuarioId ? await _administracionServicio.ObtenerUsuarioAsync(usuarioId, cancelacion) : null,
            await _administracionServicio.ListarCargosAsync(cancelacion),
            await _administracionServicio.ListarRolesAsync(cancelacion),
            await _administracionServicio.ListarAreasTrabajoAsync(cancelacion), await _administracionServicio.CamposUsuarioAsync(cancelacion)));

    [HttpGet("accesos")]
    public async Task<IActionResult> Accesos(CancellationToken cancelacion) =>
        PartialView("_Accesos", await _administracionServicio.ListarAccesosPerfilesAsync(cancelacion));

    [HttpGet("empresas")]
    [Authorize(Policy = Politicas.Desarrollador)]
    public async Task<IActionResult> Empresas(CancellationToken cancelacion) => PartialView("_Empresas", await EmpresasAsync(cancelacion));

    /// <summary>Campos de la empresa: vacíos para crearla (con su administrador) o con sus datos y opciones para editarla.</summary>
    [HttpGet("empresa")]
    [Authorize(Policy = Politicas.Desarrollador)]
    public async Task<IActionResult> FormularioEmpresa(int? id, CancellationToken cancelacion) =>
        PartialView("_FormularioEmpresa", id is { } empresaId ? await _empresaServicio.ObtenerAsync(empresaId, cancelacion) : null);

    /// <summary>«Volver a mis empresas» (menú de la cuenta): la sesión del Desarrollador sale de la empresa.</summary>
    [HttpPost("salir-empresa")]
    [Authorize(Policy = Politicas.Desarrollador)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SalirDeEmpresa()
    {
        await _empresaServicio.SalirAsync();
        return Redirect(Paginas.Empresas);
    }

    [HttpGet("parametros")]
    [Authorize(Policy = Politicas.Desarrollador)]
    public async Task<IActionResult> Parametros(CancellationToken cancelacion) =>
        PartialView("_Parametros", await _administracionServicio.ListarParametrosAsync(cancelacion));

    [HttpGet("temporadas")]
    [Authorize(Policy = Politicas.Desarrollador)]
    public async Task<IActionResult> Temporadas(CancellationToken cancelacion) =>
        PartialView("_Temporadas", await _temporadaServicio.ListarAsync(cancelacion));

    [HttpGet("sedes")]
    public async Task<IActionResult> Sedes(CancellationToken cancelacion) =>
        PartialView("_Sedes", await _sedeServicio.ListarAsync(cancelacion));

    /// <summary>Campos de la sede: vacíos para crear o con su nombre para editar.</summary>
    [HttpGet("sede")]
    public async Task<IActionResult> FormularioSede(int? id, CancellationToken cancelacion) =>
        PartialView("_FormularioSede", id is { } sedeId ? await _sedeServicio.ObtenerSedeAsync(sedeId, cancelacion) : null);

    /// <summary>Campos del área: vacíos (con la sede de donde se pidió) o con sus datos para editar.</summary>
    [HttpGet("area")]
    public async Task<IActionResult> FormularioArea(int? id, int? sedeId, CancellationToken cancelacion) =>
        PartialView("_FormularioArea", new FormularioAreaVista(
            id is { } areaId ? await _sedeServicio.ObtenerAreaAsync(areaId, cancelacion) : null,
            await _sedeServicio.ListarSedesAsync(cancelacion), sedeId));

    [HttpGet("cargos")]
    public async Task<IActionResult> Cargos(CancellationToken cancelacion) =>
        PartialView("_Cargos", await _cargoServicio.ListarAsync(cancelacion));

    /// <summary>Campos del cargo: vacíos para crear o con sus datos para editar.</summary>
    [HttpGet("cargo")]
    public async Task<IActionResult> FormularioCargo(int? id, CancellationToken cancelacion) =>
        PartialView("_FormularioCargo", id is { } cargoId ? await _cargoServicio.ObtenerAsync(cargoId, cancelacion) : null);

    [HttpGet("auditoria")]
    public async Task<IActionResult> Auditoria(CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_Auditoria", await AuditoriaAsync(pagina, cancelacion));

    private async Task<EmpresasVista> EmpresasAsync(CancellationToken cancelacion) =>
        new(await _empresaServicio.ListarAsync(cancelacion), User.EmpresaId());

    private async Task<UsuariosVista> UsuariosAsync(CancellationToken cancelacion) =>
        new(await _administracionServicio.ListarUsuariosAsync(cancelacion), User.UsuarioId());

    private Task<PaginaResultado<EventoAuditoriaDto>> AuditoriaAsync(int pagina, CancellationToken cancelacion) =>
        _administracionServicio.ListarAuditoriaAsync(new PaginacionFiltro { Pagina = Math.Max(1, pagina), TamanoPagina = EventosPorPagina }, cancelacion);
}
