namespace Alimia.Api.Models;

/// <summary>Lugar de trabajo (Restaurante, Fábrica de arepas). Agrupa las áreas en el plano de Asistencia.</summary>
public class Sede : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}
