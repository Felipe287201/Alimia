using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Punto de venta: Vender, Entrada, Consultar, Caja, Inventario, Resumen y Meta de vendedores (estas dos: solo el
/// administrador) y Ventas por vendedor. Lo que lee la pistola se pinta aquí (vistas parciales que pide
/// punto-venta.js); las etiquetas, el tiquete y el cierre de caja son páginas para la impresora POS, que se imprimen solas al abrir.
/// El Inventario (tabla, descarga, categorías y etiquetas en lote) pide además el permiso de la persona. Cada
/// acción exige que la empresa tenga su vista ([VistaPuntoVenta]): el Desarrollador decide cuáles.
/// </summary>
[Route("puntoventa")]
[Authorize(Policy = Politicas.PuntoVenta)]
public class PuntoVentaController : PaginaInternaController
{
    private const string TipoExcel = "text/csv";

    private readonly IPuntoVentaServicio _puntoVentaServicio;
    private readonly IInventarioPrendasServicio _inventarioServicio;
    private readonly IAuthorizationService _autorizacion;
    private readonly ICierreCajaServicio _cierreCajaServicio;
    private readonly AccesosModulos _accesos;

    public PuntoVentaController(IPuntoVentaServicio puntoVentaServicio, IInventarioPrendasServicio inventarioServicio,
        IAuthorizationService autorizacion, ICierreCajaServicio cierreCajaServicio, AccesosModulos accesos)
    {
        _puntoVentaServicio = puntoVentaServicio;
        _inventarioServicio = inventarioServicio;
        _autorizacion = autorizacion;
        _cierreCajaServicio = cierreCajaServicio;
        _accesos = accesos;
    }

    private bool EsAdministrador => User.NivelAcceso() >= NivelesAcceso.Total;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancelacion)
    {
        var vistas = await VistasAsync();
        bool Ve(string vista) => vistas.Contains(vista);
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        return View(new PuntoVentaVista(vistas,
            Ve(VistasPuntoVenta.Resumen) ? new ResumenVista(await _puntoVentaServicio.ResumenAsync(cancelacion), await PorComprarAsync(1, cancelacion)) : null,
            Ve(VistasPuntoVenta.Metas) ? new MetaVendedoresVista(await _puntoVentaServicio.ListarMetasAsync(cancelacion)) : null,
            Ve(VistasPuntoVenta.VentasVendedor) ? await _puntoVentaServicio.MetasVendedoresAsync(hoy, hoy, cancelacion) : null,
            Ve(VistasPuntoVenta.Caja) ? await _cierreCajaServicio.CajaAbiertaAsync(cancelacion) : null,
            Ve(VistasPuntoVenta.VentasDia) ? await VentasDelDiaAsync(hoy, 1, cancelacion) : null,
            await _puntoVentaServicio.ListarCuentasAsync(cancelacion),
            await _puntoVentaServicio.ListarVendedoresAsync(cancelacion),
            await _inventarioServicio.ListarCategoriasAsync(cancelacion), await _inventarioServicio.ListarTallasAsync(cancelacion),
            await _inventarioServicio.ListarColoresAsync(cancelacion),
            Ve(VistasPuntoVenta.Inventario) ? await InventarioAsync(new InventarioFiltro(), cancelacion) : null,
            Ve(VistasPuntoVenta.Ingresadas) ? await _puntoVentaServicio.IngresadasAsync(hoy, hoy, 1, cancelacion) : null));
    }

    /// <summary>
    /// Las vistas de la empresa que esta persona puede ver: Inventario y Prendas ingresadas piden su permiso; Resumen y Meta de vendedores son
    /// del administrador.
    /// </summary>
    private async Task<IReadOnlyList<string>> VistasAsync()
    {
        var deLaEmpresa = await _accesos.VistasPuntoVentaAsync(User);
        var veInventario = (await _autorizacion.AuthorizeAsync(User, Politicas.InventarioPuntoVenta)).Succeeded;
        return deLaEmpresa.Where(v => v switch
        {
            VistasPuntoVenta.Inventario or VistasPuntoVenta.Ingresadas => veInventario,
            VistasPuntoVenta.Resumen or VistasPuntoVenta.Metas => EsAdministrador,
            _ => true
        }).ToList();
    }

    private async Task<InventarioPrendasVista> InventarioAsync(InventarioFiltro filtro, CancellationToken cancelacion) =>
        new(await _inventarioServicio.ListarAsync(filtro, cancelacion), EsAdministrador);

    private async Task<PrendasPorComprarVista> PorComprarAsync(int pagina, CancellationToken cancelacion) =>
        new((await _inventarioServicio.ListarAsync(new InventarioFiltro { Pocas = true, Orden = OrdenInventario.Hay }, cancelacion)).Filas, pagina);

    /// <summary>La tabla de inventario con el filtro y el orden pedidos.</summary>
    [HttpGet("inventario")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> Inventario([FromQuery] InventarioFiltro filtro, CancellationToken cancelacion) =>
        PartialView("_Inventario", await InventarioAsync(filtro, cancelacion));

    /// <summary>Prendas ingresadas entre dos fechas, de a una página.</summary>
    [HttpGet("ingresadas")]
    [VistaPuntoVenta(VistasPuntoVenta.Ingresadas)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> Ingresadas(DateOnly desde, DateOnly hasta, CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_Ingresadas", await _puntoVentaServicio.IngresadasAsync(desde, hasta, pagina, cancelacion));

    /// <summary>Resumen (solo el administrador): cuánto se vendió, quién vende más y qué se vende más entre dos fechas.</summary>
    [HttpGet("resumen")]
    [VistaPuntoVenta(VistasPuntoVenta.Resumen)]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> Resumen(DateOnly desde, DateOnly hasta, CancellationToken cancelacion) =>
        PartialView("_ResumenPartes", await _puntoVentaServicio.VendidoEntreAsync(desde, hasta, cancelacion));

    /// <summary>Resumen (solo el administrador): las prendas agotadas y las que se están acabando, por páginas.</summary>
    [HttpGet("resumen/por-comprar")]
    [VistaPuntoVenta(VistasPuntoVenta.Resumen)]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> PorComprar(CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_PorComprar", await PorComprarAsync(pagina, cancelacion));

    /// <summary>Ventas por vendedor (lo ven todos los del Punto de venta): lo que vendió cada uno entre dos fechas del mismo año, por sección, frente a las metas.</summary>
    [HttpGet("metas")]
    [VistaPuntoVenta(VistasPuntoVenta.VentasVendedor)]
    public async Task<IActionResult> Metas(DateOnly desde, DateOnly hasta, CancellationToken cancelacion) =>
        PartialView("_MetasVendedores", await _puntoVentaServicio.MetasVendedoresAsync(desde, hasta, cancelacion));

    /// <summary>Las prendas vendidas ese día y los turnos (cierres de caja) en que se agrupan.</summary>
    private async Task<PrendasDiaVista> VentasDelDiaAsync(DateOnly dia, int pagina, CancellationToken cancelacion) =>
        new(await _puntoVentaServicio.PrendasDelDiaAsync(dia, cancelacion), await _cierreCajaServicio.TurnosDelDiaAsync(dia, cancelacion), pagina,
            (await _autorizacion.AuthorizeAsync(User, Politicas.EliminarVentas)).Succeeded);

    /// <summary>Ventas del día (lo ven todos): las prendas vendidas ese día por turno y quién las vendió, de a una página.</summary>
    [HttpGet("ventas-dia")]
    [VistaPuntoVenta(VistasPuntoVenta.VentasDia)]
    public async Task<IActionResult> VentasDia(DateOnly dia, CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_VentasDia", await VentasDelDiaAsync(dia, pagina, cancelacion));

    /// <summary>Ventas del día › Buscar por prenda: las fechas en que se vendió (todas, o solo entre «Desde» y «Hasta»), de a una página.</summary>
    [HttpGet("ventas-dia/prenda")]
    [VistaPuntoVenta(VistasPuntoVenta.VentasDia)]
    public async Task<IActionResult> SalidasDePrenda(string? texto, DateOnly? desde, DateOnly? hasta, CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_SalidasPrenda", await _puntoVentaServicio.SalidasDePrendaAsync(texto ?? "", desde, hasta, pagina, cancelacion));

    /// <summary>Las prendas vendidas de un solo día, en el rollo de la impresora POS.</summary>
    [HttpGet("ventas-dia/imprimir")]
    [VistaPuntoVenta(VistasPuntoVenta.VentasDia)]
    public async Task<IActionResult> ImprimirVentasDia(DateOnly dia, CancellationToken cancelacion) =>
        View("VentasDia", await VentasDelDiaAsync(dia, 1, cancelacion));

    [HttpGet("categorias")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> Categorias(CancellationToken cancelacion) =>
        PartialView("_Categorias", await _inventarioServicio.ListarCategoriasConPrendasAsync(cancelacion));

    /// <summary>Entrada › Colores: una página de la lista de la tienda (con sus prendas), o todas como opciones para escogerlas.</summary>
    [HttpGet("colores")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada)]
    public async Task<IActionResult> ListaColores(bool opciones, CancellationToken cancelacion, int pagina = 1)
    {
        var colores = await _inventarioServicio.ListarColoresAsync(cancelacion);
        return opciones
            ? PartialView("_OpcionesColor", colores)
            : PartialView("_Colores", PaginaResultado<ColorTiendaDto>.DeLista(colores, pagina, PuntoVentaVista.ColoresPorPagina));
    }

    [HttpGet("inventario/descargar")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> DescargarInventario([FromQuery] InventarioFiltro filtro, CancellationToken cancelacion) =>
        File(await _inventarioServicio.DescargarAsync(filtro, cancelacion), TipoExcel, $"Inventario {DateTime.Today:yyyy-MM-dd}.csv");

    /// <summary>
    /// La prenda leída, pintada para el modo (línea de la venta, o consulta con cuántas hay de cada color). Si el nombre coincide con varias,
    /// la lista para escoger.
    /// </summary>
    [HttpGet("prenda")]
    public async Task<IActionResult> Prenda(string texto, ModoPuntoVenta modo, CancellationToken cancelacion)
    {
        if (modo == ModoPuntoVenta.Consultar && !(await _accesos.VistasPuntoVentaAsync(User)).Contains(VistasPuntoVenta.Consultar))
            throw new AccesoDenegadoException("Tu empresa no tiene la vista Consultar.");
        var busqueda = await _puntoVentaServicio.BuscarAsync(texto ?? "", modo == ModoPuntoVenta.Vender, cancelacion);
        return busqueda.Prendas switch
        {
            [] => throw new ReglaNegocioException($"No encontramos «{busqueda.Texto}». Revisa la etiqueta o búscala por su nombre."),
            [var prenda] when modo == ModoPuntoVenta.Vender => PartialView("_LineaVenta", prenda),
            [var prenda] => PartialView("_PrendaConsulta",
                new PrendaConsultaVista(prenda, await _puntoVentaServicio.ColoresAsync(prenda.Id, cancelacion))),
            var varias => PartialView("_Coincidencias", varias)
        };
    }

    /// <summary>El tiquete a devolver: sus prendas con cuántas se pueden devolver todavía.</summary>
    [HttpGet("devolucion")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada)]
    public async Task<IActionResult> Devolucion(int ventaId, CancellationToken cancelacion) =>
        PartialView("_Devolucion", await _puntoVentaServicio.ParaDevolverAsync(ventaId, cancelacion));

    [HttpGet("etiquetas/{id:int}")]
    [VistaPuntoVenta(VistasPuntoVenta.Entrada, VistasPuntoVenta.Consultar, VistasPuntoVenta.Inventario)]
    public async Task<IActionResult> Etiquetas(int id, int cantidad = 1) =>
        View(await _inventarioServicio.EtiquetasAsync(id, cantidad));

    /// <summary>Una etiqueta por unidad, o una sola por prenda (un código para todas sus unidades).</summary>
    /// <param name="ids">Las prendas marcadas; vacío: todas las del inventario que tienen existencias.</param>
    [HttpGet("etiquetas")]
    [VistaPuntoVenta(VistasPuntoVenta.Inventario)]
    [Authorize(Policy = Politicas.InventarioPuntoVenta)]
    public async Task<IActionResult> EtiquetasDeExistencias([FromQuery] List<int> ids, bool unaPorPrenda = false) =>
        View("Etiquetas", ids.Count > 0
            ? await _inventarioServicio.EtiquetasDeMarcadasAsync(ids, unaPorPrenda)
            : await _inventarioServicio.EtiquetasDeExistenciasAsync(unaPorPrenda));

    /// <summary>Caja: lo de hoy otra vez (los cobros cambian sin recargar la página).</summary>
    [HttpGet("caja")]
    [VistaPuntoVenta(VistasPuntoVenta.Caja)]
    public async Task<IActionResult> Caja(CancellationToken cancelacion) =>
        PartialView("_Caja", await _cierreCajaServicio.CajaAbiertaAsync(cancelacion));

    /// <summary>Caja › Retirar plata: lo retirado de la caja abierta.</summary>
    [HttpGet("caja/retiros")]
    [VistaPuntoVenta(VistasPuntoVenta.Caja)]
    public async Task<IActionResult> Retiros(CancellationToken cancelacion) =>
        PartialView("_Retiros", new RetirosCajaVista(await _cierreCajaServicio.RetirosAsync(cancelacion),
            (await _autorizacion.AuthorizeAsync(User, Politicas.Administrador)).Succeeded));

    [HttpGet("cierre/{id:int}")]
    [VistaPuntoVenta(VistasPuntoVenta.Caja)]
    public async Task<IActionResult> Cierre(int id, CancellationToken cancelacion) =>
        View(await _cierreCajaServicio.TiqueteAsync(id, cancelacion));

    /// <param name="recibido">Lo que entregó el cliente en efectivo, para imprimir el cambio (no se guarda).</param>
    [HttpGet("tiquete/{id:int}")]
    public async Task<IActionResult> Tiquete(int id, decimal? recibido, CancellationToken cancelacion) =>
        View(await _puntoVentaServicio.TiqueteAsync(id, recibido, cancelacion));
}
