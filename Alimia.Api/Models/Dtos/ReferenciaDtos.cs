using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

/// <summary>Referencia en la lista de Inventario › Referencias: su costo de hoy por unidad y cuántos insumos lleva.</summary>
public record ReferenciaDto(int Id, string Codigo, string Nombre, decimal PrecioVenta, decimal CostoUnitario, int Insumos)
{
    private const int Porciento = 100;

    public decimal Ganancia => PrecioVenta - CostoUnitario;
    /// <summary>Ganancia como porcentaje del precio (0 si no tiene precio).</summary>
    public int MargenPorcentaje => PrecioVenta == 0 ? 0 : (int)Math.Round(Ganancia / PrecioVenta * Porciento);
}

public class ReferenciaGuardarDto
{
    [Required(ErrorMessage = "Escribe el código."), StringLength(20, ErrorMessage = "El código admite hasta 20 caracteres.")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe el nombre."), StringLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Descripcion { get; set; }

    // Límites con formato invariante: en es-CO el separador decimal es la coma.
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El precio de venta no puede ser negativo.")]
    public decimal PrecioVenta { get; set; }

    [Range(typeof(decimal), "0.01", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El peso debe ser mayor que cero (o déjalo vacío).")]
    public decimal? PesoGramos { get; set; }

    [Range(typeof(decimal), "0.01", "9999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe cuántas unidades rinde la receta (mayor que cero).")]
    public decimal Rendimiento { get; set; } = 1;

    public List<LineaRecetaDto> Receta { get; set; } = [];
}

/// <summary>Un insumo de la receta y cuánto lleva todo el lote, en la unidad de medida del insumo.</summary>
public class LineaRecetaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige el insumo.")]
    public int ProductoId { get; set; }

    [Range(typeof(decimal), "0.0001", "99999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe cuánto lleva (mayor que cero).")]
    public decimal Cantidad { get; set; }
}

/// <summary>Insumo para elegir en la receta: su unidad y su costo de hoy (para calcular el costo mientras se escribe).</summary>
public record InsumoRecetaDto(int Id, string Nombre, string UnidadMedida, decimal Costo);
