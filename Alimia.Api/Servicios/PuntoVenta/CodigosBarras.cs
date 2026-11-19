using Alimia.Api.Data;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>Reparte los EAN-13 internos de la empresa en orden, sin repetir (también varios a la vez).</summary>
public static class CodigosBarras
{
    public static async Task<string?> MayorAsync(AlimiaDbContext contexto) =>
        await contexto.Productos.Where(p => p.CodigoBarras != null && p.CodigoBarras.StartsWith(Ean13.Prefijo)).MaxAsync(p => p.CodigoBarras);

    /// <summary>Da su código a las que no lo tienen; quien llama guarda.</summary>
    public static async Task AsignarAsync(AlimiaDbContext contexto, IEnumerable<Producto> productos)
    {
        string? mayor = null;
        var primera = true;
        foreach (var producto in productos.Where(p => p.CodigoBarras is null))
        {
            if (primera) { mayor = await MayorAsync(contexto); primera = false; }
            producto.CodigoBarras = mayor = Ean13.Siguiente(mayor);
        }
    }
}
