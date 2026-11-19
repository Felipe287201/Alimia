using Alimia.Api.Models;

namespace Alimia.Api.Servicios.Cajas;

/// <summary>Lo que las ventas mueven en la caja. Solo agrega movimientos: los guarda quien llama.</summary>
public interface ICajaVentas
{
    /// <summary>Las cuentas a donde puede llegar una transferencia o un pago con tarjeta.</summary>
    Task<IReadOnlyList<CajaOpcionDto>> ListarCuentasAsync(CancellationToken cancelacion);
    /// <summary>De contado: entra a su caja. A crédito no hace nada. Lleva el total ya calculado.</summary>
    Task RegistrarVentaAsync(Venta venta, int? cuentaId);
    /// <summary>
    /// Le devuelve la plata al cliente por donde pagó: en efectivo, de la caja de quien la devuelve; por transferencia o
    /// tarjeta, de la cuenta a la que entró.
    /// </summary>
    Task DevolverPlataAsync(Venta venta, decimal valor);
    /// <summary>En un cambio, lo devuelto sale de la misma caja a la que entra la venta nueva (allí queda la diferencia).</summary>
    Task DevolverEnCambioAsync(Venta venta, decimal valor, FormaPago formaPago, int? cuentaId);
    /// <summary>
    /// Planilla cerrada (con su total): lo transferido entra a cada cuenta y el resto, en efectivo, a la caja del
    /// vendedor; los gastos de la ruta salen de esa caja. Entre transferencias y gastos no pueden pasar del total.
    /// </summary>
    Task RegistrarPlanillaAsync(PlanillaRuta planilla, IReadOnlyList<PagoCuentaPlanillaDto> transferencias,
        IReadOnlyList<GastoRutaDto> gastos);
    /// <summary>A dónde fue la plata de la planilla (lo vigente: sin lo ya reversado).</summary>
    Task<IReadOnlyList<DineroPlanillaDto>> DineroDePlanillaAsync(int planillaId, CancellationToken cancelacion);
    Task ReversarVentaAsync(int ventaId);
    Task ReversarPlanillaAsync(int planillaId);
}
