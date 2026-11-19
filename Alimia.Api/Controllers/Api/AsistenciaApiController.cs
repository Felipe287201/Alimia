using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/asistencia")]
public class AsistenciaApiController : ControllerBase
{
    private const long LimitePeticionBytes = AsistenciaServicio.TamanoMaximoFotoBytes + ImagenesSubidas.MargenFormularioBytes;

    private readonly IAsistenciaServicio _asistenciaServicio;

    public AsistenciaApiController(IAsistenciaServicio asistenciaServicio)
    {
        _asistenciaServicio = asistenciaServicio;
    }

    [HttpPost("mia")]
    [Authorize(Policy = Politicas.Asistencia)]
    [RequestSizeLimit(LimitePeticionBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimitePeticionBytes)]
    public async Task<ActionResult<ResultadoMarcacionDto>> MarcarDesdeCelular([FromForm] MarcarDesdeCelularDto datos) =>
        Ok(await _asistenciaServicio.MarcarDesdeCelularAsync(datos));

    [HttpGet("{id:int}/foto")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> ObtenerFoto(int id, CancellationToken cancelacion)
    {
        var foto = await _asistenciaServicio.ObtenerFotoAsync(id, cancelacion);
        ImagenesSubidas.ProtegerRespuesta(Response, cacheSegundos: 0, publica: false);
        return File(foto.Contenido, foto.TipoContenido);
    }

    [HttpPost("tablet/consultar")]
    [AllowAnonymous]
    public async Task<ActionResult<EstadoMarcacionDto>> ConsultarEnTablet(CedulaDto datos) =>
        Ok(await _asistenciaServicio.ConsultarEnTabletAsync(datos));

    [HttpPost("tablet/marcar")]
    [AllowAnonymous]
    [RequestSizeLimit(LimitePeticionBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimitePeticionBytes)]
    public async Task<ActionResult<ResultadoMarcacionDto>> MarcarEnTablet([FromForm] MarcarEnTabletDto datos) =>
        Ok(await _asistenciaServicio.MarcarEnTabletAsync(datos));

    [HttpPost("tablets")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<ActionResult<PuntoMarcacionDto>> AutorizarEsteEquipo(CrearPuntoMarcacionDto datos) =>
        Ok(await _asistenciaServicio.AutorizarEsteEquipoAsync(datos));

    [HttpPost("tablets/{id:int}/desactivar")]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<IActionResult> DesactivarPunto(int id)
    {
        await _asistenciaServicio.DesactivarPuntoAsync(id);
        return NoContent();
    }
}
