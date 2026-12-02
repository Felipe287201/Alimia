namespace Alimia.Api.Models;

/// <summary>
/// Color de las prendas del Punto de venta: cada tienda crea los suyos (nombre y tono) y las prendas los escogen de esa
/// lista. Se guarda igual para todas.
/// </summary>
public static class Colores
{
    public const int Maximo = 30;

    /// <summary>El tono como lo da el selector de color del navegador: #rrggbb.</summary>
    public const string PatronTono = "^#[0-9a-fA-F]{6}$";

    /// <summary>La paleta que se ofrece al crear un color (se escoge con un toque; «Otro» abre el selector del navegador).</summary>
    public static readonly (string Nombre, string Tono)[] Sugeridos =
    [
        ("Blanco", "#ffffff"), ("Negro", "#111111"), ("Gris", "#8a8f96"), ("Beige", "#e3d3b4"), ("Café", "#6b4226"),
        ("Rojo", "#d32f2f"), ("Vino", "#7b1e32"), ("Rosado", "#f4a6c0"), ("Naranja", "#f07f1e"), ("Amarillo", "#f5d000"),
        ("Verde", "#2e9e4f"), ("Azul", "#1f5fbf"), ("Azul marino", "#1b2a4a"), ("Morado", "#6c3a9c")
    ];

    /// <summary>Sin espacios de más y con la primera en mayúscula («azul » y «AZUL» son «Azul»); vacío: sin color.</summary>
    public static string? Limpiar(string? color)
    {
        if (string.IsNullOrWhiteSpace(color)) return null;
        var limpio = color.Trim().ToLowerInvariant();
        return char.ToUpperInvariant(limpio[0]) + limpio[1..];
    }
}
