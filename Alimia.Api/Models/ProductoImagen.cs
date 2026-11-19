namespace Alimia.Api.Models;

/// <summary>Foto del insumo, subida desde el equipo. Va en su propia tabla para no cargarla con cada consulta de productos.</summary>
public class ProductoImagen : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int ProductoId { get; set; }
    public byte[] Imagen { get; set; } = [];
    public string TipoContenido { get; set; } = string.Empty;
    public DateTime FechaActualizacion { get; set; }

    public Producto? Producto { get; set; }
}
