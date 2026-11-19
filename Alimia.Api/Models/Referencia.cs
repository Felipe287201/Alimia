namespace Alimia.Api.Models;

/// <summary>
/// Lo que la empresa produce y vende (arepa, empanada…). Su receta dice qué insumos lleva un lote que rinde
/// <see cref="Rendimiento"/> unidades; el costo de una unidad sale del costo de hoy de esos insumos.
/// </summary>
public class Referencia : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    /// <summary>Precio base de una unidad.</summary>
    public decimal PrecioVenta { get; set; }
    public decimal? PesoGramos { get; set; }
    /// <summary>Cuántas unidades salen de la receta (1 si la receta es por unidad).</summary>
    public decimal Rendimiento { get; set; } = 1;
    /// <summary>Producto terminado listo para vender (unidades) y lo que cuesta cada una, en promedio.</summary>
    public decimal StockActual { get; set; }
    public decimal CostoPromedio { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public bool Activo { get; set; } = true;

    public List<RecetaInsumo> Receta { get; set; } = new();
}

/// <summary>Un insumo de la receta y cuánto lleva todo el lote, en la unidad de medida del insumo.</summary>
public class RecetaInsumo : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int ReferenciaId { get; set; }
    public int ProductoId { get; set; }
    public decimal Cantidad { get; set; }

    public Referencia? Referencia { get; set; }
    public Producto? Producto { get; set; }
}
