namespace Alimia.Api.Models.Dtos;

public record PaginaResultado<T>(IReadOnlyList<T> Elementos, int TotalRegistros, int Pagina, int TamanoPagina)
{
    public int TotalPaginas => (int)Math.Ceiling(TotalRegistros / (double)TamanoPagina);

    /// <summary>Para el resumen «Mostrando Desde–Hasta de TotalRegistros».</summary>
    public int Desde => TotalRegistros == 0 ? 0 : (Pagina - 1) * TamanoPagina + 1;
    public int Hasta => Math.Min(Pagina * TamanoPagina, TotalRegistros);

    /// <summary>Una página de una lista que ya se tiene completa; si la página pedida ya no existe, la última.</summary>
    public static PaginaResultado<T> DeLista(IReadOnlyList<T> lista, int pagina, int tamanoPagina)
    {
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(lista.Count / (double)tamanoPagina));
        var actual = Math.Clamp(pagina, 1, totalPaginas);
        return new PaginaResultado<T>(lista.Skip((actual - 1) * tamanoPagina).Take(tamanoPagina).ToList(), lista.Count, actual, tamanoPagina);
    }
}
