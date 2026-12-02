using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

public record SolicitudReinicioVistaDto(
    int Id,
    string Tipo,
    int UsuarioId,
    string Usuario,
    string Cedula,
    string Telefono,
    string? Mensaje,
    string? Ip,
    string? Navegador,
    string Estado,
    DateTime FechaSolicitud,
    string? ResueltaPor,
    DateTime? FechaResolucion,
    string? NotaResolucion);

public class ResolverSolicitudDto
{
    public bool IdentidadVerificada { get; set; }

    [StringLength(500)]
    public string? Nota { get; set; }
}

public record UsuarioSeguridadDto(
    int Id,
    FormaIngreso Ingreso,
    string Cedula,
    string Nombre,
    string Rol,
    string? Correo,
    bool Activo,
    bool DobleFactorActivo,
    int CantidadPasskeys,
    bool DebeCambiarClave,
    DateTime? BloqueadoHasta,
    DateTime? FechaUltimoAcceso,
    bool Gestionable);

/// <summary>Datos que se piden al crear y al editar un usuario.</summary>
public class DatosUsuarioDto
{
    public FormaIngreso Ingreso { get; set; } = FormaIngreso.Cedula;

    /// <summary>La cédula (de 5 a 20 números) o, en la cuenta de un local, su código (de 3 a 20 números).</summary>
    [Required, StringLength(20), RegularExpression(@"^[0-9]{3,20}$", ErrorMessage = "La cédula o el código solo llevan números.")]
    public string Cedula { get; set; } = string.Empty;

    /// <summary>En la cuenta de un local, el nombre del local.</summary>
    [Required, StringLength(80)]
    public string Nombres { get; set; } = string.Empty;

    /// <summary>Obligatorios para las personas; la cuenta de un local no lleva.</summary>
    [StringLength(80)]
    public string? Apellidos { get; set; }

    /// <summary>Obligatorio para las personas; la cuenta de un local no lleva.</summary>
    public int? CargoId { get; set; }

    /// <summary>Quien no entra (Ninguno) no lleva: se le pone el perfil más bajo.</summary>
    public int? RolId { get; set; }

    /// <summary>Obligatoria para quien marca asistencia; Administrador y Desarrollador no tienen.</summary>
    public int? AreaTrabajoId { get; set; }

    /// <summary>Puede registrar compras directas en Registro (Administrador y Desarrollador siempre pueden).</summary>
    public bool PuedeComprar { get; set; }

    /// <summary>Ve la pestaña Inventario del Punto de venta (Administrador y Desarrollador siempre).</summary>
    public bool PuedeVerInventario { get; set; }

    /// <summary>Entra con app autenticadora (Administrador y Desarrollador siempre).</summary>
    public bool UsaDobleFactor { get; set; }

    [StringLength(20)]
    public string? Telefono { get; set; }

    [StringLength(120), EmailAddress(ErrorMessage = "Correo no válido.")]
    public string? CorreoElectronico { get; set; }
}

public class CrearUsuarioDto : DatosUsuarioDto
{
    public DateOnly FechaIngreso { get; set; } = DateOnly.FromDateTime(DateTime.Today);
}

/// <summary>Rol que se puede asignar; el nivel le dice al formulario si pide área de trabajo.</summary>
public record RolOpcionDto(int Id, string Nombre, int NivelAcceso);

/// <summary>
/// Lo que el formulario de usuario pide según las opciones de la empresa: el área de trabajo solo sirve en Asistencia y
/// el permiso de compras, en Registro (un Sistema POS no tiene ninguna de las dos); el de ver el inventario y la cuenta
/// del local, en Punto de venta. El doble factor, solo si está encendido en Configuraciones generales.
/// </summary>
public record CamposUsuarioDto(bool PideArea, bool PermiteCompras, bool TienePuntoVenta, bool PideDobleFactor);

public record UsuarioEdicionDto(int Id, FormaIngreso Ingreso, string Cedula, string Nombres, string Apellidos, int? CargoId, int RolId,
    int? AreaTrabajoId, string? Telefono, string? CorreoElectronico, bool PuedeComprar, bool PuedeVerInventario, bool UsaDobleFactor);

/// <summary>Contraseña temporal para entregar en persona; <paramref name="Cedula"/> es el código si es la cuenta de un local.</summary>
public record ClaveTemporalDto(int UsuarioId, string Cedula, string ClaveTemporal, FormaIngreso Ingreso);

public class CambiarActivoDto
{
    public bool Activo { get; set; }
}

public record OpcionDto(int Id, string Nombre);

public record ParametroDto(string Clave, string Valor, string Categoria, string? Descripcion);

public class ActualizarParametroDto
{
    [Required, StringLength(200)]
    public string Valor { get; set; } = string.Empty;
}

public record EventoAuditoriaDto(long Id, DateTime Fecha, string Evento, bool Exito, string? Cedula, string? Usuario, string? Ip, string? Navegador, string? Detalle);

public record ModuloAccesoDto(string Clave, string Nombre, string Descripcion);

public record PerfilAccesosDto(int RolId, string Nombre, IReadOnlyList<string> Modulos);

/// <summary>Opciones del menú que se pueden dar y lo que tiene hoy cada perfil (roles por debajo de Administrador).</summary>
public record AccesosPerfilesDto(IReadOnlyList<ModuloAccesoDto> Modulos, IReadOnlyList<PerfilAccesosDto> Perfiles);

public class GuardarAccesosPerfilDto
{
    public List<string> Modulos { get; set; } = new();
}
