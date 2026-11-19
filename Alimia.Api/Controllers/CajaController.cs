using Alimia.Api.Models;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Caja: la página (cajas, movimientos y categorías) y las vistas parciales que pide caja.js al cambiar algo o al abrir
/// un formulario. Guardar va por la API.
/// </summary>
[Route("caja")]
[Authorize(Policy = Politicas.Caja)]
public class CajaController : PaginaInternaController
{
    private readonly ICajaServicio _cajaServicio;
    private readonly ICuentaServicio _cuentaServicio;
    private readonly IComisionServicio _comisionServicio;

    public CajaController(ICajaServicio cajaServicio, ICuentaServicio cuentaServicio, IComisionServicio comisionServicio)
    {
        _cajaServicio = cajaServicio;
        _cuentaServicio = cuentaServicio;
        _comisionServicio = comisionServicio;
    }

    private bool EsAdministrador => User.NivelAcceso() >= NivelesAcceso.Total;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancelacion) =>
        View(new CajaPaginaVista(
            await FilasCajasAsync(cancelacion),
            await _cajaServicio.ListarMovimientosAsync(DateOnly.FromDateTime(DateTime.Today), null, 1, cancelacion),
            await _cuentaServicio.ListarPorCobrarAsync(1, cancelacion),
            await _cuentaServicio.ListarPorPagarAsync(1, cancelacion),
            EsAdministrador ? await _cajaServicio.ListarCategoriasAsync(cancelacion) : null));

    [HttpGet("cajas")]
    public async Task<IActionResult> Cajas(CancellationToken cancelacion) =>
        PartialView("_Cajas", await FilasCajasAsync(cancelacion));

    /// <summary>Las opciones del filtro de movimientos (cambian cuando el administrador crea o quita cajas).</summary>
    [HttpGet("opciones")]
    public async Task<IActionResult> Opciones(CancellationToken cancelacion) =>
        PartialView("_OpcionesCajas", await _cajaServicio.ListarCajasAsync(cancelacion));

    [HttpGet("movimientos")]
    public async Task<IActionResult> Movimientos(DateOnly fecha, int? cajaId, CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_Movimientos", await _cajaServicio.ListarMovimientosAsync(fecha, cajaId, pagina, cancelacion));

    [HttpGet("movimiento")]
    public async Task<IActionResult> FormularioMovimiento(int? cajaId, CancellationToken cancelacion) =>
        PartialView("_FormularioMovimiento", new FormularioMovimientoVista(
            await _cajaServicio.ListarCajasAsync(cancelacion), await _cajaServicio.ListarCategoriasAsync(cancelacion), cajaId));

    [HttpGet("transferencia")]
    public async Task<IActionResult> FormularioTransferencia(int? cajaId, CancellationToken cancelacion) =>
        PartialView("_FormularioTransferencia", new FormularioTransferenciaVista(
            await _cajaServicio.ListarCajasAsync(cancelacion), await _cajaServicio.ListarDestinosAsync(cancelacion), cajaId));

    /// <summary>La caja con su saldo de este momento, para contar la plata.</summary>
    [HttpGet("cuadre/{id:int}")]
    public async Task<IActionResult> FormularioCuadre(int id, CancellationToken cancelacion) =>
        PartialView("_FormularioCuadre", await _cajaServicio.ObtenerCajaAsync(id, cancelacion));

    [HttpGet("por-cobrar")]
    public async Task<IActionResult> PorCobrar(CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_PorCobrar", await _cuentaServicio.ListarPorCobrarAsync(pagina, cancelacion));

    [HttpGet("por-pagar")]
    public async Task<IActionResult> PorPagar(CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_PorPagar", await _cuentaServicio.ListarPorPagarAsync(pagina, cancelacion));

    /// <summary>Abono a una venta a crédito: entra a una caja que ve o a cualquier cuenta.</summary>
    [HttpGet("abono/{ventaId:int}")]
    public async Task<IActionResult> FormularioAbono(int ventaId, CancellationToken cancelacion)
    {
        var cuenta = await _cuentaServicio.ObtenerPorCobrarAsync(ventaId, cancelacion);
        return PartialView("_FormularioPago", new FormularioPagoVista(
            $"Abono de {cuenta.Cliente}", $"Venta #{cuenta.VentaId} del {Formatos.Fecha(cuenta.FechaVenta)} por {Formatos.Pesos(cuenta.Total)}",
            cuenta.Debe, await _cuentaServicio.ListarCajasAbonoAsync(cancelacion), false,
            $"/api/caja/por-cobrar/{ventaId}/abonos", "Anotar abono"));
    }

    /// <summary>Pago de un pedido recibido: sale de una caja que ve.</summary>
    [HttpGet("pago/{pedidoId:int}")]
    public async Task<IActionResult> FormularioPago(int pedidoId, CancellationToken cancelacion)
    {
        var cuenta = await _cuentaServicio.ObtenerPorPagarAsync(pedidoId, cancelacion);
        return PartialView("_FormularioPago", new FormularioPagoVista(
            $"Pago a {cuenta.Proveedor}", $"Pedido #{cuenta.PedidoId} de {cuenta.Insumo}, recibido el {Formatos.Fecha(cuenta.FechaRecepcion)}, por {Formatos.Pesos(cuenta.Valor)}",
            cuenta.Debe, await _cajaServicio.ListarCajasAsync(cancelacion), true,
            $"/api/caja/por-pagar/{pedidoId}/pagos", "Anotar pago"));
    }

    /// <summary>Vale: de qué caja sale y a qué vendedor se le da.</summary>
    [HttpGet("vale")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> FormularioVale(CancellationToken cancelacion) =>
        PartialView("_FormularioVale", new FormularioValeVista(
            await _cajaServicio.ListarCajasAsync(cancelacion), await _comisionServicio.ListarVendedoresAsync(cancelacion)));

    [HttpGet("categorias")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> Categorias(CancellationToken cancelacion) =>
        PartialView("_Categorias", await _cajaServicio.ListarCategoriasAsync(cancelacion));

    /// <summary>Campos de la caja: vacíos para crear o con sus datos para editar.</summary>
    [HttpGet("caja")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> FormularioCaja(int? id, CancellationToken cancelacion) =>
        PartialView("_FormularioCaja", new FormularioCajaVista(
            id is { } cajaId ? await _cajaServicio.ObtenerCajaAsync(cajaId, cancelacion) : null,
            await _cajaServicio.ListarResponsablesAsync(cancelacion)));

    [HttpGet("categoria")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> FormularioCategoria(int? id, CancellationToken cancelacion) =>
        PartialView("_FormularioCategoria", id is { } categoriaId ? await _cajaServicio.ObtenerCategoriaAsync(categoriaId, cancelacion) : null);

    private async Task<FilasCajasVista> FilasCajasAsync(CancellationToken cancelacion) =>
        new(await _cajaServicio.ListarCajasAsync(cancelacion), EsAdministrador);
}
