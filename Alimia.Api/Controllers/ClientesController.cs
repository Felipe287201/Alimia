using Alimia.Api.Models;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Clientes: la página con los clientes y las listas de precios, y las vistas parciales que pide clientes.js
/// (filas que cambian tras guardar y los formularios, que solo abre el administrador). Guardar va por la API.
/// </summary>
[Route("clientes")]
[Authorize(Policy = Politicas.Clientes)]
public class ClientesController : PaginaInternaController
{
    private readonly IClienteServicio _clienteServicio;

    public ClientesController(IClienteServicio clienteServicio)
    {
        _clienteServicio = clienteServicio;
    }

    private bool PuedeEditar => User.NivelAcceso() >= NivelesAcceso.Total;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancelacion) =>
        View(new ClientesVista(await FilasClientesAsync(cancelacion), await FilasListasAsync(cancelacion)));

    [HttpGet("lista")]
    public async Task<IActionResult> Lista(CancellationToken cancelacion) =>
        PartialView("_ListaClientes", await FilasClientesAsync(cancelacion));

    [HttpGet("listas-precios")]
    public async Task<IActionResult> ListasPrecios(CancellationToken cancelacion) =>
        PartialView("_ListasPrecios", await FilasListasAsync(cancelacion));

    /// <summary>Campos del cliente: vacíos para crear o con sus datos para editar.</summary>
    [HttpGet("cliente")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> FormularioCliente(int? id, CancellationToken cancelacion) =>
        PartialView("_FormularioCliente", new FormularioClienteVista(
            id is { } clienteId ? await _clienteServicio.ObtenerAsync(clienteId, cancelacion) : null,
            await _clienteServicio.ListarListasAsync(cancelacion)));

    /// <summary>Campos de la lista con todas las referencias: vacíos para crear o con sus precios para editar.</summary>
    [HttpGet("lista-precios")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> FormularioLista(int? id, CancellationToken cancelacion) =>
        PartialView("_FormularioLista", await _clienteServicio.ObtenerListaAsync(id, cancelacion));

    private async Task<FilasClientesVista> FilasClientesAsync(CancellationToken cancelacion) =>
        new(await _clienteServicio.ListarAsync(cancelacion), PuedeEditar);

    private async Task<FilasListasVista> FilasListasAsync(CancellationToken cancelacion) =>
        new(await _clienteServicio.ListarListasAsync(cancelacion), PuedeEditar);
}
