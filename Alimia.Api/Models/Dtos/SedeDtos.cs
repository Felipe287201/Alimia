using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

/// <summary>Una sede con sus áreas activas. Id vacío: las áreas que aún no tienen sede.</summary>
public record SedeConAreasDto(int? Id, string Nombre, IReadOnlyList<AreaSedeDto> Areas);

/// <summary>Un área: su sede, cómo se dibuja en el plano y cuántas personas activas trabajan ahí.</summary>
public record AreaSedeDto(int Id, string Nombre, int? SedeId, string Escena, int Personas);

public record SedeDto(int Id, string Nombre);

public class SedeGuardarDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(60, ErrorMessage = "El nombre admite hasta 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;
}

public class AreaGuardarDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(60, ErrorMessage = "El nombre admite hasta 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Elige la sede.")]
    public int SedeId { get; set; }

    [Required(ErrorMessage = "Elige cómo se dibuja.")]
    public string Escena { get; set; } = EscenasArea.Generica;
}

/// <summary>Un cargo con cuántas personas activas lo tienen.</summary>
public record CargoDto(int Id, string Nombre, string? Descripcion, int Personas);

public class CargoGuardarDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(60, ErrorMessage = "El nombre admite hasta 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "La descripción admite hasta 200 caracteres.")]
    public string? Descripcion { get; set; }
}
