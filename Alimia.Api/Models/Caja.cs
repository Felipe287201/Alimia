namespace Alimia.Api.Models;

/// <summary>Efectivo: la plata que tiene alguien. Cuenta: Nequi, banco… (a donde llegan transferencias y tarjeta).</summary>
public enum TipoCaja { Efectivo, Cuenta }

public enum TipoMovimientoCaja { Ingreso, Egreso }

/// <summary>
/// De dónde sale el movimiento. Manual: lo escribe la persona, con su categoría. Abono: un cliente paga parte de una
/// venta a crédito. PagoPedido: se le paga al proveedor un pedido recibido. Vale: adelanto a un vendedor (se descuenta
/// de su quincena). Comision: pago de la quincena del vendedor. Los demás los crea el sistema (Apertura: saldo
/// inicial; Reverso: venta o retiro anulado, o planilla reabierta; Devolucion: lo que se le devolvió al cliente de una venta).
/// Retiro: el efectivo que alguien saca de la caja del Punto de venta, con su justificación.
/// </summary>
public enum MotivoMovimientoCaja { Apertura, Manual, Venta, Planilla, Transferencia, Cuadre, Reverso, Abono, PagoPedido, Vale, Comision, Devolucion, Retiro }

/// <summary>Área de la empresa a la que se carga una categoría (para el estado de resultados).</summary>
public enum AreaCaja { Produccion, Distribucion, Administracion, Ventas }

/// <summary>Costo y Gasto son egresos; Ingreso es lo que entra fuera de las ventas.</summary>
public enum ClasificacionCaja { Costo, Gasto, Ingreso }

/// <summary>
/// Una caja de efectivo o una cuenta, con su responsable. Su saldo es la suma de sus movimientos. La principal (de
/// efectivo) recibe el efectivo de quien no tiene caja propia.
/// </summary>
public class Caja : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public TipoCaja Tipo { get; set; }
    public int? UsuarioResponsableId { get; set; }
    public bool Principal { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }

    public Usuario? Responsable { get; set; }
    public List<MovimientoCaja> Movimientos { get; set; } = new();
}

/// <summary>En qué se gasta o de dónde entra la plata, con su área y si es costo, gasto o ingreso.</summary>
public class CategoriaCaja : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public AreaCaja Area { get; set; }
    public ClasificacionCaja Clasificacion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
}

public class MovimientoCaja : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public int CajaId { get; set; }
    public TipoMovimientoCaja Tipo { get; set; }
    public MotivoMovimientoCaja Motivo { get; set; }
    public decimal Valor { get; set; }
    /// <summary>Venta: con qué se pagó esta parte (una venta puede pagarse con varias formas). Vacío en lo de antes: la de la venta.</summary>
    public FormaPago? FormaPago { get; set; }
    public DateOnly Fecha { get; set; }
    public int? CategoriaCajaId { get; set; }
    public string? Descripcion { get; set; }
    public int? VentaId { get; set; }
    public int? PlanillaRutaId { get; set; }
    public int? CajaRelacionadaId { get; set; }
    public int? CuadreCajaId { get; set; }
    public int? PedidoId { get; set; }
    /// <summary>Vale: a qué vendedor se le dio. Retiro: quién se llevó la plata.</summary>
    public int? UsuarioVendedorId { get; set; }
    public int? LiquidacionComisionId { get; set; }
    /// <summary>Reverso de un retiro: el retiro que anula.</summary>
    public int? MovimientoAnuladoId { get; set; }
    public DateTime FechaRegistro { get; set; }
    public int UsuarioRegistroId { get; set; }

    public Caja? Caja { get; set; }
    public CategoriaCaja? Categoria { get; set; }
    public Venta? Venta { get; set; }
    public PlanillaRuta? PlanillaRuta { get; set; }
    public Caja? CajaRelacionada { get; set; }
    public CuadreCaja? Cuadre { get; set; }
    public Pedido? Pedido { get; set; }
    public Usuario? Vendedor { get; set; }
    public LiquidacionComision? Liquidacion { get; set; }
    public Usuario? Registro { get; set; }
}

/// <summary>Un conteo de la plata de una caja: lo que decía el sistema y lo que había de verdad.</summary>
public class CuadreCaja : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public int CajaId { get; set; }
    public decimal SaldoSistema { get; set; }
    public decimal SaldoContado { get; set; }
    public string? Observacion { get; set; }
    public DateTime FechaCuadre { get; set; }
    public int UsuarioRegistroId { get; set; }

    public Caja? Caja { get; set; }
}
