using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

public class CambiarClaveDto
{
    [Required(ErrorMessage = "Escribe tu contraseña actual."), StringLength(128)]
    public string ClaveActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe la nueva contraseña."), StringLength(128)]
    public string ClaveNueva { get; set; } = string.Empty;
}

public record SesionDto(
    int Id,
    string Nombre,
    string Rol,
    int NivelAcceso,
    bool DebeCambiarClave,
    bool DobleFactorActivo,
    bool PasskeysHabilitado,
    int CantidadPasskeys,
    bool MostrarAvisoPasskey,
    int NotificacionesSinLeer,
    int SolicitudesPendientes,
    int MinutosInactividad,
    IReadOnlyList<string> Modulos,
    string? Empresa,
    DateOnly? MembresiaHasta);

public record PasskeyDto(int Id, string Nombre, DateTime FechaCreacion, DateTime? FechaUltimoUso);

public record OpcionesRegistroPasskeyDto(
    string Reto,
    string RpId,
    string RpNombre,
    string UsuarioId,
    string UsuarioNombre,
    string UsuarioNombreVisible,
    IReadOnlyList<string> Excluir,
    int TiempoLimite);

public class RegistroPasskeyDto
{
    [Required(ErrorMessage = "Ponle un nombre a la passkey."), StringLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [Required] public string Id { get; set; } = string.Empty;
    [Required] public string ClientDataJson { get; set; } = string.Empty;
    [Required] public string AttestationObject { get; set; } = string.Empty;
}

public class AvisoPasskeyDto
{
    [Required, RegularExpression("^(MasTarde|NoMostrar)$")]
    public string Accion { get; set; } = string.Empty;
}

public record NotificacionDto(int Id, string Titulo, string Mensaje, bool Leida, DateTime Fecha);
