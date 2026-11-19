using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/clientes")]
// Clientes y listas de precios: crear, editar y desactivar sin recargar. Es decisión del administrador.
[Authorize(Policy = Politicas.Administrador)]
public class ClientesApiController : ControllerBase
{
    private readonly IClienteServicio _clienteServicio;

    public ClientesApiController(IClienteServicio clienteServicio)
    {
        _clienteServicio = clienteServicio;
    }

    [HttpPost]
    public async Task<ActionResult<ClienteDto>> Crear(ClienteGuardarDto datos) =>
        Ok(await _clienteServicio.CrearAsync(datos));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ClienteDto>> Actualizar(int id, ClienteGuardarDto datos) =>
        Ok(await _clienteServicio.ActualizarAsync(id, datos));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id)
    {
        await _clienteServicio.DesactivarAsync(id);
        return NoContent();
    }

    [HttpPost("listas")]
    public async Task<ActionResult<ListaPrecioDto>> CrearLista(ListaPrecioGuardarDto datos) =>
        Ok(await _clienteServicio.CrearListaAsync(datos));

    [HttpPut("listas/{id:int}")]
    public async Task<ActionResult<ListaPrecioDto>> ActualizarLista(int id, ListaPrecioGuardarDto datos) =>
        Ok(await _clienteServicio.ActualizarListaAsync(id, datos));

    [HttpDelete("listas/{id:int}")]
    public async Task<IActionResult> DesactivarLista(int id)
    {
        await _clienteServicio.DesactivarListaAsync(id);
        return NoContent();
    }
}
