namespace Alimia.Api.Models;

public class Cargo : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int? RolSugeridoId { get; set; }
    public bool Activo { get; set; } = true;

    public Rol? RolSugerido { get; set; }
    public List<Usuario> Usuarios { get; set; } = new();
}
