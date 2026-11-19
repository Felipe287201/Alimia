using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

/// <summary>Proveedor en la lista de Inventario › Proveedores, con cuántos insumos surte.</summary>
public record ProveedorDto(
    int Id,
    string Nit,
    string Nombre,
    string? NombreContacto,
    string? Telefono,
    string? CorreoElectronico,
    string? Direccion,
    int Insumos);

public class ProveedorGuardarDto
{
    [Required(ErrorMessage = "Escribe el NIT."), StringLength(20, ErrorMessage = "El NIT admite hasta 20 caracteres.")]
    public string Nit { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe el nombre."), StringLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "El contacto admite hasta 100 caracteres.")]
    public string? NombreContacto { get; set; }

    [StringLength(20, ErrorMessage = "El teléfono admite hasta 20 caracteres.")]
    public string? Telefono { get; set; }

    [EmailAddress(ErrorMessage = "El correo no es válido."), StringLength(120)]
    public string? CorreoElectronico { get; set; }

    [StringLength(150, ErrorMessage = "La dirección admite hasta 150 caracteres.")]
    public string? Direccion { get; set; }
}
