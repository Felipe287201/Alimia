using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

public static class TiposMarcacion
{
    public const string Entrada = "Entrada";
    public const string Salida = "Salida";
}

/// <summary>Si la persona está en turno, lo siguiente que marca es la salida; si no, la entrada (con foto).</summary>
public record EstadoMarcacionDto(string Nombre, string Cargo, bool EnTurno, DateTime? FechaEntrada);

public record ResultadoMarcacionDto(string Nombre, string Tipo, DateTime Fecha);

/// <summary>Área del plano de Asistencia: la sede donde se dibuja y su escena (mostrador, cocina…).</summary>
public record AreaPlanoDto(string Nombre, string? Sede, string Escena);

public record AsistenciaHoyDto(
    int Id,
    int UsuarioId,
    string Nombre,
    string Cargo,
    string? Area,
    string? Sede,
    DateTime FechaEntrada,
    DateTime? FechaSalida,
    bool EnTurno,
    string MedioEntrada,
    bool TieneFoto);

public record PuntoMarcacionDto(int Id, string Nombre, bool Activo, DateTime FechaCreacion, string CreadoPor, bool EsEsteEquipo);

/// <summary>Lo consulta la tablet al abrir: si está autorizada y con qué nombre.</summary>
public record EstadoPuntoDto(bool Autorizado, string? Nombre);

public class CedulaDto
{
    [Required(ErrorMessage = "Escribe tu cédula.")]
    [RegularExpression(@"^[0-9]{5,20}$", ErrorMessage = "La cédula solo lleva números.")]
    public string Cedula { get; set; } = string.Empty;
}

/// <summary>Marcación desde la tablet: la foto solo se pide para la entrada.</summary>
public class MarcarEnTabletDto : CedulaDto
{
    public IFormFile? Foto { get; set; }
}

public class MarcarDesdeCelularDto
{
    public IFormFile? Foto { get; set; }
}

public class CrearPuntoMarcacionDto
{
    [Required(ErrorMessage = "Escribe un nombre para la tablet.")]
    [StringLength(60, ErrorMessage = "El nombre admite hasta 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;
}

public record FotoAsistenciaDto(byte[] Contenido, string TipoContenido);
