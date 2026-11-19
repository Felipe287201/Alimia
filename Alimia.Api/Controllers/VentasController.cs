using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Models.Vistas;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Ventas: la página (nueva venta, ventas del día, planilla de ruta y quincena) y las vistas parciales que pide ventas.js
/// al cambiar de cliente, de día, de vendedor o de quincena. Registrar, anular y lo que cambia la planilla van por la API.
/// </summary>
[Route("ventas")]
[Authorize(Policy = Politicas.Ventas)]
public class VentasController : PaginaInternaController
{
    private readonly IVentaServicio _ventaServicio;
    private readonly IPlanillaRutaServicio _planillaServicio;
    private readonly ICajaVentas _caja;
    private readonly IComisionServicio _comisionServicio;
    private readonly ICajaServicio _cajaServicio;

    public VentasController(IVentaServicio ventaServicio, IPlanillaRutaServicio planillaServicio, ICajaVentas caja,
        IComisionServicio comisionServicio, ICajaServicio cajaServicio)
    {
        _ventaServicio = ventaServicio;
        _planillaServicio = planillaServicio;
        _caja = caja;
        _comisionServicio = comisionServicio;
        _cajaServicio = cajaServicio;
    }

    private bool EsAdministrador => User.NivelAcceso() >= NivelesAcceso.Total;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancelacion)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        // Con la planilla de hoy abierta, la venta sale de la ruta por defecto.
        var tieneRuta = await _ventaServicio.TieneRutaHoyAsync(cancelacion);
        return View(new VentasVista(
            await _ventaServicio.ListarClientesAsync(cancelacion),
            await _ventaServicio.ObtenerPreciosAsync(null, tieneRuta, cancelacion),
            await _caja.ListarCuentasAsync(cancelacion),
            await DiaAsync(hoy, 1, cancelacion),
            await _planillaServicio.ListarVendedoresAsync(cancelacion),
            await _planillaServicio.ObtenerDiaAsync(hoy, null, cancelacion),
            await _comisionServicio.ObtenerQuincenaAsync(hoy.Year, hoy.Month, ReglasVentas.NumeroQuincena(hoy), cancelacion),
            tieneRuta));
    }

    /// <summary>
    /// Referencias con el precio del cliente elegido (sin cliente: precio base) y lo que hay: en la planta o, desde la
    /// ruta, en la planilla de hoy.
    /// </summary>
    [HttpGet("precios")]
    public async Task<IActionResult> Precios(int? clienteId, bool ruta, CancellationToken cancelacion) =>
        PartialView("_Lineas", await _ventaServicio.ObtenerPreciosAsync(clienteId, ruta, cancelacion));

    [HttpGet("dia")]
    public async Task<IActionResult> Dia(DateOnly fecha, CancellationToken cancelacion, int pagina = 1) =>
        PartialView("_VentasDia", await DiaAsync(fecha, pagina, cancelacion));

    [HttpGet("detalle/{id:int}")]
    public async Task<IActionResult> Detalle(int id, CancellationToken cancelacion) =>
        PartialView("_Detalle", new DetalleVentaVista(await _ventaServicio.ObtenerAsync(id, cancelacion), EsAdministrador));

    [HttpGet("quincena")]
    public async Task<IActionResult> Quincena([FromQuery] int anio, [FromQuery] int mes, [FromQuery] int numero, CancellationToken cancelacion)
    {
        ValidarQuincena(anio, mes, numero);
        return PartialView("_Quincena", new QuincenaVista(await _comisionServicio.ObtenerQuincenaAsync(anio, mes, numero, cancelacion), EsAdministrador));
    }

    /// <summary>La forma de pago del vendedor (fijo y porcentaje), para ponerla o cambiarla.</summary>
    [HttpGet("comision/{vendedorId:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> FormularioComision(int vendedorId, CancellationToken cancelacion) =>
        PartialView("_FormularioComision", await _comisionServicio.ObtenerFormaAsync(vendedorId, cancelacion));

    /// <summary>Cómo queda la quincena del vendedor y de qué caja sale el pago.</summary>
    [HttpGet("pago-comision")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> FormularioPagoComision([FromQuery] int vendedorId, [FromQuery] int anio, [FromQuery] int mes,
        [FromQuery] int numero, CancellationToken cancelacion)
    {
        ValidarQuincena(anio, mes, numero);
        return PartialView("_PagoComision", new PagoComisionVista(
            await _comisionServicio.ObtenerComisionAsync(vendedorId, anio, mes, numero, cancelacion),
            await _cajaServicio.ListarCajasAsync(cancelacion)));
    }

    private static void ValidarQuincena(int anio, int mes, int numero)
    {
        if (mes is < 1 or > 12 || numero is < 1 or > 2 || anio < 2000) throw new ReglaNegocioException("Elige un mes y una quincena válidos.");
    }

    /// <summary>La planilla de ruta del vendedor ese día (sin vendedor: la de quien consulta).</summary>
    [HttpGet("planilla")]
    public async Task<IActionResult> Planilla(DateOnly fecha, int? vendedorId, CancellationToken cancelacion) =>
        PartialView("_Planilla", await _planillaServicio.ObtenerDiaAsync(fecha, vendedorId, cancelacion));

    /// <summary>Referencias para el cargue, con el precio de la lista de la planilla y lo que hay en la planta.</summary>
    [HttpGet("planilla/{id:int}/cargue")]
    public async Task<IActionResult> Cargue(int id, CancellationToken cancelacion) =>
        PartialView("_Lineas", await _planillaServicio.ObtenerCargueAsync(id, cancelacion));

    /// <summary>El cierre: lo que llevó, domicilios, descuentos, transferencias (a las cuentas) y gastos de la ruta.</summary>
    [HttpGet("planilla/{id:int}/cierre")]
    public async Task<IActionResult> Cierre(int id, CancellationToken cancelacion) =>
        PartialView("_Cierre", new CierrePlanillaVista(
            await _planillaServicio.ObtenerCierreAsync(id, cancelacion),
            await _caja.ListarCuentasAsync(cancelacion),
            (await _cajaServicio.ListarCategoriasAsync(cancelacion)).Where(c => c.Clasificacion != ClasificacionCaja.Ingreso).ToList()));

    private async Task<VentasDiaVista> DiaAsync(DateOnly fecha, int pagina, CancellationToken cancelacion) =>
        new(await _ventaServicio.ListarDelDiaAsync(fecha, pagina, cancelacion), EsAdministrador);
}
