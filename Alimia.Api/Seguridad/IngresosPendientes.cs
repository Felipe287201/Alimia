using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace Alimia.Api.Seguridad;

public class IngresoPendiente
{
    public string Id { get; init; } = string.Empty;
    public int UsuarioId { get; init; }
    /// <summary>La empresa escrita en el ingreso (vacía si el Desarrollador entró sin empresa).</summary>
    public int? EmpresaId { get; init; }
    public int Intentos { get; set; }
    public byte[]? SecretoNuevo { get; set; }
    public byte[]? RetoPasskey { get; set; }
}

/// <summary>
/// Estado intermedio entre la contraseña correcta y el segundo paso.
/// Dura 5 minutos, viaja en una cookie protegida y es de un solo uso: no es una sesión.
/// </summary>
public class IngresosPendientes
{
    public const string NombreCookie = "alimia.ingreso";
    public const int IntentosMaximos = 5;
    public static readonly TimeSpan Duracion = TimeSpan.FromMinutes(5);

    private readonly IMemoryCache _cache;
    private readonly ITimeLimitedDataProtector _protector;

    public IngresosPendientes(IMemoryCache cache, IDataProtectionProvider proveedor)
    {
        _cache = cache;
        _protector = proveedor.CreateProtector("Alimia.IngresoPendiente").ToTimeLimitedDataProtector();
    }

    public IngresoPendiente Crear(HttpContext contexto, int usuarioId, int? empresaId)
    {
        Descartar(contexto);
        var pendiente = new IngresoPendiente
        {
            Id = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32)),
            UsuarioId = usuarioId,
            EmpresaId = empresaId
        };
        _cache.Set(Clave(pendiente.Id), pendiente, Duracion);

        contexto.Response.Cookies.Append(NombreCookie, _protector.Protect(pendiente.Id, Duracion), new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth",
            MaxAge = Duracion,
            IsEssential = true
        });
        return pendiente;
    }

    public IngresoPendiente? Obtener(HttpContext contexto)
    {
        if (!contexto.Request.Cookies.TryGetValue(NombreCookie, out var valor)) return null;
        try
        {
            var id = _protector.Unprotect(valor);
            return _cache.Get<IngresoPendiente>(Clave(id));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    public void Descartar(HttpContext contexto)
    {
        var pendiente = Obtener(contexto);
        if (pendiente is not null) _cache.Remove(Clave(pendiente.Id));
        contexto.Response.Cookies.Delete(NombreCookie, new CookieOptions { Path = "/api/auth", Secure = true, SameSite = SameSiteMode.Strict });
    }

    private static string Clave(string id) => "ingreso:" + id;
}
