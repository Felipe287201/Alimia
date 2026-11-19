using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

public record ProductoDto(
    int Id,
    string Codigo,
    string Nombre,
    string? Descripcion,
    int CategoriaId,
    string Categoria,
    int UnidadMedidaId,
    string UnidadMedida,
    decimal PrecioCompra,
    decimal StockActual,
    decimal StockMinimo,
    string? Ubicacion,
    string? UrlImagen,
    DateOnly? FechaVencimiento,
    string EstadoInventario,
    decimal? PrecioVenta);

public record ProductoResumenDto(int Id, string Nombre, decimal StockActual, decimal StockMinimo, string UnidadMedida, DateOnly? FechaVencimiento);

public record AlertasInventarioDto(
    IReadOnlyList<ProductoResumenDto> Agotados,
    IReadOnlyList<ProductoResumenDto> PorAgotarse,
    IReadOnlyList<ProductoResumenDto> PorVencer);

public class ProductoGuardarDto
{
    [Required(ErrorMessage = "Escribe el código."), StringLength(20, ErrorMessage = "El código admite hasta 20 caracteres.")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe el nombre."), StringLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Descripcion { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una categoría.")]
    public int CategoriaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una unidad de medida.")]
    public int UnidadMedidaId { get; set; }

    [Range(0, 9999999999, ErrorMessage = "El costo no puede ser negativo.")]
    public decimal PrecioCompra { get; set; }

    [Range(0, 9999999999, ErrorMessage = "El stock mínimo no puede ser negativo.")]
    public decimal StockMinimo { get; set; }

    /// <summary>A cuánto se vende en Ventas (vacío: no se vende).</summary>
    [Range(typeof(decimal), "1", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El precio de venta debe ser mayor que cero (o déjalo vacío si no se vende).")]
    public decimal? PrecioVenta { get; set; }

    [StringLength(30)]
    public string? Ubicacion { get; set; }

    public DateOnly? FechaVencimiento { get; set; }

    /// <summary>Quién lo vende, cómo y a qué precio (una fila por proveedor).</summary>
    public List<PresentacionProveedorDto> Proveedores { get; set; } = [];
}

/// <summary>Cómo vende un proveedor el insumo: en qué unidad, cuánto trae en la unidad de medida y a qué precio.</summary>
public class PresentacionProveedorDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige el proveedor.")]
    public int ProveedorId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Elige en qué unidad lo vende el proveedor.")]
    public int UnidadCompraId { get; set; }

    [Range(typeof(decimal), "0.0001", "99999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe cuánto trae (mayor que cero).")]
    public decimal FactorCompra { get; set; } = 1;

    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El precio no puede ser negativo.")]
    public decimal PrecioCompra { get; set; }
}

/// <summary>Al crear se puede indicar lo que ya hay en bodega; queda como entrada en el historial.</summary>
public class ProductoCrearDto : ProductoGuardarDto
{
    // Límites con formato invariante: en es-CO el separador decimal es la coma.
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "La cantidad en existencia no puede ser negativa.")]
    public decimal CantidadInicial { get; set; }
}

public class ProductoFiltro : PaginacionFiltro
{
    public string? Buscar { get; set; }
    public int? CategoriaId { get; set; }

    public string? Estado { get; set; }

    public bool Descendente { get; set; }
}

public record OpcionCatalogoDto(int Id, string Nombre);

/// <summary>Listas del formulario de insumo: categorías activas, unidades de medida (por abreviatura) y proveedores activos.</summary>
public record CatalogosInsumoDto(
    IReadOnlyList<OpcionCatalogoDto> Categorias,
    IReadOnlyList<OpcionCatalogoDto> Unidades,
    IReadOnlyList<OpcionCatalogoDto> Proveedores);
