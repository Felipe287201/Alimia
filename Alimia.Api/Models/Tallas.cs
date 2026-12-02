namespace Alimia.Api.Models;

/// <summary>Talla de las prendas del Punto de venta: se escribe libre (S, M, 32…) y se guarda igual para todas.</summary>
public static class Tallas
{
    public const int Maxima = 20;

    /// <summary>Sin espacios de más y en mayúscula («m » y «M» son la misma); vacía: sin talla.</summary>
    public static string? Limpiar(string? talla) =>
        string.IsNullOrWhiteSpace(talla) ? null : talla.Trim().ToUpperInvariant();

    /// <summary>El nombre como se muestra al vender, en el resumen y en la etiqueta: «Camisa Oxford · Azul · Talla M».</summary>
    public static string ConNombre(string nombre, string? talla, string? color) =>
        string.Join(" · ", new[] { nombre, color, talla is null ? null : $"Talla {talla}" }.Where(parte => parte is not null));
}
