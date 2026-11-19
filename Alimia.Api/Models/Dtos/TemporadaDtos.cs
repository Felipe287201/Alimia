using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

/// <summary>Temporada que se muestra hoy en el login. Version cambia al reemplazar la imagen (evita la caché vieja).</summary>
public record TemporadaActualDto(int Id, string Nombre, long Version);

public record TemporadaDto(
    int Id,
    string Nombre,
    int MesInicio,
    int DiaInicio,
    int MesFin,
    int DiaFin,
    bool Activa,
    bool VigenteHoy,
    long Version);

/// <summary>Datos del formulario de temporada. La imagen es obligatoria al crear y opcional al editar.</summary>
public class GuardarTemporadaDto
{
    [Required(ErrorMessage = "Escribe el nombre de la temporada.")]
    [StringLength(60, ErrorMessage = "El nombre admite hasta 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Range(1, 12, ErrorMessage = "Mes de inicio no válido.")]
    public int MesInicio { get; set; }

    [Range(1, 31, ErrorMessage = "Día de inicio no válido.")]
    public int DiaInicio { get; set; }

    [Range(1, 12, ErrorMessage = "Mes de fin no válido.")]
    public int MesFin { get; set; }

    [Range(1, 31, ErrorMessage = "Día de fin no válido.")]
    public int DiaFin { get; set; }

    public bool Activa { get; set; } = true;

    public IFormFile? Imagen { get; set; }
}

public record ImagenTemporadaDto(byte[] Contenido, string TipoContenido);
