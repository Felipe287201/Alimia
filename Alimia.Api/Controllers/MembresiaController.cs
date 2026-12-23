using Alimia.Api.Controllers.Ayudantes;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers;

/// <summary>
/// Letrero de membresía vencida: a donde llega cualquier página de Alimia mientras la empresa no la renueve
/// (MembresiaAlDiaRequisito). Al día otra vez, lleva al inicio.
/// </summary>
public class MembresiaController : Controller
{
    private readonly IMiSeguridadServicio _miSeguridadServicio;
    private readonly ContextoEmpresa _empresa;

    public MembresiaController(IMiSeguridadServicio miSeguridadServicio, ContextoEmpresa empresa)
    {
        _miSeguridadServicio = miSeguridadServicio;
        _empresa = empresa;
    }

    [HttpGet(Paginas.Membresia)]
    [Authorize(Policy = Politicas.SesionIniciada)]
    public async Task<IActionResult> Index() =>
        _empresa.MembresiaVencida ? View(await _miSeguridadServicio.ObtenerSesionAsync()) : Redirect(Paginas.Inicio);
}
