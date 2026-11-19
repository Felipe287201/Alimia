using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/ventas")]
// Lo que la página de Ventas cambia sin recargar: registrar una venta; anularla, la forma de pago del vendedor y pagar
// su quincena (el administrador).
[Authorize(Policy = Politicas.Ventas)]
public class VentasApiController : ControllerBase
{
    private readonly IVentaServicio _ventaServicio;
    private readonly IComisionServicio _comisionServicio;

    public VentasApiController(IVentaServicio ventaServicio, IComisionServicio comisionServicio)
    {
        _ventaServicio = ventaServicio;
        _comisionServicio = comisionServicio;
    }

    [HttpPost]
    public async Task<ActionResult<AvisoDto>> Registrar(RegistrarVentaDto datos)
    {
        var venta = await _ventaServicio.RegistrarAsync(datos);
        return Ok(new AvisoDto($"Venta #{venta.Id} a {venta.Cliente} por {Formatos.Pesos(venta.Total)} · {ReglasVentas.Nombre(venta.FormaPago)}."));
    }

    /// <summary>Anular es decisión del administrador: devuelve el producto terminado.</summary>
    [HttpPost("{id:int}/anular")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> Anular(int id, AnularVentaDto datos)
    {
        await _ventaServicio.AnularAsync(id, datos.Motivo);
        return NoContent();
    }

    /// <summary>La forma de pago del vendedor la pone el administrador.</summary>
    [HttpPut("comisiones/{vendedorId:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> GuardarComision(int vendedorId, ComisionGuardarDto datos)
    {
        await _comisionServicio.GuardarFormaAsync(vendedorId, datos);
        return NoContent();
    }

    /// <summary>Pagar la quincena es del administrador: sale de una caja y queda guardado cómo se calculó.</summary>
    [HttpPost("comisiones/pagar")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<ActionResult<AvisoDto>> PagarComision(PagarComisionDto datos)
    {
        var comision = await _comisionServicio.PagarAsync(datos);
        return Ok(new AvisoDto(comision.Total > 0
            ? $"{comision.Vendedor}: se le pagaron {Formatos.Pesos(comision.Total)}."
            : $"{comision.Vendedor}: quincena cerrada sin pago (los vales suman {Formatos.Pesos(comision.Vales)})."));
    }
}
