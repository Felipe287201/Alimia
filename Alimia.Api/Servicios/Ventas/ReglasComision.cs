using Alimia.Api.Models;

namespace Alimia.Api.Servicios.Ventas;

/// <summary>
/// Cómo se calcula la comisión del vendedor: fijo (por día trabajado o por quincena) + porcentaje − vales. El porcentaje
/// sale del tramo que alcanza la base de la quincena.
/// </summary>
public static class ReglasComision
{
    private const decimal Cien = 100m;

    /// <summary>Sin forma de pago, no gana fijo.</summary>
    public static decimal Fijo(FormaComisionDto? forma, int diasTrabajados) => forma switch
    {
        null => 0,
        { TipoFijo: TipoFijoComision.Dia } => forma.ValorFijo * diasTrabajados,
        _ => forma.ValorFijo
    };

    /// <summary>El porcentaje que le toca: el del tramo más alto que alcanza la base; si ninguno, el de la forma (desde $0).</summary>
    public static decimal PorcentajeAplicado(FormaComisionDto? forma, decimal baseComision) =>
        forma is null
            ? 0
            : forma.Tramos.Where(t => t.Desde <= baseComision).OrderByDescending(t => t.Desde)
                  .Select(t => (decimal?)t.Porcentaje).FirstOrDefault() ?? forma.Porcentaje;

    /// <summary>El porcentaje que le toca, sobre toda la base, al peso.</summary>
    public static decimal ValorPorcentaje(FormaComisionDto? forma, decimal baseComision) =>
        Math.Round(baseComision * PorcentajeAplicado(forma, baseComision) / Cien, 0, MidpointRounding.AwayFromZero);

    public static string Nombre(TipoFijoComision tipo) => tipo switch
    {
        TipoFijoComision.Dia => "por día trabajado",
        TipoFijoComision.Quincena => "por quincena",
        _ => tipo.ToString()
    };

    public static string Nombre(BaseComision baseComision) => baseComision switch
    {
        BaseComision.Vendido => "todo lo vendido",
        BaseComision.Cobrado => "lo cobrado",
        _ => baseComision.ToString()
    };

    /// <summary>La quincena en la que cae un día.</summary>
    public static (DateOnly Desde, DateOnly Hasta) QuincenaDe(DateOnly dia) =>
        ReglasVentas.Quincena(dia.Year, dia.Month, ReglasVentas.NumeroQuincena(dia));
}
