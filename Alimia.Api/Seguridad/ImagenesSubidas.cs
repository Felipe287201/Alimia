using Alimia.Api.Excepciones;

namespace Alimia.Api.Seguridad;

/// <summary>
/// Lee y valida imágenes subidas por el usuario. El tipo se reconoce por el contenido del archivo,
/// no por su extensión. SVG nunca se acepta: puede llevar código.
/// </summary>
public static class ImagenesSubidas
{
    public const string Jpg = "image/jpeg";
    public const string Png = "image/png";
    public const string Webp = "image/webp";

    /// <summary>Las imágenes guardadas no cambian de dirección sin cambiar de versión: el navegador las guarda una semana.</summary>
    public const int CacheUnaSemanaSegundos = 7 * 24 * 60 * 60;

    /// <summary>Margen sobre el límite de la imagen para el resto del formulario que la envía.</summary>
    public const long MargenFormularioBytes = 64 * 1024;

    private static readonly Dictionary<string, string> NombresVisibles = new()
    {
        [Jpg] = "JPG", [Png] = "PNG", [Webp] = "WebP"
    };

    private static readonly byte[] FirmaJpg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] FirmaPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] FirmaRiff = "RIFF"u8.ToArray();
    private static readonly byte[] FirmaWebp = "WEBP"u8.ToArray();
    private const int PosicionFirmaWebp = 8;
    private const int BytesPorMegabyte = 1024 * 1024;

    public record Imagen(byte[] Contenido, string TipoContenido);

    public static async Task<Imagen> LeerAsync(IFormFile archivo, int tamanoMaximoBytes, IReadOnlyCollection<string> tiposPermitidos)
    {
        if (archivo.Length == 0) throw new ReglaNegocioException("La imagen está vacía.");
        if (archivo.Length > tamanoMaximoBytes)
            throw new ReglaNegocioException($"La imagen supera los {tamanoMaximoBytes / BytesPorMegabyte} MB. Elige una más liviana.");

        using var memoria = new MemoryStream();
        await archivo.CopyToAsync(memoria);
        var contenido = memoria.ToArray();
        var tipo = TipoDeImagen(contenido);
        if (tipo is null || !tiposPermitidos.Contains(tipo))
            throw new ReglaNegocioException($"El archivo debe ser una imagen {string.Join(" o ", tiposPermitidos.Select(t => NombresVisibles[t]))}.");
        return new Imagen(contenido, tipo);
    }

    private static string? TipoDeImagen(byte[] contenido)
    {
        var bytes = contenido.AsSpan();
        if (bytes.StartsWith(FirmaJpg)) return Jpg;
        if (bytes.StartsWith(FirmaPng)) return Png;
        if (bytes.StartsWith(FirmaRiff) && bytes.Length > PosicionFirmaWebp + FirmaWebp.Length
            && bytes.Slice(PosicionFirmaWebp, FirmaWebp.Length).SequenceEqual(FirmaWebp)) return Webp;
        return null;
    }

    /// <summary>
    /// Cabeceras para entregar una imagen subida: nunca ejecuta nada aunque se abra directamente.
    /// La dirección lleva ?v=<versión>, así que se puede guardar en caché: al cambiar la imagen cambia la dirección.
    /// publica: true si la ve cualquiera (login); false si solo la ve quien tiene sesión.
    /// </summary>
    public static void ProtegerRespuesta(HttpResponse respuesta, int cacheSegundos, bool publica)
    {
        respuesta.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";
        respuesta.Headers.CacheControl = $"{(publica ? "public" : "private")}, max-age={cacheSegundos}";
    }
}
