using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/puntoventa")]
// Lo que el Punto de venta cambia sin recargar: cobrar una venta, registrar una devolución, la base y el cierre de la
// caja, crear y editar prendas (o sumarles lo que vuelve a llegar), colores y categorías. Editar y eliminar prendas y
// categorías se hace desde el Inventario: pide además el permiso de la persona. Cada acción exige que la empresa
// tenga la vista desde la que se hace ([VistaPuntoVenta]).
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

    /// <summary>Ventas del día: quita una venta registrada por error. El administrador, si su empresa lo tiene activado.</summary>
    [HttpPost("ventas/{id:int}/eliminar")]
    [VistaPuntoVenta(VistasPuntoVenta.VentasDia)]
    [Authorize(Policy = Politicas.EliminarVentas)]
    public async Task<IActionResult> EliminarVenta(int id, AnularVentaDto datos)
    {
        await _puntoVentaServicio.EliminarVentaAsync(id, datos.Motivo);
        return NoContent();
    }

    /// <summary>El cliente devuelve prendas y se le devuelve su plata (el cambio va con la venta nueva, en «ventas»).</summary>
    [HttpPost("devoluciones")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada)]
    public async Task<ActionResult<AvisoDto>> Devolver(DevolverVentaDto datos)
    {
        var devolucion = await _puntoVentaServicio.DevolverAsync(datos);
        return Ok(new AvisoDto($"Devuélvele {Formatos.Pesos(devolucion.Valor)} ({ReglasVentas.Detalle(devolucion.Pagos)})."));
    }

    /// <summary>Caja: registra o corrige la base (el efectivo con que se abre la caja) y quién la tiene.</summary>
    [HttpPut("caja/base")]
    [VistaPuntoVenta(VistasPuntoVenta.Caja)]
    public async Task<IActionResult> RegistrarBase(BaseCajaDto datos)
    {
        await _cierreCajaServicio.RegistrarBaseAsync(datos);
        return NoContent();
    }

    /// <summary>Caja: alguien saca efectivo de lo del día; queda quién y para qué.</summary>
    [HttpPost("caja/retiros")]
    [VistaPuntoVenta(VistasPuntoVenta.Caja)]
    public async Task<IActionResult> Retirar(RetirarCajaDto datos)
    {
        await _cierreCajaServicio.RetirarAsync(datos);
        return NoContent();
    }

    /// <summary>Caja: anula un retiro mal escrito (solo el administrador), con el motivo.</summary>
    [HttpPost("caja/retiros/{id:int}/anular")]
    [VistaPuntoVenta(VistasPuntoVenta.Caja)]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> AnularRetiro(int id, AnularVentaDto datos)
    {
        await _cierreCajaServicio.AnularRetiroAsync(id, datos.Motivo);
        return NoContent();
    }

    /// <summary>Caja: guarda la base y lo vendido hasta ahora (nadie escribe valores) y devuelve el cierre para imprimirlo.</summary>
    [HttpPost("caja/cierres")]
    [VistaPuntoVenta(VistasPuntoVenta.Caja)]
    public async Task<ActionResult<CierreRegistradoDto>> CerrarCaja() => Ok(new CierreRegistradoDto(await _cierreCajaServicio.CerrarAsync()));

    /// <summary>Caja: cierra el turno de un día anterior que quedó sin cerrar y lo devuelve para imprimirlo.</summary>
    [HttpPost("caja/cierres/pendiente")]
    [VistaPuntoVenta(VistasPuntoVenta.Caja)]
    public async Task<ActionResult<CierreRegistradoDto>> CerrarPendiente(CerrarPendienteDto datos) =>
        Ok(new CierreRegistradoDto(await _cierreCajaServicio.CerrarPendienteAsync(datos)));

    [HttpPost("prendas")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada)]
    public async Task<ActionResult<PrendaCreadaDto>> CrearPrenda(PrendaNuevaDto datos) => Ok(await _puntoVentaServicio.CrearPrendaAsync(datos));

    /// <summary>Entrada › Ingresar prenda existente: las que coinciden con lo escrito, para sumarles lo que llegó.</summary>
    [HttpGet("prendas")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada)]
    public async Task<ActionResult<PrendasExistentesDto>> BuscarExistentes([FromQuery] string? buscar, CancellationToken cancelacion) =>
        Ok(await _puntoVentaServicio.BuscarExistentesAsync(buscar, cancelacion));

    /// <summary>La prenda con ese nombre, talla y color, si ya existe (para sumarle lo que llegó en vez de crearla otra vez); si no, 204.</summary>
    [HttpGet("prendas/existente")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada)]
    public async Task<ActionResult<PrendaExistenteDto>> BuscarExistente([FromQuery] string nombre, [FromQuery] string? talla,
        [FromQuery] string? color, CancellationToken cancelacion) =>
        await _puntoVentaServicio.BuscarExistenteAsync(nombre, talla, color, cancelacion) is { } prenda ? Ok(prenda) : NoContent();

    [HttpPost("prendas/{id:int}/unidades")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada, VistasPuntoVenta.Inventario)]
    public async Task<ActionResult<ExistenciasPrendaDto>> SumarUnidades(int id, SumarUnidadesDto datos) =>
        Ok(await _puntoVentaServicio.SumarUnidadesAsync(id, datos));

    /// <summary>Resta las que sobran (se escribió de más al registrar). Se hace desde el Inventario o Prendas ingresadas.</summary>
    [HttpPost("prendas/{id:int}/unidades/quitar")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario, VistasPuntoVenta.Ingresadas)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<ActionResult<ExistenciasPrendaDto>> QuitarUnidades(int id, QuitarUnidadesDto datos) =>
        Ok(await _puntoVentaServicio.QuitarUnidadesAsync(id, datos));

    /// <summary>Deja «Hay» en lo que de verdad hay; la diferencia queda como ajuste. Solo el administrador, en la tabla del Inventario.</summary>
    [HttpPut("prendas/{id:int}/existencias")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario)]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<ActionResult<ExistenciasPrendaDto>> CorregirExistencias(int id, CorregirExistenciasDto datos) =>
        Ok(await _puntoVentaServicio.CorregirExistenciasAsync(id, datos));

    [HttpPut("prendas/{id:int}")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> EditarPrenda(int id, EditarPrendaDto datos)
    {
        await _inventarioServicio.EditarAsync(id, datos);
        return NoContent();
    }

    /// <summary>Sale del inventario y no se puede vender; sus ventas y movimientos pasados se conservan.</summary>
    [HttpDelete("prendas/{id:int}")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario, VistasPuntoVenta.Ingresadas)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> EliminarPrenda(int id)
    {
        await _productoServicio.DesactivarAsync(id);
        return NoContent();
    }

    /// <summary>Elimina de una vez las prendas marcadas en la tabla del Inventario.</summary>
    [HttpPost("prendas/eliminar")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> EliminarPrendas(EliminarPrendasDto datos)
    {
        await _inventarioServicio.EliminarAsync(datos.Ids);
        return NoContent();
    }

    /// <summary>Meta de vendedores: la meta de cada sección (prendas y cuánto se gana). Solo el administrador.</summary>
    [HttpPut("metas")]
    [VistaPuntoVenta(VistasPuntoVenta.Metas)]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> GuardarMetas(List<MetaVentaDto> metas)
    {
        await _puntoVentaServicio.GuardarMetasAsync(metas);
        return NoContent();
    }

    /// <summary>Entrada › Colores: quien da entrada a las prendas crea y ajusta los colores que escoge.</summary>
    [HttpPost("colores")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada)]
    public async Task<IActionResult> CrearColor(ColorGuardarDto datos)
    {
        await _inventarioServicio.CrearColorAsync(datos);
        return NoContent();
    }

    [HttpPut("colores/{id:int}")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada)]
    public async Task<IActionResult> EditarColor(int id, ColorGuardarDto datos)
    {
        await _inventarioServicio.EditarColorAsync(id, datos);
        return NoContent();
    }

    [HttpDelete("colores/{id:int}")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada)]
    public async Task<IActionResult> EliminarColor(int id)
    {
        await _inventarioServicio.EliminarColorAsync(id);
        return NoContent();
    }

    [HttpPost("categorias")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> CrearCategoria(NombreCategoriaDto datos)
    {
        await _inventarioServicio.CrearCategoriaAsync(datos);
        return NoContent();
    }

    [HttpPut("categorias/{id:int}")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> RenombrarCategoria(int id, NombreCategoriaDto datos)
    {
        await _inventarioServicio.RenombrarCategoriaAsync(id, datos);
        return NoContent();
    }

    [HttpDelete("categorias/{id:int}")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> DesactivarCategoria(int id)
    {
        await _inventarioServicio.DesactivarCategoriaAsync(id);
        return NoContent();
    }
}
