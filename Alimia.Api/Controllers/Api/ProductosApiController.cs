using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alimia.Api.Controllers.Api;

[ApiController]
[Route("api/productos")]
// Lo que el Inventario hace sin recargar la página: buscar insumos, desactivarlos y mostrar su imagen.
// Crear y editar un insumo son formularios de ProductosController.
public class ProductosApiController : ControllerBase
{
    private readonly IProductoServicio _productoServicio;

    public ProductosApiController(IProductoServicio productoServicio)
    {
        _productoServicio = productoServicio;
    }

    [HttpGet]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<ActionResult<PaginaResultado<ProductoDto>>> Listar([FromQuery] ProductoFiltro filtro, CancellationToken cancelacion) =>
        Ok(await _productoServicio.ListarAsync(filtro, cancelacion));

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> Desactivar(int id)
    {
        await _productoServicio.DesactivarAsync(id);
        return NoContent();
    }

    [HttpGet("{id:int}/imagen")]
    [Authorize(Policy = Politicas.Inventario)]
    public async Task<IActionResult> ObtenerImagen(int id, CancellationToken cancelacion)
    {
        var imagen = await _productoServicio.ObtenerImagenAsync(id, cancelacion);
        ImagenesSubidas.ProtegerRespuesta(Response, ImagenesSubidas.CacheUnaSemanaSegundos, publica: false);
        return File(imagen.Contenido, imagen.TipoContenido);
    }
}
