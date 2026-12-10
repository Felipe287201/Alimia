using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/puntoventa")]
// Lo que el Punto de venta cambia sin recargar: cobrar una venta, registrar una devolución, la base y el cierre de la
// caja, crear y editar prendas (o sumarles lo que vuelve a llegar), colores y categorías. Editar y eliminar prendas y
// categorías se hace desde el Inventario: pide además el permiso de la persona.
[Authorize(Policy = Politicas.PuntoVenta)]
public class PuntoVentaApiController : ControllerBase
{
    private readonly IPuntoVentaServicio _puntoVentaServicio;
    private readonly IInventarioPrendasServicio _inventarioServicio;
    private readonly IProductoServicio _productoServicio;
    private readonly ICierreCajaServicio _cierreCajaServicio;

    public PuntoVentaApiController(IPuntoVentaServicio puntoVentaServicio, IInventarioPrendasServicio inventarioServicio,
        IProductoServicio productoServicio, ICierreCajaServicio cierreCajaServicio)
    {
        _cierreCajaServicio = cierreCajaServicio;
        _puntoVentaServicio = puntoVentaServicio;
        _inventarioServicio = inventarioServicio;
        _productoServicio = productoServicio;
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

    /// <summary>Caja: registra o corrige la base (el efectivo con que se abre la caja).</summary>
    [HttpPut("caja/base")]
    public async Task<IActionResult> RegistrarBase(BaseCajaDto datos)
    {
        await _cierreCajaServicio.RegistrarBaseAsync(datos.Valor);
        return NoContent();
    }

    /// <summary>Caja: guarda la base y lo vendido hasta ahora (nadie escribe valores) y devuelve el cierre para imprimirlo.</summary>
    [HttpPost("caja/cierres")]
    public async Task<ActionResult<CierreRegistradoDto>> CerrarCaja() => Ok(new CierreRegistradoDto(await _cierreCajaServicio.CerrarAsync()));

    [HttpPost("prendas")]
    public async Task<ActionResult<PrendaCreadaDto>> CrearPrenda(PrendaNuevaDto datos) => Ok(await _puntoVentaServicio.CrearPrendaAsync(datos));

    /// <summary>La prenda con ese nombre, talla y color, si ya existe (para sumarle lo que llegó en vez de crearla otra vez); si no, 204.</summary>
    [HttpGet("prendas/existente")]
    public async Task<ActionResult<PrendaExistenteDto>> BuscarExistente([FromQuery] string nombre, [FromQuery] string? talla,
        [FromQuery] string? color, CancellationToken cancelacion) =>
        await _puntoVentaServicio.BuscarExistenteAsync(nombre, talla, color, cancelacion) is { } prenda ? Ok(prenda) : NoContent();

    [HttpPost("prendas/{id:int}/unidades")]
    public async Task<ActionResult<ExistenciasPrendaDto>> SumarUnidades(int id, SumarUnidadesDto datos) =>
        Ok(await _puntoVentaServicio.SumarUnidadesAsync(id, datos));

    /// <summary>Resta las que sobran (se escribió de más al registrar). Se hace desde el Inventario.</summary>
    [HttpPost("prendas/{id:int}/unidades/quitar")]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<ActionResult<ExistenciasPrendaDto>> QuitarUnidades(int id, QuitarUnidadesDto datos) =>
        Ok(await _puntoVentaServicio.QuitarUnidadesAsync(id, datos));

    /// <summary>Deja «Hay» en lo que de verdad hay; la diferencia queda como ajuste. Solo el administrador, en la tabla del Inventario.</summary>
    [HttpPut("prendas/{id:int}/existencias")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<ActionResult<ExistenciasPrendaDto>> CorregirExistencias(int id, CorregirExistenciasDto datos) =>
        Ok(await _puntoVentaServicio.CorregirExistenciasAsync(id, datos));

    [HttpPut("prendas/{id:int}")]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> EditarPrenda(int id, EditarPrendaDto datos)
    {
        await _inventarioServicio.EditarAsync(id, datos);
        return NoContent();
    }

    /// <summary>Sale del inventario y no se puede vender; sus ventas y movimientos pasados se conservan.</summary>
    [HttpDelete("prendas/{id:int}")]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> EliminarPrenda(int id)
    {
        await _productoServicio.DesactivarAsync(id);
        return NoContent();
    }

    /// <summary>Meta de vendedores: la meta de cada sección (prendas y cuánto se gana). Solo el administrador.</summary>
    [HttpPut("metas")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> GuardarMetas(List<MetaVentaDto> metas)
    {
        await _puntoVentaServicio.GuardarMetasAsync(metas);
        return NoContent();
    }

    /// <summary>Entrada › Colores: quien da entrada a las prendas crea y ajusta los colores que escoge.</summary>
    [HttpPost("colores")]
    public async Task<IActionResult> CrearColor(ColorGuardarDto datos)
    {
        await _inventarioServicio.CrearColorAsync(datos);
        return NoContent();
    }

    [HttpPut("colores/{id:int}")]
    public async Task<IActionResult> EditarColor(int id, ColorGuardarDto datos)
    {
        await _inventarioServicio.EditarColorAsync(id, datos);
        return NoContent();
    }

    [HttpDelete("colores/{id:int}")]
    public async Task<IActionResult> EliminarColor(int id)
    {
        await _inventarioServicio.EliminarColorAsync(id);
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
