using Alimia.Api.Controllers.Ayudantes;
using Alimia.Api.Views.Ayudantes;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Registro: cualquier empleado con la opción registra lo que entra y sale de la bodega y el conteo físico
/// (formularios que procesa este controlador) y recibe los pedidos que hizo el Administrador. Analizarlo es del Inventario.
/// </summary>
[Route("registro")]
[Authorize(Policy = Politicas.Registro)]
[AutoValidateAntiforgeryToken]
public class RegistroController : PaginaInternaController
{
    private const int PedidosPorPagina = 5;

    private readonly IRegistroServicio _registroServicio;
    private readonly IPedidoServicio _pedidoServicio;

    public RegistroController(IRegistroServicio registroServicio, IPedidoServicio pedidoServicio)
    {
        _registroServicio = registroServicio;
        _pedidoServicio = pedidoServicio;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? tipo, CancellationToken cancelacion) =>
        View(new RegistroVista
        {
            Tipo = RegistroVista.Normalizar(tipo),
            Pedidos = await PedidosPorRecibirAsync(1, cancelacion),
            PuedeComprar = await _registroServicio.PuedeComprarAsync(cancelacion)
        });

    /// <summary>Al terminar vuelve a la página vacía (con el mismo tipo), así no se registra dos veces.</summary>
    [HttpPost("")]
    public async Task<IActionResult> Registrar(string? tipo, [Bind(Prefix = nameof(RegistroVista.Datos))] RegistrarEntradaDto datos,
        [Bind(Prefix = nameof(RegistroVista.Insumo))] InsumoElegidoVista insumo, CancellationToken cancelacion)
    {
        tipo = RegistroVista.Normalizar(tipo);
        if (ModelState.IsValid)
        {
            try
            {
                var registrado = tipo == RegistroVista.Entrada
                    ? await _registroServicio.RegistrarEntradaAsync(datos)
                    : await _registroServicio.RegistrarSalidaAsync(datos);
                TempData[AvisosPagina.Clave] =
                    $"{(tipo == RegistroVista.Entrada ? "Entrada" : "Salida")} registrada: {Formatos.Numero(registrado.Cantidad)} {registrado.UnidadMedida} de {registrado.Producto}.";
                return Redirect($"/registro?tipo={tipo}");
            }
            catch (ExcepcionNegocio error)
            {
                ModelState.AddModelError(string.Empty, error.Message);
            }
        }
        return View(nameof(Index), new RegistroVista
        {
            Tipo = tipo,
            Datos = datos,
            Insumo = insumo,
            Pedidos = await PedidosPorRecibirAsync(1, cancelacion),
            PuedeComprar = await _registroServicio.PuedeComprarAsync(cancelacion)
        });
    }

    /// <summary>
    /// Conteo físico: usa el mismo insumo elegido (Datos.ProductoId). El aviso dice lo que decía el sistema y el ajuste;
    /// antes de contar no se muestra, para que se cuente lo que hay y no lo que se espera.
    /// </summary>
    [HttpPost(RegistroVista.Conteo)]
    public async Task<IActionResult> Contar([Bind(Prefix = nameof(RegistroVista.Datos))] RegistrarConteoDto datos,
        [Bind(Prefix = nameof(RegistroVista.Insumo))] InsumoElegidoVista insumo, CancellationToken cancelacion)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var conteo = await _registroServicio.RegistrarConteoAsync(datos);
                TempData[AvisosPagina.Clave] = AvisosConteo.Texto(conteo);
                return Redirect($"/registro?tipo={RegistroVista.Conteo}");
            }
            catch (ExcepcionNegocio error)
            {
                ModelState.AddModelError(string.Empty, error.Message);
            }
        }
        return View(nameof(Index), new RegistroVista
        {
            Tipo = RegistroVista.Conteo,
            Datos = new RegistrarEntradaDto { ProductoId = datos.ProductoId },
            CantidadContada = datos.CantidadContada,
            Insumo = insumo,
            Pedidos = await PedidosPorRecibirAsync(1, cancelacion),
            PuedeComprar = await _registroServicio.PuedeComprarAsync(cancelacion)
        });
    }

    /// <summary>Proveedores del insumo para una compra (opciones de la lista «Proveedor»), con su presentación y precio.</summary>
    [HttpGet("proveedores")]
    public async Task<IActionResult> Proveedores(int productoId, int? elegido, CancellationToken cancelacion) =>
        PartialView("_ProveedoresCompra", new ProveedoresCompraVista(await _pedidoServicio.ListarProveedoresAsync(productoId, cancelacion), elegido));

    [HttpGet("pedidos")]
    public async Task<IActionResult> Pedidos(CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_Pedidos", await PedidosPorRecibirAsync(pagina, cancelacion));

    private async Task<PaginaResultado<PedidoDto>> PedidosPorRecibirAsync(int pagina, CancellationToken cancelacion)
    {
        var pendientes = await _pedidoServicio.ListarAsync(nameof(EstadoPedido.Pendiente), cancelacion);
        return PaginaResultado<PedidoDto>.DeLista(pendientes, pagina, PedidosPorPagina);
    }
}
