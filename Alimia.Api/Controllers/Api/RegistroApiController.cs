using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/registro")]
[Authorize(Policy = Politicas.Registro)]
public class RegistroApiController : ControllerBase
{
    private readonly IRegistroServicio _registroServicio;
    private readonly IPedidoServicio _pedidoServicio;

    public RegistroApiController(IRegistroServicio registroServicio, IPedidoServicio pedidoServicio)
    {
        _registroServicio = registroServicio;
        _pedidoServicio = pedidoServicio;
    }

    [HttpGet("insumos")]
    public async Task<ActionResult<InsumosRegistroDto>> BuscarInsumos([FromQuery] string? buscar, CancellationToken cancelacion) =>
        Ok(await _registroServicio.BuscarInsumosAsync(buscar, cancelacion));

    [HttpPost("pedidos/{id:int}/recibir")]
    public async Task<ActionResult<PedidoDto>> RecibirPedido(int id, RecibirPedidoDto datos) =>
        Ok(await _pedidoServicio.ConfirmarLlegadaAsync(id, datos.FechaVencimiento, datos.ValorTotal));

    [HttpPost("salidas")]
    public async Task<ActionResult<MovimientoRegistradoDto>> RegistrarSalida(RegistrarSalidaDto datos) =>
        Ok(await _registroServicio.RegistrarSalidaAsync(datos));
}
