namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>
/// Códigos EAN-13 de uso interno: los que empiezan en 20 los reserva GS1 para la tienda, así que nunca chocan con el
/// código de fábrica de un producto. Las prendas (20) se numeran en orden dentro de cada empresa; los tiquetes (29) llevan
/// su número de venta, para que la pistola los lea en Devolver. El último dígito es el de control.
/// </summary>
public static class Ean13
{
    public const string Prefijo = "20";
    public const string PrefijoTiquete = "29";
    public const int Largo = 13;
    private const int LargoConsecutivo = Largo - 1 - 2;   // sin prefijo ni dígito de control

    // Barras de cada dígito (1 = barra, 0 = espacio): juego L, juego G (L al revés y negado) y juego R (L negado).
    private static readonly string[] JuegoL = ["0001101", "0011001", "0010011", "0111101", "0100011", "0110001", "0101111", "0111011", "0110111", "0001011"];
    private static readonly string[] JuegoG = ["0100111", "0110011", "0011011", "0100001", "0011101", "0111001", "0000101", "0010001", "0001001", "0010111"];
    private static readonly string[] JuegoR = ["1110010", "1100110", "1101100", "1000010", "1011100", "1001110", "1010000", "1000100", "1001000", "1110100"];
    // El primer dígito no se dibuja: decide qué juego (L o G) lleva cada uno de los seis siguientes.
    private static readonly string[] Paridad = ["LLLLLL", "LLGLGG", "LLGGLG", "LLGGGL", "LGLLGG", "LGGLLG", "LGGGLL", "LGLGLG", "LGLGGL", "LGGLGL"];
    private const string Borde = "101";
    private const string Centro = "01010";

    /// <summary>El siguiente al mayor que ya tiene la empresa (o el primero).</summary>
    public static string Siguiente(string? mayorActual)
    {
        var consecutivo = mayorActual is null ? 1 : long.Parse(mayorActual.Substring(Prefijo.Length, LargoConsecutivo)) + 1;
        return Armar(Prefijo, consecutivo);
    }

    /// <summary>El código que se imprime en el tiquete de la venta.</summary>
    public static string DeTiquete(int ventaId) => Armar(PrefijoTiquete, ventaId);

    /// <summary>Lo que llega al lector de Devolver: el código del tiquete o su número escrito a mano. Null si no es ninguno.</summary>
    public static int? NumeroTiquete(string leido)
    {
        var texto = leido.Trim();
        if (texto.Length == Largo && texto.StartsWith(PrefijoTiquete))
            texto = texto.Substring(PrefijoTiquete.Length, LargoConsecutivo);
        return int.TryParse(texto, out var numero) && numero > 0 ? numero : null;
    }

    private static string Armar(string prefijo, long numero)
    {
        var doce = prefijo + numero.ToString().PadLeft(LargoConsecutivo, '0');
        return doce + DigitoControl(doce);
    }

    /// <summary>Pesos 1 y 3 alternados desde la izquierda; el dígito completa la suma a la decena.</summary>
    private static int DigitoControl(string doce)
    {
        var suma = doce.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum();
        return (10 - suma % 10) % 10;
    }

    /// <summary>Los 95 módulos del código (1 = barra negra).</summary>
    public static string Modulos(string codigo)
    {
        var digitos = codigo.Select(c => c - '0').ToArray();
        var paridad = Paridad[digitos[0]];
        var izquierda = string.Concat(Enumerable.Range(1, 6).Select(i => (paridad[i - 1] == 'L' ? JuegoL : JuegoG)[digitos[i]]));
        var derecha = string.Concat(Enumerable.Range(7, 6).Select(i => JuegoR[digitos[i]]));
        return Borde + izquierda + Centro + derecha + Borde;
    }
}
