using Alimia.Api.Models;

namespace Alimia.Api.Servicios.Ventas;

/// <summary>Reglas de la planilla de ruta que no dependen de la base: los cargues y lo que lleva el vendedor.</summary>
public static class ReglasPlanillaRuta
{
    /// <summary>Cargues por día; deben coincidir con las columnas Cargue1..3 y CK_PlanillasRuta_Cargues.</summary>
    public const int CarguesPorDia = 3;

    public static IReadOnlyList<decimal> Cargues(PlanillaRutaReferencia linea) => [linea.Cargue1, linea.Cargue2, linea.Cargue3];

    /// <summary>Lo que llevó: lo que le quedó ayer más los cargues.</summary>
    public static decimal Disponible(PlanillaRutaReferencia linea) => linea.Ayer + Cargues(linea).Sum();

    /// <summary>Lo que se cobra en la planilla: lo que llevó menos lo que volvió, se cambió, quedó o se vendió a clientes.</summary>
    public static decimal Vendido(PlanillaRutaReferencia linea) =>
        Disponible(linea) - linea.Devoluciones - linea.Cambios - linea.Queda - linea.VendidoClientes;

    public static decimal ValorDomicilios(int cantidad, decimal valorCadaUno) => cantidad * valorCadaUno;

    /// <summary>Total de la planilla: lo vendido a su precio, más domicilios y menos descuentos.</summary>
    public static decimal Total(decimal productos, int domicilios, decimal valorDomicilio, decimal descuentos) =>
        productos + ValorDomicilios(domicilios, valorDomicilio) - descuentos;

    public static void SumarCargue(PlanillaRutaReferencia linea, int numero, decimal cantidad)
    {
        switch (numero)
        {
            case 1: linea.Cargue1 += cantidad; break;
            case 2: linea.Cargue2 += cantidad; break;
            case 3: linea.Cargue3 += cantidad; break;
            default: throw new ArgumentOutOfRangeException(nameof(numero), numero, "Cargue fuera de rango.");
        }
    }
}
