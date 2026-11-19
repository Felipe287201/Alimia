using System.Security.Cryptography;
using System.Text;

namespace Alimia.Api.Seguridad;

/// <summary>
/// Consulta si la clave aparece en filtraciones conocidas (Have I Been Pwned, modelo k-anonimato:
/// solo viajan los 5 primeros caracteres del SHA-1, nunca la clave).
/// </summary>
public class ClavesFiltradas
{
    public const string NombreCliente = "ClavesFiltradas";
    private readonly IHttpClientFactory _fabrica;
    private readonly ILogger<ClavesFiltradas> _logger;

    public ClavesFiltradas(IHttpClientFactory fabrica, ILogger<ClavesFiltradas> logger)
    {
        _fabrica = fabrica;
        _logger = logger;
    }

    public async Task<bool> EstaFiltradaAsync(string clave)
    {
        var hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(clave)));
        var prefijo = hash[..5];
        var sufijo = hash[5..];

        try
        {
            var cliente = _fabrica.CreateClient(NombreCliente);
            var respuesta = await cliente.GetStringAsync($"range/{prefijo}");
            foreach (var linea in respuesta.Split('\n'))
            {
                var partes = linea.Trim().Split(':');
                if (partes.Length == 2 && partes[0].Equals(sufijo, StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(partes[1], out var veces) && veces > 0)
                    return true;
            }
            return false;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            // Sin conexión no se bloquea el cambio de clave; las demás reglas siguen aplicando.
            _logger.LogWarning(error, "No se pudo consultar el servicio de claves filtradas.");
            return false;
        }
    }
}
