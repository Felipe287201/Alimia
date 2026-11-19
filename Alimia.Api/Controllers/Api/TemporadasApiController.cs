using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/temporadas")]
[Authorize(Policy = Politicas.Desarrollador)]
public class TemporadasApiController : ControllerBase
{
    private const long LimitePeticionBytes = TemporadaServicio.TamanoMaximoImagenBytes + ImagenesSubidas.MargenFormularioBytes;

    private readonly ITemporadaServicio _temporadaServicio;

    public TemporadasApiController(ITemporadaServicio temporadaServicio)
    {
        _temporadaServicio = temporadaServicio;
    }

    [HttpGet("{id:int}/imagen")]
    [AllowAnonymous]
    public async Task<IActionResult> ObtenerImagen(int id, CancellationToken cancelacion)
    {
        var imagen = await _temporadaServicio.ObtenerImagenAsync(id, cancelacion);
        ImagenesSubidas.ProtegerRespuesta(Response, ImagenesSubidas.CacheUnaSemanaSegundos, publica: true);
        return File(imagen.Contenido, imagen.TipoContenido);
    }

    [HttpPost]
    [RequestSizeLimit(LimitePeticionBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimitePeticionBytes)]
    public async Task<ActionResult<TemporadaDto>> Crear([FromForm] GuardarTemporadaDto datos) =>
        Ok(await _temporadaServicio.CrearAsync(datos));

    [HttpPut("{id:int}")]
    [RequestSizeLimit(LimitePeticionBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimitePeticionBytes)]
    public async Task<ActionResult<TemporadaDto>> Actualizar(int id, [FromForm] GuardarTemporadaDto datos) =>
        Ok(await _temporadaServicio.ActualizarAsync(id, datos));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        await _temporadaServicio.EliminarAsync(id);
        return NoContent();
    }
}
