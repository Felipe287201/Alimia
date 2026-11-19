using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Ventas;

/// <summary>
/// Una lista de precios lista para cobrar (venta a un cliente o planilla de ruta): su descuento y sus precios especiales.
/// Sin lista se cobra el precio base.
/// </summary>
public sealed record PreciosLista(string Nombre, decimal Descuento, IReadOnlyDictionary<int, decimal> Especiales)
{
    public const string PrecioBase = "Precio base";

    /// <summary>La lista activa de la consulta (null si no hay o está desactivada).</summary>
    public static async Task<PreciosLista?> CargarAsync(IQueryable<ListaPrecio> listas, CancellationToken cancelacion)
    {
        var lista = await listas.AsNoTracking().Where(l => l.Activo)
            .Select(l => new { l.Nombre, l.Descuento, Especiales = l.Especiales.Select(e => new { e.ReferenciaId, e.Precio }).ToList() })
            .FirstOrDefaultAsync(cancelacion);
        return lista is null ? null
            : new PreciosLista(lista.Nombre, lista.Descuento, lista.Especiales.ToDictionary(e => e.ReferenciaId, e => e.Precio));
    }

    public static string NombreDe(PreciosLista? lista) => lista?.Nombre ?? PrecioBase;

    public static decimal Precio(PreciosLista? lista, int referenciaId, decimal precioBase) =>
        lista is null ? precioBase
            : ReglasPrecios.Precio(precioBase, lista.Descuento, lista.Especiales.TryGetValue(referenciaId, out var especial) ? especial : null);
}
