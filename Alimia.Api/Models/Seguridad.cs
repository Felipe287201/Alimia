namespace Alimia.Api.Models;

public class UsuarioPasskey
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public byte[] CredencialId { get; set; } = Array.Empty<byte>();
    public byte[] ClavePublica { get; set; } = Array.Empty<byte>();
    public long Contador { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaUltimoUso { get; set; }

    public Usuario? Usuario { get; set; }
}

public class AuditoriaAcceso : IEmpresaOpcional
{
    public int? EmpresaId { get; set; }
    public long Id { get; set; }
    public int? UsuarioId { get; set; }
    public string? Cedula { get; set; }
    public string Evento { get; set; } = string.Empty;
    public bool Exito { get; set; }
    public string? Ip { get; set; }
    public string? Navegador { get; set; }
    public string? Detalle { get; set; }
    public DateTime Fecha { get; set; }
}

public static class EstadosSolicitud
{
    public const string Pendiente = "Pendiente";
    public const string Aprobada = "Aprobada";
    public const string Rechazada = "Rechazada";
}

/// <summary>Qué pide el usuario: reiniciar sus métodos (perdió el celular) o una contraseña nueva (la olvidó).</summary>
public static class TiposSolicitud
{
    public const string Metodos = "Metodos";
    public const string Clave = "Clave";
}

public class SolicitudReinicioAuth : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Tipo { get; set; } = TiposSolicitud.Metodos;
    public string Telefono { get; set; } = string.Empty;
    public string? Mensaje { get; set; }
    public string? Ip { get; set; }
    public string? Navegador { get; set; }
    public string Estado { get; set; } = EstadosSolicitud.Pendiente;
    public DateTime FechaSolicitud { get; set; }
    public int? ResueltaPorId { get; set; }
    public DateTime? FechaResolucion { get; set; }
    public string? NotaResolucion { get; set; }

    public Usuario? Usuario { get; set; }
    public Usuario? ResueltaPor { get; set; }
}

public class Notificacion
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public bool Leida { get; set; }
    public DateTime Fecha { get; set; }
}

public class ConfiguracionSistema
{
    public string Clave { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
}
