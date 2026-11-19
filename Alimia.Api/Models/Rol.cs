namespace Alimia.Api.Models;

public class Rol
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int NivelAcceso { get; set; }

    public List<Usuario> Usuarios { get; set; } = new();
    public List<RolModulo> Modulos { get; set; } = new();
}
