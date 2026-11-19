namespace Alimia.Api.Models;

public class UnidadMedida
{
    public int Id { get; set; }
    public string Abreviatura { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;

    public List<Producto> Productos { get; set; } = new();
}
