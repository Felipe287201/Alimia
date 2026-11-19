namespace Alimia.Api.Models.Vistas;

/// <summary>
/// Página de Caja: las cajas que ve (con su saldo), los movimientos de hoy, lo que se debe cobrar y pagar y, para el
/// administrador, las categorías.
/// </summary>
public record CajaPaginaVista(
    FilasCajasVista Cajas, MovimientosDiaDto Movimientos, CuentasDto<CuentaCobrarDto> PorCobrar, CuentasDto<CuentaPagarDto> PorPagar,
    IReadOnlyList<CategoriaCajaDto>? Categorias);

/// <summary>Crear, editar y desactivar cajas es del administrador; cuadrar, de quien la ve.</summary>
public record FilasCajasVista(IReadOnlyList<CajaDto> Cajas, bool EsAdministrador);

/// <summary>Campos de un ingreso o egreso: las cajas que ve, las categorías activas y la caja elegida, si viene de una.</summary>
public record FormularioMovimientoVista(IReadOnlyList<CajaDto> Cajas, IReadOnlyList<CategoriaCajaDto> Categorias, int? CajaId);

/// <summary>Campos de la transferencia: sale de una caja que ve y va a cualquier caja activa.</summary>
public record FormularioTransferenciaVista(IReadOnlyList<CajaDto> Origenes, IReadOnlyList<CajaOpcionDto> Destinos, int? CajaId);

/// <summary>Campos de la caja (vacíos para crear) y quién puede tenerla a su cargo.</summary>
public record FormularioCajaVista(CajaDto? Caja, IReadOnlyList<ResponsableDto> Responsables);

/// <summary>
/// Campos de un abono del cliente o un pago al proveedor: qué se debe, cuánto y en qué caja. Ruta: a dónde lo envía
/// caja.js. En el pago se ve el saldo de cada caja (no puede sacar más de lo que hay).
/// </summary>
public record FormularioPagoVista(
    string Titulo, string Detalle, decimal Debe, IReadOnlyList<CajaDto> Cajas, bool MostrarSaldo, string Ruta, string Boton);

/// <summary>Campos del vale: la caja de donde sale y a qué vendedor se le da.</summary>
public record FormularioValeVista(IReadOnlyList<CajaDto> Cajas, IReadOnlyList<VendedorDto> Vendedores);
