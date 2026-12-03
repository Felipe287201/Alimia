
namespace Alimia.Api.Models;

public class Producto : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    /// <summary>EAN-13 de la etiqueta que se pega en la prenda (Punto de venta); se genera al imprimir la primera.</summary>
    public string? CodigoBarras { get; set; }
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Talla de la prenda (Punto de venta), escrita libre; vacía en los insumos.</summary>
    public string? Talla { get; set; }
    /// <summary>Color de la prenda (Punto de venta), escrito libre; vacío en los insumos.</summary>
    public string? Color { get; set; }
    /// <summary>Sección de la prenda (Punto de venta), para las metas de venta; vacía en los insumos.</summary>
    public SeccionPrenda? Seccion { get; set; }
    public string? Descripcion { get; set; }
    public int CategoriaId { get; set; }
    /// <summary>Unidad en que se usa y se cuentan las existencias (cómo lo vende cada proveedor va en ProductoProveedor).</summary>
    public int UnidadMedidaId { get; set; }
    /// <summary>Costo por unidad de uso: promedio de lo pagado en las compras.</summary>
    public decimal PrecioCompra { get; set; }
    /// <summary>A cuánto se vende (Ventas); vacío: no se vende.</summary>
    public decimal? PrecioVenta { get; set; }
    public decimal StockActual { get; set; }
    public decimal StockMinimo { get; set; }
    public string? Ubicacion { get; set; }
    public string? UrlImagen { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public bool Activo { get; set; } = true;

    public Categoria? Categoria { get; set; }
    public UnidadMedida? UnidadMedida { get; set; }
    public List<ProductoProveedor> ProductosProveedores { get; set; } = new();

    public string EstadoInventario =>
        ReglasInventario.CalcularEstado(StockActual, StockMinimo, FechaVencimiento);
}
