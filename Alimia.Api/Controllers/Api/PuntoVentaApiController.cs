using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/puntoventa")]
// Lo que el Punto de venta cambia sin recargar: cobrar una venta, registrar una devolución, crear y editar prendas y
// categorías, y darles entrada.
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
    public async Task<IActionResult> EditarPrenda(int id, EditarPrendaDto datos)
    {
        await _inventarioServicio.EditarAsync(id, datos);
        return NoContent();
    }

    [HttpPost("categorias")]
    public async Task<IActionResult> CrearCategoria(NombreCategoriaDto datos)
    {
        await _inventarioServicio.CrearCategoriaAsync(datos);
        return NoContent();
    }

    [HttpPut("categorias/{id:int}")]
    public async Task<IActionResult> RenombrarCategoria(int id, NombreCategoriaDto datos)
    {
        await _inventarioServicio.RenombrarCategoriaAsync(id, datos);
        return NoContent();
    }

    [HttpDelete("categorias/{id:int}")]
    public async Task<IActionResult> DesactivarCategoria(int id)
    {
        await _inventarioServicio.DesactivarCategoriaAsync(id);
        return NoContent();
    }

    [HttpPost("entradas")]
    public async Task<ActionResult<AvisoDto>> DarEntrada(EntradaPrendaDto datos)
    {
        var entrada = await _puntoVentaServicio.DarEntradaAsync(datos);
        return Ok(new AvisoDto($"{entrada.Producto}: +{Formatos.Numero(entrada.Cantidad)} {entrada.UnidadMedida}."));
    }
}
