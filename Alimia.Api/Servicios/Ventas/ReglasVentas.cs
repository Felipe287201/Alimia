using Alimia.Api.Models;
using Alimia.Api.Views.Ayudantes;

namespace Alimia.Api.Servicios.Ventas;

/// <summary>Reglas de las ventas que no dependen de la base: quincenas y nombres de las formas de pago.</summary>
public static class ReglasVentas
{
    /// <summary>La primera quincena va del 1 al 15; la segunda, del 16 al fin de mes.</summary>
    public const int UltimoDiaPrimeraQuincena = 15;

    public static (DateOnly Desde, DateOnly Hasta) Quincena(int anio, int mes, int numero)
    {
        var primerDia = new DateOnly(anio, mes, 1);
        return numero == 1
            ? (primerDia, primerDia.AddDays(UltimoDiaPrimeraQuincena - 1))
            : (primerDia.AddDays(UltimoDiaPrimeraQuincena), primerDia.AddMonths(1).AddDays(-1));
    }

    public static int NumeroQuincena(DateOnly fecha) => fecha.Day <= UltimoDiaPrimeraQuincena ? 1 : 2;

    public static string Nombre(FormaPago forma) => forma switch
    {
        FormaPago.Efectivo => "Efectivo",
        FormaPago.Transferencia => "Transferencia",
        FormaPago.Tarjeta => "Tarjeta",
        FormaPago.Credito => "A crédito",
        _ => forma.ToString()
    };

    /// <summary>«Transferencia» o, si fueron varias, «Efectivo + Transferencia».</summary>
    public static string Nombres(IReadOnlyList<FormaPago> formas) => string.Join(" + ", formas.Select(Nombre));

    /// <summary>«Efectivo» o, si fueron varias, cada una con su valor: «Efectivo $ 50.000 + Transferencia $ 30.000».</summary>
    public static string Detalle(IReadOnlyList<PagoDto> pagos) => pagos is [var unico]
        ? Nombre(unico.FormaPago)
        : string.Join(" + ", pagos.Select(p => $"{Nombre(p.FormaPago)} {Formatos.Pesos(p.Valor)}"));
}
