using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/puntoventa")]
// Lo que el Punto de venta cambia sin recargar: cobrar una venta, registrar una devolución y crear y editar prendas y
// categorías. Editar prendas y categorías se hace desde el Inventario: pide además el permiso de la persona.
[Authorize(Policy = Politicas.PuntoVenta)]
public class PuntoVentaApiController : ControllerBase
{
    private readonly IPuntoVentaServicio _puntoVentaServicio;
    private readonly IInventarioPrendasServicio _inventarioServicio;

    public PuntoVentaApiController(IPuntoVentaServicio puntoVentaServicio, IInventarioPrendasServicio inventarioServicio)
    {
        _puntoVentaServicio = puntoVentaServicio;
        _inventarioServicio = inventarioServicio;
    }

    [HttpPost("ventas")]
    public async Task<ActionResult<VentaPuntoDto>> Vender(VenderDto datos) => Ok(await _puntoVentaServicio.VenderAsync(datos));

    /// <summary>El cliente devuelve prendas y se le devuelve su plata (el cambio va con la venta nueva, en «ventas»).</summary>
    [HttpPost("devoluciones")]
    public async Task<ActionResult<AvisoDto>> Devolver(DevolverVentaDto datos)
    {
        var devolucion = await _puntoVentaServicio.DevolverAsync(datos);
        return Ok(new AvisoDto($"Devuélvele {Formatos.Pesos(devolucion.Valor)} ({ReglasVentas.Nombre(devolucion.FormaPago)})."));
    }

    [HttpPost("prendas")]
    public async Task<ActionResult<PrendaCreadaDto>> CrearPrenda(PrendaNuevaDto datos) => Ok(await _puntoVentaServicio.CrearPrendaAsync(datos));

    [HttpPut("prendas/{id:int}")]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> EditarPrenda(int id, EditarPrendaDto datos)
    {
        await _inventarioServicio.EditarAsync(id, datos);
        return NoContent();
    }

    [HttpPost("categorias")]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> CrearCategoria(NombreCategoriaDto datos)
    {
        await _inventarioServicio.CrearCategoriaAsync(datos);
        return NoContent();
    }

    [HttpPut("categorias/{id:int}")]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> RenombrarCategoria(int id, NombreCategoriaDto datos)
    {
        await _inventarioServicio.RenombrarCategoriaAsync(id, datos);
        return NoContent();
    }

    [HttpDelete("categorias/{id:int}")]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> DesactivarCategoria(int id)
    {
        await _inventarioServicio.DesactivarCategoriaAsync(id);
        return NoContent();
    }
}
