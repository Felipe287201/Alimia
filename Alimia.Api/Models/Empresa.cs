namespace Alimia.Api.Models;

/// <summary>
/// Pos: solo lo del mostrador (<see cref="ModulosSistema.SistemaPos"/>). Completo: las opciones del menú que se escojan.
/// En los dos se escogen las vistas del Punto de venta (<see cref="VistasPuntoVenta"/>).
/// </summary>
public enum TipoSistema { Pos, Completo }

/// <summary>A qué se dedica la empresa: decide con qué categorías arranca (luego las maneja ella misma).</summary>
public enum TipoNegocio { Ropa, Alimentos, Otro }

/// <summary>Empresa cliente. Todos sus datos llevan su EmpresaId y nadie de otra empresa los ve (ver multi_empresa.sql).</summary>
public class Empresa
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Nit { get; set; }
    /// <summary>Suspendida: nadie de la empresa puede entrar y sus sesiones se cierran.</summary>
    public bool Activa { get; set; } = true;
    public TipoSistema TipoSistema { get; set; } = TipoSistema.Completo;
    /// <summary>Si su administrador puede eliminar ventas del Punto de venta. Lo activa el Desarrollador.</summary>
    public bool PermiteEliminarVentas { get; set; }
    public DateTime FechaCreacion { get; set; }
    /// <summary>Último día pagado de la membresía (ver Servicios/Empresas/Membresia.cs). Vacío = no vence.</summary>
    public DateOnly? MembresiaHasta { get; set; }
}

/// <summary>
/// De qué empresa es cada cédula (vacía = cuenta global del Desarrollador): el ingreso la lee antes de saber la empresa.
/// Una cédula tiene una sola cuenta en todo Alimia. La llena sola la base (TR_Usuarios_CedulasIngreso); la app solo la lee.
/// </summary>
public class CedulaIngreso
{
    public string Cedula { get; set; } = string.Empty;
    public int UsuarioId { get; set; }
    public int? EmpresaId { get; set; }
}

/// <summary>
/// Una opción del menú o una vista del Punto de venta que tiene la empresa (la decide el Desarrollador). Es de la configuración de las empresas, como
/// Empresa: no se filtra por la sesión; quien la lee dice de qué empresa.
/// </summary>
public class EmpresaModulo
{
    public int EmpresaId { get; set; }
    public string Modulo { get; set; } = string.Empty;
}

/// <summary>Fila de una empresa: la app la filtra y la marca sola con la empresa de la sesión.</summary>
public interface IDeEmpresa
{
    int EmpresaId { get; set; }
}

/// <summary>Fila de una empresa o global (vacía): el Desarrollador y la auditoría de ingresos sin empresa.</summary>
public interface IEmpresaOpcional
{
    int? EmpresaId { get; set; }
}
