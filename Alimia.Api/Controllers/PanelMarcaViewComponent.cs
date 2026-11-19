using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Panel naranja de las pantallas de acceso. Si hoy hay una temporada activa (Navidad, Halloween…) lleva su imagen;
/// si no, queda el naranja de siempre.
/// </summary>
public class PanelMarcaViewComponent : ViewComponent
{
    private readonly ITemporadaServicio _temporadaServicio;

    public PanelMarcaViewComponent(ITemporadaServicio temporadaServicio)
    {
        _temporadaServicio = temporadaServicio;
    }

    public async Task<IViewComponentResult> InvokeAsync() =>
        View(await _temporadaServicio.ObtenerActualAsync(HttpContext.RequestAborted));
}
