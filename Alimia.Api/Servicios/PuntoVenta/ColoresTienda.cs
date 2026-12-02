using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>El color escogido al crear o editar una prenda: tiene que ser uno de los que creó la tienda.</summary>
public static class ColoresTienda
{
    /// <summary>El nombre como lo guarda la tienda; vacío: sin color.</summary>
    public static async Task<string?> ValidarAsync(AlimiaDbContext contexto, string? color)
    {
        if (Colores.Limpiar(color) is not { } limpio) return null;
        return await contexto.ColoresPrenda.Where(c => c.Nombre == limpio).Select(c => c.Nombre).FirstOrDefaultAsync()
               ?? throw new ReglaNegocioException($"El color «{limpio}» no está en la lista. Créalo en Entrada › Colores.");
    }
}
