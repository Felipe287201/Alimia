using Alimia.Api.Views.Ayudantes;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Inventario: la página con sus pestañas (insumos, referencias y proveedores) y los formularios de insumo y de
/// referencia. Las partes que cambian sin recargar (tabla, alertas, consumo, pedidos, listas) son vistas parciales que
/// pide inventario.js; registrar salidas, pedir, confirmar llegadas y desactivar van por la API.
/// </summary>
[Route("productos")]
[AutoValidateAntiforgeryToken]
public class ProductosController : PaginaInternaController
{
    private const int PedidosPorPagina = 2;
    private const long LimitePeticionImagenBytes = ProductoServicio.TamanoMaximoImagenBytes + ImagenesSubidas.MargenFormularioBytes;

    private readonly IProductoServicio _productoServicio;
    private readonly IPedidoServicio _pedidoServicio;
    private readonly IConsumoServicio _consumoServicio;
    private readonly IProveedorServicio _proveedorServicio;
    private readonly IReferenciaServicio _referenciaServicio;

    public ProductosController(IProductoServicio productoServicio, IPedidoServicio pedidoServicio, IConsumoServicio consumoServicio,
        IProveedorServicio proveedorServicio, IReferenciaServicio referenciaServicio)
    {
        _productoServicio = productoServicio;
        _pedidoServicio = pedidoServicio;
        _consumoServicio = consumoServicio;
        _proveedorServicio = proveedorServicio;
        _referenciaServicio = referenciaServicio;
    }

    [HttpGet("")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> Index(CancellationToken cancelacion) =>
        View(new InventarioVista(
            await _productoServicio.ObtenerAlertasAsync(cancelacion),
            (await _productoServicio.ObtenerCatalogosAsync(cancelacion)).Categorias,
            await TablaAsync(new ProductoFiltro(), cancelacion),
            await _consumoServicio.ObtenerAsync(null, PeriodosConsumo.Semana, cancelacion),
            await PedidosPendientesAsync(1, cancelacion),
            await _referenciaServicio.ListarAsync(cancelacion),
            await _proveedorServicio.ListarAsync(cancelacion)));

    [HttpGet("tabla")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> Tabla([FromQuery] ProductoFiltro filtro, CancellationToken cancelacion) =>
        PartialView("_Tabla", await TablaAsync(filtro, cancelacion));

    [HttpGet("alertas")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> Alertas(CancellationToken cancelacion) =>
        PartialView("_Alertas", await _productoServicio.ObtenerAlertasAsync(cancelacion));

    [HttpGet("consumo")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> Consumo(int? productoId, CancellationToken cancelacion, string periodo = PeriodosConsumo.Semana) =>
        PartialView("_Consumo", await _consumoServicio.ObtenerAsync(productoId, periodo, cancelacion));

    [HttpGet("pedidos")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> Pedidos(CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_Pedidos", await PedidosPendientesAsync(pagina, cancelacion));

    /// <summary>Proveedores para elegir en la ventana «Pedir».</summary>
    [HttpGet("proveedores")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> Proveedores(int productoId, CancellationToken cancelacion) =>
        PartialView("_Proveedores", await _pedidoServicio.ListarProveedoresAsync(productoId, cancelacion));

    /// <summary>Filas de la pestaña Proveedores (se vuelven a pedir al crear, editar o desactivar uno).</summary>
    [HttpGet("lista-proveedores")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> ListaProveedores(CancellationToken cancelacion) =>
        PartialView("_ListaProveedores", await _proveedorServicio.ListarAsync(cancelacion));

    /// <summary>Campos del formulario de proveedor: vacíos para crear o con sus datos para editar.</summary>
    [HttpGet("proveedor")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> FormularioProveedor(int? id, CancellationToken cancelacion) =>
        PartialView("_FormularioProveedor", id is { } proveedorId ? await _proveedorServicio.ObtenerAsync(proveedorId, cancelacion) : null);

    [HttpGet("nuevo")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> Nuevo(CancellationToken cancelacion) =>
        View("Editar", new InsumoFormularioVista { Catalogos = await _productoServicio.ObtenerCatalogosAsync(cancelacion) });

    [HttpPost("nuevo")]
    [Authorize(Policy = Politicas.Inventario)]
    [RequestSizeLimit(LimitePeticionImagenBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimitePeticionImagenBytes)]
    public async Task<IActionResult> Nuevo([Bind(Prefix = nameof(InsumoFormularioVista.Datos))] ProductoCrearDto datos,
        IFormFile? imagen, CancellationToken cancelacion)
    {
        var formulario = new InsumoFormularioVista
        {
            Datos = datos,
            Catalogos = await _productoServicio.ObtenerCatalogosAsync(cancelacion)
        };
        return await GuardarAsync(formulario, () => _productoServicio.CrearAsync(datos), imagen, quitarImagen: false, "Insumo creado");
    }

    [HttpGet("editar/{id:int}")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> Editar(int id, CancellationToken cancelacion)
    {
        var producto = await _productoServicio.ObtenerAsync(id, cancelacion);
        return View(await FormularioEdicionAsync(producto, new ProductoCrearDto
        {
            Codigo = producto.Codigo,
            Nombre = producto.Nombre,
            Descripcion = producto.Descripcion,
            CategoriaId = producto.CategoriaId,
            UnidadMedidaId = producto.UnidadMedidaId,
            PrecioCompra = producto.PrecioCompra,
            StockMinimo = producto.StockMinimo,
            PrecioVenta = producto.PrecioVenta,
            Ubicacion = producto.Ubicacion,
            FechaVencimiento = producto.FechaVencimiento,
            Proveedores = [.. await _productoServicio.ListarPresentacionesAsync(id, cancelacion)]
        }, cancelacion));
    }

    [HttpPost("editar/{id:int}")]
    [Authorize(Policy = Politicas.Inventario)]
    [RequestSizeLimit(LimitePeticionImagenBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimitePeticionImagenBytes)]
    public async Task<IActionResult> Editar(int id, [Bind(Prefix = nameof(InsumoFormularioVista.Datos))] ProductoCrearDto datos,
        IFormFile? imagen, bool quitarImagen, CancellationToken cancelacion)
    {
        var formulario = await FormularioEdicionAsync(await _productoServicio.ObtenerAsync(id, cancelacion), datos, cancelacion);
        return await GuardarAsync(formulario, () => _productoServicio.ActualizarAsync(id, datos), imagen, quitarImagen, "Cambios guardados");
    }

    private async Task<InsumoFormularioVista> FormularioEdicionAsync(ProductoDto producto, ProductoCrearDto datos, CancellationToken cancelacion) =>
        new()
        {
            Id = producto.Id,
            Datos = datos,
            UrlImagen = producto.UrlImagen,
            Existencias = $"{Formatos.Numero(producto.StockActual)} {producto.UnidadMedida}",
            Catalogos = await _productoServicio.ObtenerCatalogosAsync(cancelacion)
        };

    /// <summary>
    /// Guarda el insumo y luego su imagen. Si la imagen falla, el insumo ya quedó guardado y se avisa aparte.
    /// Al terminar vuelve al listado: el formulario no queda con los datos, así no se registra dos veces.
    /// </summary>
    private async Task<IActionResult> GuardarAsync(InsumoFormularioVista formulario, Func<Task<ProductoDto>> guardar,
        IFormFile? imagen, bool quitarImagen, string titulo)
    {
        if (!ModelState.IsValid) return View("Editar", formulario);
        ProductoDto guardado;
        try
        {
            guardado = await guardar();
        }
        catch (ExcepcionNegocio error)
        {
            ModelState.AddModelError(string.Empty, error.Message);
            return View("Editar", formulario);
        }

        try
        {
            if (imagen is not null) await _productoServicio.GuardarImagenAsync(guardado.Id, imagen);
            else if (quitarImagen) await _productoServicio.QuitarImagenAsync(guardado.Id);
            TempData[AvisosPagina.Clave] = $"{titulo}: {guardado.Nombre}.";
        }
        catch (ExcepcionNegocio error)
        {
            TempData[AvisosPagina.Clave] = $"{guardado.Nombre} se guardó, pero la imagen no: {error.Message}";
        }
        return Redirect(InsumoFormularioVista.Volver);
    }

    // ---------------------------------------------------------------- Referencias (pestaña y formulario)
    private const string VolverReferencias = "/productos#referencias";

    [HttpGet("referencias/lista")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> ListaReferencias(CancellationToken cancelacion) =>
        PartialView("_ListaReferencias", await _referenciaServicio.ListarAsync(cancelacion));

    [HttpGet("referencias/nueva")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> NuevaReferencia(CancellationToken cancelacion) =>
        View("EditarReferencia", await FormularioReferenciaAsync(null, new ReferenciaGuardarDto(), cancelacion));

    [HttpPost("referencias/nueva")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> NuevaReferencia([Bind(Prefix = nameof(ReferenciaFormularioVista.Datos))] ReferenciaGuardarDto datos,
        CancellationToken cancelacion) =>
        await GuardarReferenciaAsync(null, datos, () => _referenciaServicio.CrearAsync(datos), "Referencia creada", cancelacion);

    [HttpGet("referencias/editar/{id:int}")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> EditarReferencia(int id, CancellationToken cancelacion) =>
        View(await FormularioReferenciaAsync(id, await _referenciaServicio.ObtenerParaEditarAsync(id, cancelacion), cancelacion));

    [HttpPost("referencias/editar/{id:int}")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> EditarReferencia(int id, [Bind(Prefix = nameof(ReferenciaFormularioVista.Datos))] ReferenciaGuardarDto datos,
        CancellationToken cancelacion) =>
        await GuardarReferenciaAsync(id, datos, () => _referenciaServicio.ActualizarAsync(id, datos), "Cambios guardados", cancelacion);

    private async Task<ReferenciaFormularioVista> FormularioReferenciaAsync(int? id, ReferenciaGuardarDto datos, CancellationToken cancelacion) =>
        new() { Id = id, Datos = datos, Insumos = await _referenciaServicio.ListarInsumosAsync(cancelacion) };

    /// <summary>Al guardar vuelve a la pestaña Referencias; si algo falla, el formulario se queda con lo escrito.</summary>
    private async Task<IActionResult> GuardarReferenciaAsync(int? id, ReferenciaGuardarDto datos, Func<Task<ReferenciaDto>> guardar,
        string titulo, CancellationToken cancelacion)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var guardada = await guardar();
                TempData[AvisosPagina.Clave] = $"{titulo}: {guardada.Nombre}.";
                return Redirect(VolverReferencias);
            }
            catch (ExcepcionNegocio error)
            {
                ModelState.AddModelError(string.Empty, error.Message);
            }
        }
        return View("EditarReferencia", await FormularioReferenciaAsync(id, datos, cancelacion));
    }

    private async Task<TablaInsumosVista> TablaAsync(ProductoFiltro filtro, CancellationToken cancelacion) =>
        new(await _productoServicio.ListarAsync(filtro, cancelacion), await _productoServicio.ValorAsync(filtro, cancelacion));

    private async Task<PaginaResultado<PedidoDto>> PedidosPendientesAsync(int pagina, CancellationToken cancelacion) =>
        PaginaResultado<PedidoDto>.DeLista(await _pedidoServicio.ListarAsync(nameof(EstadoPedido.Pendiente), cancelacion), pagina, PedidosPorPagina);
}
