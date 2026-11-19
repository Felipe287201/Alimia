namespace Alimia.Api.Models;

public enum TipoMovimiento { Entrada, Salida }

/// <summary>
/// Por qué entra o sale un insumo. Inicial, Produccion, Ajuste, Venta y Anulacion los pone el sistema (al crear el
/// insumo, al registrar lo producido, al contarlo, al venderlo y al anular esa venta); los demás los elige quien
/// registra. Deben coincidir con CK_MovimientosInventario_Motivo.
/// </summary>
public enum MotivoMovimiento { Inicial, Compra, Devolucion, Uso, Produccion, Perdida, Vencido, Ajuste, Venta, Anulacion }

public class MovimientoInventario : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public TipoMovimiento Tipo { get; set; }
    public MotivoMovimiento Motivo { get; set; }
    public decimal Cantidad { get; set; }
    /// <summary>Costo por unidad de uso al momento del movimiento: lo pagado en una compra, el costo promedio en lo demás.</summary>
    public decimal CostoUnitario { get; set; }
    public DateTime FechaMovimiento { get; set; }
    public int? PedidoId { get; set; }
    /// <summary>A quién se le compró (solo en compras con proveedor).</summary>
    public int? ProveedorId { get; set; }
    /// <summary>La producción que gastó el insumo (solo en salidas por producción).</summary>
    public int? PlanProduccionId { get; set; }
    /// <summary>La venta del insumo (salida «Venta» y su anulación).</summary>
    public int? VentaId { get; set; }
    public int UsuarioRegistroId { get; set; }

    public Producto? Producto { get; set; }
    public Pedido? Pedido { get; set; }
    public Proveedor? Proveedor { get; set; }
    public Venta? Venta { get; set; }
    public Usuario? UsuarioRegistro { get; set; }
}
