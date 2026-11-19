namespace Alimia.Api.Servicios.Clientes;

/// <summary>Cuánto paga un cliente por una referencia: el precio especial de su lista o el precio base menos el descuento.</summary>
public static class ReglasPrecios
{
    private const decimal Porciento = 100;

    /// <summary>Se redondea al peso (los precios se cobran en pesos enteros).</summary>
    public static decimal Precio(decimal precioBase, decimal descuento, decimal? precioEspecial) =>
        precioEspecial ?? Math.Round(precioBase * (1 - descuento / Porciento), 0, MidpointRounding.AwayFromZero);
}
