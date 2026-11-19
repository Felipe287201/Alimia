using Alimia.Api.Data;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Alimia.Api.Seguridad;

public record ParametrosSeguridad(
    bool TwoFactorHabilitado,
    string TwoFactorAlcance,
    bool PasskeysHabilitado,
    int PasskeysMaximoPorUsuario,
    string WebAuthnRpId)
{
    public bool AplicaDobleFactor(int nivelAcceso) =>
        TwoFactorHabilitado && (TwoFactorAlcance == AlcancesDobleFactor.Todos || nivelAcceso >= NivelesAcceso.Total);
}

public static class AlcancesDobleFactor
{
    public const string SuperAdmin = "superadmin";
    public const string Todos = "todos";
}

/// <summary>Lee «Configuraciones generales» de la base de datos; los cambios se aplican en menos de un minuto.</summary>
public class ConfiguracionSeguridad
{
    private const string ClaveCache = "configuracion-seguridad";
    private static readonly TimeSpan Vigencia = TimeSpan.FromSeconds(30);

    private readonly AlimiaDbContext _contexto;
    private readonly IMemoryCache _cache;

    public ConfiguracionSeguridad(AlimiaDbContext contexto, IMemoryCache cache)
    {
        _contexto = contexto;
        _cache = cache;
    }

    public async Task<ParametrosSeguridad> ObtenerAsync()
    {
        if (_cache.TryGetValue(ClaveCache, out ParametrosSeguridad? guardados) && guardados is not null) return guardados;

        var valores = await _contexto.ConfiguracionSistema.AsNoTracking().ToDictionaryAsync(c => c.Clave, c => c.Valor);
        string Valor(string clave, string porDefecto) => valores.TryGetValue(clave, out var v) ? v.Trim() : porDefecto;

        var parametros = new ParametrosSeguridad(
            Valor("TwoFactorHabilitado", "false").Equals("true", StringComparison.OrdinalIgnoreCase),
            Valor("TwoFactorAlcance", AlcancesDobleFactor.SuperAdmin).ToLowerInvariant(),
            Valor("PasskeysHabilitado", "false").Equals("true", StringComparison.OrdinalIgnoreCase),
            int.TryParse(Valor("PasskeysMaximoPorUsuario", "5"), out var maximo) ? Math.Clamp(maximo, 1, 20) : 5,
            Valor("WebAuthnRpId", "localhost").ToLowerInvariant());

        _cache.Set(ClaveCache, parametros, Vigencia);
        return parametros;
    }

    public void Invalidar() => _cache.Remove(ClaveCache);
}
