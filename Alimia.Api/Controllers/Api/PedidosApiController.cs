using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/pedidos")]
// El Inventario (existencias, alertas, consumo y pedidos) es para analizar: quien tenga la opción Inventario.
[Authorize(Policy = Politicas.Inventario)]
public class PedidosApiController : ControllerBase
{
    private readonly IPedidoServicio _pedidoServicio;

    public PedidosApiController(IPedidoServicio pedidoServicio)
    {
        _pedidoServicio = pedidoServicio;
    }

    [HttpPost]
    public async Task<ActionResult<PedidoDto>> Crear(CrearPedidoDto datos) =>
        Ok(await _pedidoServicio.CrearAsync(datos));

    [HttpPost("{id:int}/confirmar")]
    public async Task<ActionResult<PedidoDto>> ConfirmarLlegada(int id) =>
        Ok(await _pedidoServicio.ConfirmarLlegadaAsync(id));
}
