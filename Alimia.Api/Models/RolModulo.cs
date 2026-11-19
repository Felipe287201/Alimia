namespace Alimia.Api.Models;

/// <summary>Una opción del menú que ve y usa un rol por debajo de Administrador.</summary>
public class RolModulo : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int RolId { get; set; }
    public string Modulo { get; set; } = string.Empty;

    public Rol? Rol { get; set; }
}
