using System.Globalization;

namespace Alimia.Api.Views.Ayudantes;

/// <summary>Cómo se muestran fechas, números y pesos en las vistas (formato de Colombia, igual que comun.js).</summary>
public static class Formatos
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");
    private const string SinValor = "—";

    public static string Fecha(DateTime? valor) =>
        valor?.ToString("d MMM yyyy, h:mm tt", Colombia) ?? SinValor;

    /// <summary>Un día sin hora: «4 nov 2026».</summary>
    public static string Dia(DateOnly valor) => valor.ToString("d MMM yyyy", Colombia);

    /// <summary>Para las barras de una gráfica por días: «vie 14».</summary>
    public static string DiaCorto(DateOnly valor) => valor.ToString("ddd d", Colombia);

    public static string Hora(DateTime? valor) =>
        valor?.ToString("h:mm tt", Colombia) ?? SinValor;

    public static string Numero(decimal valor) => valor.ToString("#,##0.##", Colombia);

    public static string Pesos(decimal valor) => valor.ToString("C0", Colombia);

    /// <summary>«1 activo», «3 activos» (palabras que hacen el plural con «s»).</summary>
    public static string Plural(int cantidad, string palabra) => $"{cantidad} {palabra}{(cantidad == 1 ? "" : "s")}";

    private const int DigitosCelular = 10;

    /// <summary>Celular de 10 dígitos en grupos (300 123 4567); otro formato se deja como está.</summary>
    public static string Telefono(string? telefono) =>
        telefono is { Length: DigitosCelular } && telefono.All(char.IsAsciiDigit)
            ? $"{telefono[..3]} {telefono[3..6]} {telefono[6..]}"
            : telefono ?? string.Empty;
}
