namespace Alimia.Api.Models;

/// <summary>
/// Sección de la prenda del Punto de venta: cada una tiene su meta de venta para las comisiones de los vendedores.
/// Vacía en los insumos.
/// </summary>
public enum SeccionPrenda { Ventas, Promociones }

public static class SeccionesPrenda
{
    /// <summary>Como se lee en pantalla: «Venta local» o «Venta promoción».</summary>
    public static string Nombre(SeccionPrenda seccion) => seccion switch
    {
        SeccionPrenda.Promociones => "Venta promoción",
        _ => "Venta local"
    };
}
