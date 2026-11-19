using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

/// <summary>Cliente en la lista de Clientes, con el nombre de su lista de precios (null: precio base).</summary>
public record ClienteDto(
    int Id,
    string Nombre,
    string? Documento,
    string? NombreContacto,
    string? Telefono,
    string? Direccion,
    int? ListaPrecioId,
    string? ListaPrecio);

public class ClienteGuardarDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "El NIT o cédula admite hasta 20 caracteres.")]
    public string? Documento { get; set; }

    [StringLength(100, ErrorMessage = "El contacto admite hasta 100 caracteres.")]
    public string? NombreContacto { get; set; }

    [StringLength(20, ErrorMessage = "El teléfono admite hasta 20 caracteres.")]
    public string? Telefono { get; set; }

    [StringLength(150, ErrorMessage = "La dirección admite hasta 150 caracteres.")]
    public string? Direccion { get; set; }

    /// <summary>Vacío: paga el precio base.</summary>
    public int? ListaPrecioId { get; set; }
}

/// <summary>Lista de precios en la pestaña Listas de precios: cuántos precios especiales tiene y cuántos clientes la usan.</summary>
public record ListaPrecioDto(int Id, string Nombre, decimal Descuento, int Especiales, int Clientes);

/// <summary>Una lista con todas las referencias activas: su precio base, el especial (si tiene) y el que queda.</summary>
public record ListaPrecioDetalleDto(int? Id, string Nombre, decimal Descuento, IReadOnlyList<PrecioReferenciaDto> Precios);

public record PrecioReferenciaDto(int ReferenciaId, string Codigo, string Nombre, decimal PrecioBase, decimal? PrecioEspecial, decimal Precio);

public class ListaPrecioGuardarDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(80, ErrorMessage = "El nombre admite hasta 80 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    // Límites con formato invariante: en es-CO el separador decimal es la coma.
    [Range(typeof(decimal), "0", "99.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El descuento va de 0 a 99,99 %.")]
    public decimal Descuento { get; set; }

    public List<PrecioEspecialDto> Especiales { get; set; } = [];
}

public class PrecioEspecialDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige la referencia.")]
    public int ReferenciaId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El precio especial debe ser mayor que cero (o déjalo vacío).")]
    public decimal Precio { get; set; }
}
