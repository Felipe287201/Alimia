using System.Linq.Expressions;
using Alimia.Api.Models;

namespace Alimia.Api.Servicios.Productos;

public static class Proyecciones
{
    public static readonly Expression<Func<Producto, ProductoDto>> ProductoADto = p => new ProductoDto(
        p.Id,
        p.Codigo,
        p.Nombre,
        p.Descripcion,
        p.CategoriaId,
        p.Categoria!.Nombre,
        p.UnidadMedidaId,
        p.UnidadMedida!.Abreviatura,
        p.PrecioCompra,
        p.StockActual,
        p.StockMinimo,
        p.Ubicacion,
        p.UrlImagen,
        p.FechaVencimiento,
        ReglasInventario.CalcularEstado(p.StockActual, p.StockMinimo, p.FechaVencimiento),
        p.PrecioVenta);
}
