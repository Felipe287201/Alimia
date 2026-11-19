using System.Security.Cryptography;

namespace Alimia.Api.Servicios.Asistencia;

/// <summary>
/// Una tablet queda autorizada con una cookie que guarda un token al azar. En la base solo se guarda
/// su SHA-256: quien lea la base no puede hacerse pasar por la tablet.
/// </summary>
public static class PuntosMarcacion
{
    public const string NombreCookie = "alimia.punto";
    private const int BytesToken = 32;
    private static readonly TimeSpan Vigencia = TimeSpan.FromDays(365);

    public static string NuevoToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(BytesToken));

    public static string Huella(string token) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));

    /// <summary>
    /// Empresa y huella del token que trae este navegador, o null si no es una tablet. La cookie dice la empresa
    /// porque la tablet no tiene sesión; cambiarla no sirve: la huella tiene que existir en esa empresa.
    /// </summary>
    public static (int EmpresaId, string Huella)? DelEquipo(HttpContext http) =>
        http.Request.Cookies.TryGetValue(NombreCookie, out var valor) && valor?.Split(Separador, 2) is [var empresa, var token]
        && int.TryParse(empresa, out var empresaId) && token.Length > 0
            ? (empresaId, Huella(token))
            : null;

    // El token es Base64: nunca lleva punto.
    private const char Separador = '.';

    public static void Guardar(HttpContext http, int empresaId, string token) =>
        http.Response.Cookies.Append(NombreCookie, $"{empresaId}{Separador}{token}", new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            IsEssential = true,
            Expires = DateTimeOffset.UtcNow.Add(Vigencia)
        });
}
