namespace Alimia.Api.Servicios.Empresas;

/// <summary>
/// Reglas de la membresía mensual de una empresa. «Hasta» es el último día pagado: al día siguiente se bloquea.
/// Sin fecha (null) no vence.
/// </summary>
public static class Membresia
{
    /// <summary>Con cuántos días de anticipación se avisa que va a vencer.</summary>
    private const int DiasAviso = 5;

    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Today);

    public static bool Vencida(DateOnly? hasta) => hasta < Hoy;

    public static bool PorVencer(DateOnly? hasta) => hasta >= Hoy && hasta <= Hoy.AddDays(DiasAviso);

    /// <summary>La primera fecha de una empresa nueva: cumple un mes.</summary>
    public static DateOnly Primera => Hoy.AddMonths(1);

    /// <summary>
    /// Hasta cuándo queda al renovar: el mismo día del mes siguiente. Si se atrasó más de un mes, el próximo corte que
    /// aún no ha llegado (no se cobran los meses que estuvo bloqueada).
    /// </summary>
    public static DateOnly Siguiente(DateOnly hasta)
    {
        var meses = 1;
        while (hasta.AddMonths(meses) <= Hoy) meses++;
        return hasta.AddMonths(meses);
    }

    /// <summary>Meses cumplidos desde que se registró.</summary>
    public static int MesesDeUso(DateTime registro)
    {
        var dia = DateOnly.FromDateTime(registro);
        var meses = (Hoy.Year - dia.Year) * 12 + Hoy.Month - dia.Month;
        return dia.AddMonths(meses) > Hoy ? meses - 1 : meses;
    }

    /// <summary>«hoy», «mañana» o «en 3 días».</summary>
    public static string Cuando(DateOnly hasta) => (hasta.DayNumber - Hoy.DayNumber) switch
    {
        0 => "hoy",
        1 => "mañana",
        var dias => $"en {dias} días"
    };
}
