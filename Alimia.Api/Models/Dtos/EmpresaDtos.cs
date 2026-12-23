using System.ComponentModel.DataAnnotations;
using Alimia.Api.Models;

namespace Alimia.Api.Models.Dtos;

public record EmpresaDto(int Id, string Nombre, string? Nit, bool Activa, TipoSistema TipoSistema, DateTime FechaCreacion,
    DateOnly? MembresiaHasta);

/// <summary>Empresa para editar, con las opciones y las vistas del Punto de venta que tiene hoy.</summary>
public record EmpresaEdicionDto(int Id, string Nombre, string? Nit, TipoSistema TipoSistema, IReadOnlyList<string> Modulos,
    IReadOnlyList<string> Vistas, bool PermiteEliminarVentas, DateOnly? MembresiaHasta);

/// <summary>Hasta cuándo quedó pagada la empresa al renovarla.</summary>
public record MembresiaRenovadaDto(DateOnly Hasta);

/// <summary>Lo que se cambia de una empresa: datos, tipo de sistema y (si es completo) sus opciones del menú.</summary>
public class DatosEmpresaDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Nit { get; set; }

    [EnumDataType(typeof(TipoSistema), ErrorMessage = "Elige el tipo de sistema.")]
    public TipoSistema TipoSistema { get; set; } = TipoSistema.Completo;

    /// <summary>Solo para Sistema completo; en POS son fijas.</summary>
    public List<string> Modulos { get; set; } = [];

    /// <summary>Qué vistas tiene su Punto de venta (Vender siempre va). Sin Punto de venta no se usan.</summary>
    public List<string> Vistas { get; set; } = [];

    /// <summary>Su administrador puede eliminar ventas del Punto de venta registradas por error.</summary>
    public bool PermiteEliminarVentas { get; set; }

    /// <summary>Último día pagado de su membresía. Vacío = no vence.</summary>
    public DateOnly? MembresiaHasta { get; set; }
}

/// <summary>Empresa nueva y su primer Administrador, que luego crea a los demás usuarios.</summary>
public class CrearEmpresaDto : DatosEmpresaDto
{
    /// <summary>Con qué categorías arranca (después las maneja la tienda).</summary>
    [EnumDataType(typeof(TipoNegocio), ErrorMessage = "Elige el tipo de negocio.")]
    public TipoNegocio TipoNegocio { get; set; } = TipoNegocio.Otro;

    [Required(ErrorMessage = "Escribe la cédula del administrador."), StringLength(20),
     RegularExpression(@"^[0-9]{5,20}$", ErrorMessage = "La cédula solo lleva números.")]
    public string CedulaAdministrador { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe los nombres del administrador."), StringLength(80)]
    public string NombresAdministrador { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe los apellidos del administrador."), StringLength(80)]
    public string ApellidosAdministrador { get; set; } = string.Empty;

    [StringLength(20)]
    public string? TelefonoAdministrador { get; set; }
}

/// <summary>La contraseña temporal del administrador se muestra una sola vez para entregarla en persona.</summary>
public record EmpresaCreadaDto(int EmpresaId, string Cedula, string ClaveTemporal);
