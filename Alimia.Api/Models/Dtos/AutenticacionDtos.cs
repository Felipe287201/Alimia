using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

public static class PasosIngreso
{
    public const string Verificar = "verificar";
    public const string Configurar = "configurar";
    public const string Listo = "listo";
}

public class IngresoDto
{
    [Required(ErrorMessage = "Escribe la cédula."), StringLength(20)]
    public string Cedula { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe la contraseña."), StringLength(128)]
    public string Clave { get; set; } = string.Empty;
}

public record RespuestaIngreso(string Paso, bool PasskeyDisponible = false, bool DebeCambiarClave = false, bool OfrecerPasskey = false);

public record ConfiguracionTotpDto(string ImagenQr, string ClaveManual);

public record OpcionesPasskeyIngresoDto(string Reto, string RpId, IReadOnlyList<string> Credenciales, int TiempoLimite);

public class AsercionPasskeyDto
{
    [Required] public string Id { get; set; } = string.Empty;
    [Required] public string ClientDataJson { get; set; } = string.Empty;
    [Required] public string AuthenticatorData { get; set; } = string.Empty;
    [Required] public string Signature { get; set; } = string.Empty;
}

public class SolicitudReinicioDto
{
    [Required(ErrorMessage = "Escribe un teléfono de contacto."), StringLength(20), RegularExpression(@"^[0-9 +()-]{7,20}$", ErrorMessage = "Teléfono no válido.")]
    public string Telefono { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Mensaje { get; set; }
}

/// <summary>«Olvidé mi contraseña»: el usuario deja su cédula y un teléfono; un administrador lo llama y aprueba.</summary>
public class SolicitudClaveDto
{
    [Required(ErrorMessage = "Escribe tu cédula."), StringLength(20)]
    public string Cedula { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe un teléfono de contacto."), StringLength(20), RegularExpression(@"^[0-9 +()-]{7,20}$", ErrorMessage = "Teléfono no válido.")]
    public string Telefono { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Mensaje { get; set; }
}
