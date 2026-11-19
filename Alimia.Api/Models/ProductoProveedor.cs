namespace Alimia.Api.Models;

/// <summary>
/// Un proveedor que surte un insumo y cómo se lo vende: en qué unidad (bulto, bloque…), cuánto trae en la unidad
/// de medida del insumo y a qué precio. El precio se actualiza con cada compra.
/// </summary>
public class ProductoProveedor : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int ProductoId { get; set; }
    public int ProveedorId { get; set; }
    public int UnidadCompraId { get; set; }
    public decimal FactorCompra { get; set; } = 1;
    /// <summary>Precio de una unidad de compra.</summary>
    public decimal PrecioCompra { get; set; }
    public DateTime FechaActualizacion { get; set; }

    public Producto? Producto { get; set; }
    public Proveedor? Proveedor { get; set; }
    public UnidadMedida? UnidadCompra { get; set; }
}
