namespace Alimia.Api.Models;

/// <summary>
/// Cómo entra a Alimia. Cedula: una persona, con su cédula. CodigoLocal: la cuenta de un local del Punto de venta, que
/// usan los empleados; entra con el código del local (va en <see cref="Usuario.Cedula"/>). Ninguno: solo queda
/// registrado (sale en «¿Quién vendió?») y no entra.
/// </summary>
public enum FormaIngreso { Cedula, CodigoLocal, Ninguno }

public class Usuario : IEmpresaOpcional
{
    public int? EmpresaId { get; set; }
    public int Id { get; set; }
    /// <summary>La cédula, o el código del local si es una cuenta de local. Única en todo Alimia (CedulasIngreso).</summary>
    public string Cedula { get; set; } = string.Empty;
    public FormaIngreso Ingreso { get; set; } = FormaIngreso.Cedula;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    /// <summary>Vacío en el Desarrollador: es global y los cargos son de cada empresa.</summary>
    public int? CargoId { get; set; }
    public int RolId { get; set; }
    public int? AreaTrabajoId { get; set; }
    /// <summary>Puede registrar compras directas (sin pedido) con lo que pagó. Administrador y Desarrollador siempre pueden.</summary>
    public bool PuedeComprar { get; set; }
    /// <summary>Ve la pestaña Inventario del Punto de venta (costos y existencias). Administrador y Desarrollador siempre.</summary>
    public bool PuedeVerInventario { get; set; }
    /// <summary>Entra con app autenticadora (si el doble factor está encendido). Administrador y Desarrollador siempre.</summary>
    public bool UsaDobleFactor { get; set; }
    public string? Telefono { get; set; }
    public string? CorreoElectronico { get; set; }
    public string ClaveHash { get; set; } = string.Empty;
    public DateOnly FechaIngreso { get; set; }
    public DateTime? FechaUltimoAcceso { get; set; }
    public DateTime FechaCreacion { get; set; }
    public bool Activo { get; set; } = true;

    public bool DebeCambiarClave { get; set; } = true;
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHasta { get; set; }
    public Guid SelloSeguridad { get; set; } = Guid.NewGuid();
    public string? TotpSecreto { get; set; }
    public bool TotpActivo { get; set; }
    public long? TotpUltimoPaso { get; set; }
    public string? PasskeyAviso { get; set; }
    public DateTime? PasskeyAvisoHasta { get; set; }

    public Cargo? Cargo { get; set; }
    public Rol? Rol { get; set; }
    public AreaTrabajo? AreaTrabajo { get; set; }
    public List<UsuarioPasskey> Passkeys { get; set; } = new();

    public string NombreCompleto => $"{Nombres} {Apellidos}".Trim();

    public bool TieneAcceso(int nivelRequerido) => (Rol?.NivelAcceso ?? 0) >= nivelRequerido;
}
