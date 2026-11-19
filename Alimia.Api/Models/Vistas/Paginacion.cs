namespace Alimia.Api.Models.Vistas;

/// <summary>Paginador ‹ 1 … 4 5 6 … 9 › de una lista que pinta el servidor (_Paginacion).</summary>
public record Paginacion(int Actual, int Total)
{
    private const int VecinosVisibles = 1;

    /// <summary>Páginas a mostrar: la primera, la última y las vecinas de la actual; null marca un salto («…»).</summary>
    public IEnumerable<int?> Paginas()
    {
        var anterior = 0;
        for (var pagina = 1; pagina <= Total; pagina++)
        {
            if (pagina != 1 && pagina != Total && Math.Abs(pagina - Actual) > VecinosVisibles) continue;
            if (pagina - anterior > 1) yield return null;
            yield return pagina;
            anterior = pagina;
        }
    }
}
