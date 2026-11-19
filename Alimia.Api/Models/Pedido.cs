namespace Alimia.Api.Models;

public enum EstadoPedido { Pendiente, Recibido, Cancelado }

public class Pedido : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public int ProveedorId { get; set; }
    /// <summary>En la unidad de medida del insumo: es lo que suma a las existencias al llegar.</summary>
    public decimal Cantidad { get; set; }
    /// <summary>
    /// Lo pactado con el proveedor: la presentación (bulto…), cuánto trae cada una, cuántas y a qué precio.
    /// Se guarda aquí porque la lista de precios puede cambiar. Vacío en pedidos anteriores a este dato.
    /// </summary>
    public int? UnidadCompraId { get; set; }
    public decimal? FactorCompra { get; set; }
    public decimal? CantidadCompra { get; set; }
    public decimal? PrecioUnitario { get; set; }
    /// <summary>Lo que cuesta todo el pedido. Vacío solo en pedidos anteriores a este dato.</summary>
    public decimal? ValorTotal { get; set; }
    public EstadoPedido Estado { get; set; } = EstadoPedido.Pendiente;
    public DateTime FechaPedido { get; set; }
    public DateTime? FechaRecepcion { get; set; }
    /// <summary>Recibido con valor: se le debe al proveedor su valor menos lo pagado (Caja › Por pagar).</summary>
    public bool PorPagar { get; set; }
    public int UsuarioRegistroId { get; set; }

    public Producto? Producto { get; set; }
    public Proveedor? Proveedor { get; set; }
    public UnidadMedida? UnidadCompra { get; set; }
    public Usuario? UsuarioRegistro { get; set; }
}
