using Alimia.Api.Excepciones;
using Alimia.Api.Models;

namespace Alimia.Api.Seguridad;

/// <summary>Mínimo 12 caracteres con mayúscula, minúscula, número y símbolo; rechaza claves filtradas en Internet.</summary>
public class PoliticaClaves
{
    private readonly ClavesFiltradas _filtradas;

    public PoliticaClaves(ClavesFiltradas filtradas)
    {
        _filtradas = filtradas;
    }

    public async Task ValidarNuevaAsync(Usuario usuario, string claveNueva)
    {
        var errores = Claves.ValidarPolitica(claveNueva, usuario);
        if (errores.Count > 0) throw new ReglaNegocioException(string.Join(" ", errores));

        if (Claves.Verificar(claveNueva, usuario.ClaveHash))
            throw new ReglaNegocioException("La nueva contraseña debe ser distinta de la actual.");

        if (await _filtradas.EstaFiltradaAsync(claveNueva))
            throw new ReglaNegocioException("Esta contraseña aparece en filtraciones conocidas de Internet. Elige otra.");
    }

    /// <summary>Asigna la clave y cambia el sello de seguridad, lo que cierra las demás sesiones abiertas.</summary>
    public static void Asignar(Usuario usuario, string claveNueva, bool debeCambiarla)
    {
        usuario.ClaveHash = Claves.Cifrar(claveNueva);
        usuario.DebeCambiarClave = debeCambiarla;
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        usuario.SelloSeguridad = Guid.NewGuid();
    }
}
