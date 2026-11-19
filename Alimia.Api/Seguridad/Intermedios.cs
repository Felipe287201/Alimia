namespace Alimia.Api.Seguridad;

/// <summary>
/// Cabeceras de seguridad en todas las respuestas. Las páginas se protegen en sus controladores MVC
/// con [Authorize] (ver Sesiones: sin sesión llevan al ingreso).
/// </summary>
public static class Intermedios
{
    private static string PoliticaContenido(string conexiones) =>
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: https:; " +
        $"connect-src {conexiones}; font-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static WebApplication UseCabecerasSeguridad(this WebApplication app)
    {
        // En desarrollo, Visual Studio inyecta Browser Link y la recarga en caliente, que se conectan
        // a puertos locales; se permiten solo ahí. En producción la página solo habla con su propio servidor.
        var desarrollo = app.Environment.IsDevelopment();
        var politica = PoliticaContenido(desarrollo
            ? "'self' http://localhost:* ws://localhost:* wss://localhost:*"
            : "'self'");
        // Browser Link (solo en desarrollo) usa el evento «unload», que Chrome bloquea por defecto.
        // La cámara solo la usa Asistencia (foto de entrada), y solo desde este mismo sitio.
        var permisos = "camera=(self), microphone=(), geolocation=(), payment=(), " +
                       "publickey-credentials-get=(self), publickey-credentials-create=(self)" +
                       (desarrollo ? ", unload=(self)" : "");
        app.Use((contexto, siguiente) => AplicarCabeceras(contexto, siguiente, politica, permisos));
        return app;
    }

    /// <summary>
    /// Archivos estáticos: los que llevan versión (?v=, de asp-append-version) se guardan un año en el navegador; al
    /// cambiar el archivo cambia su versión y se descarga de nuevo. Así cada página carga sin volver a pedirlos.
    /// </summary>
    public static readonly StaticFileOptions ArchivosEstaticos = new()
    {
        OnPrepareResponse = archivo =>
        {
            if (archivo.Context.Request.Query.ContainsKey(ParametroVersion))
                archivo.Context.Response.Headers.CacheControl = $"public, max-age={UnAnoSegundos}, immutable";
        }
    };

    private const string ParametroVersion = "v";
    private const int UnAnoSegundos = 365 * 24 * 60 * 60;

    private static async Task AplicarCabeceras(HttpContext contexto, Func<Task> siguiente, string politica, string permisos)
    {
        var cabeceras = contexto.Response.Headers;
        cabeceras.XContentTypeOptions = "nosniff";
        cabeceras.XFrameOptions = "DENY";
        cabeceras["Referrer-Policy"] = "no-referrer";
        cabeceras["Cross-Origin-Opener-Policy"] = "same-origin";
        cabeceras["Permissions-Policy"] = permisos;

        var ruta = contexto.Request.Path;
        // Swagger (solo en desarrollo) usa scripts en línea; el resto de la aplicación no.
        if (!ruta.StartsWithSegments("/swagger")) cabeceras.ContentSecurityPolicy = politica;

        // Páginas y datos tienen información de la sesión: no se guardan en caché. Los archivos estáticos sí.
        if (!Path.HasExtension(ruta.Value)) cabeceras.CacheControl = "no-store";

        await siguiente();
    }
}
