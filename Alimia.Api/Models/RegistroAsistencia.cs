namespace Alimia.Api.Models;

/// <summary>Desde dónde marcó la persona.</summary>
public static class MediosMarcacion
{
    public const string Tablet = "Tablet";
    public const string Celular = "Celular";
}

/// <summary>Un turno: entrada y, cuando la marca, salida. Se conserva siempre; la foto no.</summary>
public class RegistroAsistencia : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public DateTime FechaEntrada { get; set; }
    public DateTime? FechaSalida { get; set; }
    public string MedioEntrada { get; set; } = string.Empty;
    public string? MedioSalida { get; set; }
    public int? PuntoMarcacionId { get; set; }

    public Usuario? Usuario { get; set; }
    public FotoAsistencia? Foto { get; set; }
}

/// <summary>Foto de la entrada; solo existe mientras el turno está abierto.</summary>
public class FotoAsistencia : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int RegistroAsistenciaId { get; set; }
    public byte[] Imagen { get; set; } = [];
    public string TipoContenido { get; set; } = string.Empty;
}

/// <summary>Tablet autorizada por un administrador para marcar con la cédula.</summary>
public class PuntoMarcacion : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public int CreadoPorId { get; set; }
    public DateTime FechaCreacion { get; set; }

    public Usuario? CreadoPor { get; set; }
}
