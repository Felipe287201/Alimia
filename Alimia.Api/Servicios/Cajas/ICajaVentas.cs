using Alimia.Api.Models;

namespace Alimia.Api.Servicios.Cajas;

/// <summary>Lo que las ventas mueven en la caja. Solo agrega movimientos: los guarda quien llama.</summary>
public interface ICajaVentas
{
    /// <summary>Las cuentas a donde puede llegar una transferencia o un pago con tarjeta.</summary>
    Task<IReadOnlyList<CajaOpcionDto>> ListarCuentasAsync(CancellationToken cancelacion);
    /// <summary>
    /// De contado: entra a su caja. A crédito no hace nada. Lleva el total ya calculado. Con varias formas de pago, cada
    /// parte entra a la suya y entre todas deben sumar el total; sin <paramref name="pagos"/>, todo va con la de la venta.
    /// </summary>
    Task RegistrarVentaAsync(Venta venta, int? cuentaId, IReadOnlyList<PagoVentaDto> pagos);
    /// <summary>Con qué se pagó cada venta, sin lo devuelto. Las que no movieron plata (a crédito, cambio por el mismo valor) no salen.</summary>
    Task<IReadOnlyDictionary<int, IReadOnlyList<PagoDto>>> PagosAsync(IReadOnlyCollection<int> ventaIds, CancellationToken cancelacion);
    /// <summary>
    /// Le devuelve la plata al cliente por donde pagó: en efectivo, de la caja de quien la devuelve; por transferencia o
    /// tarjeta, de la cuenta a la que entró. Si ese tiquete no movió plata (un cambio por el mismo valor), por donde se pagó
    /// el tiquete original. Si pagó con varias formas, primero se devuelve lo que pagó en efectivo y lo demás por las otras.
    /// </summary>
    /// <returns>Cuánto se le devuelve por cada forma de pago.</returns>
    Task<IReadOnlyList<PagoDto>> DevolverPlataAsync(Venta venta, decimal valor);
    /// <summary>
    /// Planilla cerrada (con su total): lo transferido entra a cada cuenta y el resto, en efectivo, a la caja del
    /// vendedor; los gastos de la ruta salen de esa caja. Entre transferencias y gastos no pueden pasar del total.
    /// </summary>
    Task RegistrarPlanillaAsync(PlanillaRuta planilla, IReadOnlyList<PagoCuentaPlanillaDto> transferencias,
        IReadOnlyList<GastoRutaDto> gastos);
    /// <summary>A dónde fue la plata de la planilla (lo vigente: sin lo ya reversado).</summary>
    Task<IReadOnlyList<DineroPlanillaDto>> DineroDePlanillaAsync(int planillaId, CancellationToken cancelacion);
    /// <summary>Plata que alguien saca, con su justificación: en efectivo, de la caja de quien tiene la sesión (sin caja propia, de la principal); por transferencia, de la cuenta elegida.</summary>
    Task RegistrarRetiroAsync(RetirarCajaDto datos);
    /// <summary>Devuelve a la misma caja lo de un retiro mal escrito, con el motivo.</summary>
    void AnularRetiro(MovimientoCaja retiro, string motivo);
    Task ReversarVentaAsync(int ventaId);
    Task ReversarPlanillaAsync(int planillaId);
}
