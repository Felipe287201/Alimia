namespace Alimia.Api.Models.Vistas;

/// <summary>
/// Página de Ventas: nueva venta (con las cuentas a donde llega una transferencia o tarjeta y, si quien vende tiene su
/// planilla de hoy abierta, la opción de vender desde la ruta), las ventas de hoy, la planilla de ruta de hoy (el
/// administrador elige el vendedor) y la quincena actual.
/// </summary>
public record VentasVista(
    IReadOnlyList<ClienteVentaDto> Clientes, PreciosVentaDto Precios, IReadOnlyList<CajaOpcionDto> Cuentas, VentasDiaVista Dia,
    IReadOnlyList<VendedorDto> Vendedores, PlanillaDiaDto Planilla, QuincenaDto Quincena, bool TieneRutaHoy);

/// <summary>Cerrar la planilla: sus datos, las cuentas a donde pudo llegar una transferencia y las categorías de gasto.</summary>
public record CierrePlanillaVista(DatosCierreDto Datos, IReadOnlyList<CajaOpcionDto> Cuentas, IReadOnlyList<CategoriaCajaDto> CategoriasGasto);

/// <summary>Las ventas de un día. El administrador las ve todas (con su vendedor); el vendedor, las suyas.</summary>
public record VentasDiaVista(VentasDiaDto Datos, bool VeTodas);

/// <summary>Una venta. Anularla es decisión del administrador.</summary>
public record DetalleVentaVista(VentaDetalleDto Venta, bool PuedeAnular);

/// <summary>La quincena con la comisión de cada vendedor. Poner la forma de pago y pagar es del administrador.</summary>
public record QuincenaVista(QuincenaDto Datos, bool EsAdministrador);

/// <summary>Un tramo de la comisión en el formulario (Tramo null: la plantilla en blanco para agregar).</summary>
public record FilaTramoVista(int Indice, TramoComisionDto? Tramo);

/// <summary>Lo que se le paga al vendedor por la quincena y las cajas de donde puede salir.</summary>
public record PagoComisionVista(ComisionQuincenaDto Comision, IReadOnlyList<CajaDto> Cajas);
