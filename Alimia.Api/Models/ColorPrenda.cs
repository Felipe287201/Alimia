namespace Alimia.Api.Models;

/// <summary>Un color de la tienda (Punto de venta): su nombre, que guardan las prendas, y el tono con que se pinta.</summary>
public class ColorPrenda : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>#rrggbb en minúscula.</summary>
    public string Tono { get; set; } = string.Empty;
}
