using System.Security.Cryptography;
using System.Text;

namespace Alimia.Api.Seguridad;

/// <summary>Códigos de 6 dígitos de la app autenticadora (TOTP, RFC 6238 con HMAC-SHA1).</summary>
public static class Totp
{
    public const int Digitos = 6;
    public const int SegundosPorPaso = 30;
    public const int PasosDeTolerancia = 1;

    private const string AlfabetoBase32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static byte[] GenerarSecreto() => RandomNumberGenerator.GetBytes(20);

    public static long PasoActual(DateTimeOffset momento) => momento.ToUnixTimeSeconds() / SegundosPorPaso;

    public static string CalcularCodigo(byte[] secreto, long paso, int digitos = Digitos)
    {
        var contador = BitConverter.GetBytes(paso);
        if (BitConverter.IsLittleEndian) Array.Reverse(contador);

        var hash = HMACSHA1.HashData(secreto, contador);
        var desplazamiento = hash[^1] & 0x0F;
        var binario = ((hash[desplazamiento] & 0x7F) << 24)
                      | (hash[desplazamiento + 1] << 16)
                      | (hash[desplazamiento + 2] << 8)
                      | hash[desplazamiento + 3];

        var modulo = (int)Math.Pow(10, digitos);
        return (binario % modulo).ToString().PadLeft(digitos, '0');
    }

    /// <summary>
    /// Valida el código con ±1 paso de tolerancia y rechaza pasos ya usados,
    /// así un código visto por encima del hombro no sirve una segunda vez.
    /// </summary>
    public static bool Verificar(byte[] secreto, string? codigo, long? ultimoPasoUsado, out long pasoValido)
    {
        pasoValido = 0;
        codigo = codigo?.Replace(" ", "").Trim();
        if (codigo is null || codigo.Length != Digitos || !codigo.All(char.IsAsciiDigit)) return false;

        var actual = PasoActual(DateTimeOffset.UtcNow);
        var esperadoBytes = Encoding.ASCII.GetBytes(codigo);
        for (var paso = actual - PasosDeTolerancia; paso <= actual + PasosDeTolerancia; paso++)
        {
            if (ultimoPasoUsado.HasValue && paso <= ultimoPasoUsado.Value) continue;

            var calculado = Encoding.ASCII.GetBytes(CalcularCodigo(secreto, paso));
            if (CryptographicOperations.FixedTimeEquals(calculado, esperadoBytes))
            {
                pasoValido = paso;
                return true;
            }
        }
        return false;
    }

    public static string ABase32(byte[] datos)
    {
        var resultado = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var b in datos)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                resultado.Append(AlfabetoBase32[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }
        if (bits > 0) resultado.Append(AlfabetoBase32[(buffer << (5 - bits)) & 31]);
        return resultado.ToString();
    }

    public static string UriOtpAuth(string emisor, string cuenta, byte[] secreto) =>
        $"otpauth://totp/{Uri.EscapeDataString(emisor)}:{Uri.EscapeDataString(cuenta)}" +
        $"?secret={ABase32(secreto)}&issuer={Uri.EscapeDataString(emisor)}&algorithm=SHA1&digits={Digitos}&period={SegundosPorPaso}";
}
