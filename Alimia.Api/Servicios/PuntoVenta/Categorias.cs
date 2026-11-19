using Alimia.Api.Data;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>La categoría escrita en el Punto de venta: si la empresa no la tiene, se crea (así no hace falta otra pantalla).</summary>
public static class Categorias
{
    public static async Task<int> IdAsync(AlimiaDbContext contexto, string nombre)
    {
        var limpio = nombre.Trim();
        var categoria = await contexto.Categorias.FirstOrDefaultAsync(c => c.Nombre == limpio);
        if (categoria is null) contexto.Categorias.Add(categoria = new Categoria { Nombre = limpio });
        categoria.Activo = true;
        await contexto.SaveChangesAsync();
        return categoria.Id;
    }
}
