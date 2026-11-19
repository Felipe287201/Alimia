namespace Alimia.Api.Models;

public class Categoria : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;

    public List<Producto> Productos { get; set; } = new();
}
