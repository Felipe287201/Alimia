using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/caja")]
// Lo que la página de Caja cambia sin recargar: movimientos, transferencias, cuadre, abonos y pagos (quien tiene Caja);
// cajas y categorías (el administrador).
[Authorize(Policy = Politicas.Caja)]
public class CajaApiController : ControllerBase
{
    private readonly ICajaServicio _cajaServicio;
    private readonly ICuentaServicio _cuentaServicio;

    public CajaApiController(ICajaServicio cajaServicio, ICuentaServicio cuentaServicio)
    {
        _cajaServicio = cajaServicio;
        _cuentaServicio = cuentaServicio;
    }

    [HttpPost("movimientos")]
    public async Task<IActionResult> RegistrarMovimiento(MovimientoManualDto datos)
    {
        await _cajaServicio.RegistrarMovimientoAsync(datos);
        return NoContent();
    }

    [HttpPost("transferencias")]
    public async Task<IActionResult> Transferir(TransferenciaCajaDto datos)
    {
        await _cajaServicio.TransferirAsync(datos);
        return NoContent();
    }

    [HttpPost("{id:int}/cuadre")]
    public async Task<ActionResult<AvisoDto>> Cuadrar(int id, CuadreCajaDto datos)
    {
        var cuadre = await _cajaServicio.CuadrarAsync(id, datos);
        var resultado = cuadre.Diferencia switch
        {
            0 => "Cuadra.",
            > 0 => $"Sobran {Formatos.Pesos(cuadre.Diferencia)}: quedaron como sobrante.",
            _ => $"Faltan {Formatos.Pesos(-cuadre.Diferencia)}: quedaron como faltante."
        };
        return Ok(new AvisoDto($"{cuadre.Caja}: {resultado} El saldo queda en {Formatos.Pesos(cuadre.SaldoContado)}."));
    }

    [HttpPost("por-cobrar/{ventaId:int}/abonos")]
    public async Task<ActionResult<AvisoDto>> Abonar(int ventaId, PagoCuentaDto datos)
    {
        var debe = await _cuentaServicio.AbonarAsync(ventaId, datos);
        return Ok(new AvisoDto(debe == 0 ? $"Venta #{ventaId} pagada del todo." : $"De la venta #{ventaId} queda debiendo {Formatos.Pesos(debe)}."));
    }

    [HttpPost("por-pagar/{pedidoId:int}/pagos")]
    public async Task<ActionResult<AvisoDto>> Pagar(int pedidoId, PagoCuentaDto datos)
    {
        var debe = await _cuentaServicio.PagarAsync(pedidoId, datos);
        return Ok(new AvisoDto(debe == 0 ? $"Pedido #{pedidoId} pagado del todo." : $"Del pedido #{pedidoId} se queda debiendo {Formatos.Pesos(debe)}."));
    }

    // ---------------------------------------------------------------- Del administrador
    /// <summary>Dar un vale es decisión del administrador: se descuenta de la quincena del vendedor.</summary>
    [HttpPost("vales")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> DarVale(ValeDto datos)
    {
        await _cajaServicio.DarValeAsync(datos);
        return NoContent();
    }

    [HttpPost]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> CrearCaja(CajaGuardarDto datos)
    {
        await _cajaServicio.CrearCajaAsync(datos);
        return NoContent();
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> ActualizarCaja(int id, CajaGuardarDto datos)
    {
        await _cajaServicio.ActualizarCajaAsync(id, datos);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> DesactivarCaja(int id)
    {
        await _cajaServicio.DesactivarCajaAsync(id);
        return NoContent();
    }

    [HttpPost("categorias")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> CrearCategoria(CategoriaCajaGuardarDto datos)
    {
        await _cajaServicio.CrearCategoriaAsync(datos);
        return NoContent();
    }

    [HttpPut("categorias/{id:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> ActualizarCategoria(int id, CategoriaCajaGuardarDto datos)
    {
        await _cajaServicio.ActualizarCategoriaAsync(id, datos);
        return NoContent();
    }

    [HttpDelete("categorias/{id:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> DesactivarCategoria(int id)
    {
        await _cajaServicio.DesactivarCategoriaAsync(id);
        return NoContent();
    }
}
