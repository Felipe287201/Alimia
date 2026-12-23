using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/admin/empresas")]
// Empresas cliente (Administración › Empresas): solo el Desarrollador, que es global.
[Authorize(Policy = Politicas.Desarrollador)]
public class EmpresasApiController : ControllerBase
{
    private readonly IEmpresaServicio _empresaServicio;

    public EmpresasApiController(IEmpresaServicio empresaServicio)
    {
        _empresaServicio = empresaServicio;
    }

    [HttpPost]
    public async Task<ActionResult<EmpresaCreadaDto>> Crear(CrearEmpresaDto datos) => Ok(await _empresaServicio.CrearAsync(datos));

    [HttpPut("{id:int}/activa")]
    public async Task<IActionResult> CambiarActiva(int id, CambiarActivoDto datos)
    {
        await _empresaServicio.CambiarActivaAsync(id, datos);
        return NoContent();
    }

    [HttpPost("{id:int}/renovar")]
    public async Task<ActionResult<MembresiaRenovadaDto>> Renovar(int id) => Ok(await _empresaServicio.RenovarAsync(id));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        await _empresaServicio.EliminarAsync(id);
        return NoContent();
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Editar(int id, DatosEmpresaDto datos)
    {
        await _empresaServicio.EditarAsync(id, datos);
        return NoContent();
    }

    [HttpPost("{id:int}/entrar")]
    public async Task<IActionResult> Entrar(int id)
    {
        await _empresaServicio.EntrarAsync(id);
        return NoContent();
    }
}
