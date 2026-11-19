using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

public class PaginacionFiltro
{
    [Range(1, int.MaxValue)]
    public int Pagina { get; set; } = 1;

    [Range(1, 100)]
    public int TamanoPagina { get; set; } = 10;
}
