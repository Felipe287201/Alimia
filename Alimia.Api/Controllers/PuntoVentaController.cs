using Alimia.Api.Excepciones;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Punto de venta: Vender, Entrada, Consultar y Resumen. Lo que lee la pistola se pinta aquí (vistas parciales que pide
/// punto-venta.js); las etiquetas y el tiquete son páginas para la impresora POS, que se imprimen solas al abrir.
/// </summary>
[Route("puntoventa")]
[Authorize(Policy = Politicas.PuntoVenta)]
public class PuntoVentaController : PaginaInternaController
{
    private const string TipoExcel = "text/csv";

    private readonly IPuntoVentaServicio _puntoVentaServicio;
    private readonly IInventarioPrendasServicio _inventarioServicio;

    public PuntoVentaController(IPuntoVentaServicio puntoVentaServicio, IInventarioPrendasServicio inventarioServicio)
    {
        _puntoVentaServicio = puntoVentaServicio;
        _inventarioServicio = inventarioServicio;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancelacion) =>
        View(new PuntoVentaVista(await _puntoVentaServicio.ResumenAsync(cancelacion), await _puntoVentaServicio.ListarCuentasAsync(cancelacion),
            await _puntoVentaServicio.ListarVendedoresAsync(cancelacion),
            await _inventarioServicio.ListarCategoriasAsync(cancelacion), await _inventarioServicio.ListarTallasAsync(cancelacion),
            await _inventarioServicio.ListarAsync(new InventarioFiltro(), cancelacion)));

    /// <summary>La tabla de inventario con el filtro y el orden pedidos.</summary>
    [HttpGet("inventario")]
    public async Task<IActionResult> Inventario([FromQuery] InventarioFiltro filtro, CancellationToken cancelacion) =>
        PartialView("_Inventario", await _inventarioServicio.ListarAsync(filtro, cancelacion));

    /// <summary>Resumen: lo que vendió cada persona el día escogido.</summary>
    [HttpGet("vendedores")]
    public async Task<IActionResult> Vendedores(DateOnly dia, CancellationToken cancelacion) =>
        PartialView("_Vendedores", await _puntoVentaServicio.VentasVendedoresAsync(dia, cancelacion));

    [HttpGet("categorias")]
    public async Task<IActionResult> Categorias(CancellationToken cancelacion) =>
        PartialView("_Categorias", await _inventarioServicio.ListarCategoriasConPrendasAsync(cancelacion));

    [HttpGet("inventario/descargar")]
    public async Task<IActionResult> DescargarInventario([FromQuery] InventarioFiltro filtro, CancellationToken cancelacion) =>
        File(await _inventarioServicio.DescargarAsync(filtro, cancelacion), TipoExcel, $"Inventario {DateTime.Today:yyyy-MM-dd}.csv");

    /// <summary>
    /// La prenda leída, pintada para el modo (línea de la venta o consulta). Si el nombre coincide con varias,
    /// la lista para escoger.
    /// </summary>
    [HttpGet("prenda")]
    public async Task<IActionResult> Prenda(string texto, ModoPuntoVenta modo, CancellationToken cancelacion)
    {
        var busqueda = await _puntoVentaServicio.BuscarAsync(texto ?? "", modo == ModoPuntoVenta.Vender, cancelacion);
        return busqueda.Prendas switch
        {
            [] => throw new ReglaNegocioException($"No encontramos «{busqueda.Texto}». Revisa la etiqueta o búscala por su nombre."),
            [var prenda] => PartialView(PuntoVentaVista.Parcial(modo), prenda),
            var varias => PartialView("_Coincidencias", varias)
        };
    }

    /// <summary>El tiquete a devolver: sus prendas con cuántas se pueden devolver todavía.</summary>
    [HttpGet("devolucion")]
    public async Task<IActionResult> Devolucion(int ventaId, CancellationToken cancelacion) =>
        PartialView("_Devolucion", await _puntoVentaServicio.ParaDevolverAsync(ventaId, cancelacion));

    [HttpGet("etiquetas/{id:int}")]
    public async Task<IActionResult> Etiquetas(int id, int cantidad = 1) =>
        View(await _inventarioServicio.EtiquetasAsync(id, cantidad));

    /// <summary>Una etiqueta por unidad.</summary>
    /// <param name="ids">Las prendas marcadas; vacío: todas las del inventario que tienen existencias.</param>
    [HttpGet("etiquetas")]
    public async Task<IActionResult> EtiquetasDeExistencias([FromQuery] List<int> ids) =>
        View("Etiquetas", ids.Count > 0
            ? await _inventarioServicio.EtiquetasDeMarcadasAsync(ids)
            : await _inventarioServicio.EtiquetasDeExistenciasAsync());

    /// <param name="recibido">Lo que entregó el cliente en efectivo, para imprimir el cambio (no se guarda).</param>
    [HttpGet("tiquete/{id:int}")]
    public async Task<IActionResult> Tiquete(int id, decimal? recibido, CancellationToken cancelacion) =>
        View(await _puntoVentaServicio.TiqueteAsync(id, recibido, cancelacion));
}
