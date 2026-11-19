using System.Linq.Expressions;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Referencias;

/// <summary>
/// Referencias (lo que la empresa produce y vende) y su receta. El costo de una unidad no se guarda: se calcula
/// con el costo de hoy de cada insumo, así sube o baja solo cuando cambia lo que se paga.
/// </summary>
public class ReferenciaServicio : IReferenciaServicio
{
    private const string Recurso = "La referencia";
    private readonly AlimiaDbContext _contexto;

    public ReferenciaServicio(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<ReferenciaDto>> ListarAsync(CancellationToken cancelacion) =>
        await _contexto.Referencias.AsNoTracking().Where(r => r.Activo).OrderBy(r => r.Nombre).Select(ADto).ToListAsync(cancelacion);

    public async Task<ReferenciaGuardarDto> ObtenerParaEditarAsync(int id, CancellationToken cancelacion) =>
        await _contexto.Referencias.AsNoTracking()
            .Where(r => r.Id == id && r.Activo)
            .Select(r => new ReferenciaGuardarDto
            {
                Codigo = r.Codigo,
                Nombre = r.Nombre,
                Descripcion = r.Descripcion,
                PrecioVenta = r.PrecioVenta,
                PesoGramos = r.PesoGramos,
                Rendimiento = r.Rendimiento,
                Receta = r.Receta.OrderBy(l => l.Producto!.Nombre)
                    .Select(l => new LineaRecetaDto { ProductoId = l.ProductoId, Cantidad = l.Cantidad }).ToList()
            })
            .FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException(Recurso, id);

    public async Task<IReadOnlyList<InsumoRecetaDto>> ListarInsumosAsync(CancellationToken cancelacion) =>
        await _contexto.Productos.AsNoTracking()
            .Where(p => p.Activo)
            .OrderBy(p => p.Nombre)
            .Select(p => new InsumoRecetaDto(p.Id, p.Nombre, p.UnidadMedida!.Abreviatura, p.PrecioCompra))
            .ToListAsync(cancelacion);

    public async Task<ReferenciaDto> CrearAsync(ReferenciaGuardarDto datos)
    {
        await ValidarAsync(datos, idActual: null);
        var referencia = new Referencia();
        CopiarDatos(datos, referencia);
        _contexto.Referencias.Add(referencia);
        await _contexto.SaveChangesAsync();
        return await ObtenerAsync(referencia.Id);
    }

    public async Task<ReferenciaDto> ActualizarAsync(int id, ReferenciaGuardarDto datos)
    {
        var referencia = await _contexto.Referencias.Include(r => r.Receta).FirstOrDefaultAsync(r => r.Id == id && r.Activo)
                         ?? throw new RecursoNoEncontradoException(Recurso, id);
        await ValidarAsync(datos, idActual: id);
        CopiarDatos(datos, referencia);
        referencia.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task DesactivarAsync(int id)
    {
        var referencia = await _contexto.Referencias.FirstOrDefaultAsync(r => r.Id == id && r.Activo)
                         ?? throw new RecursoNoEncontradoException(Recurso, id);
        referencia.Activo = false;
        referencia.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
    }

    /// <summary>Costo de una unidad = lo que cuesta la receta con el costo de hoy de cada insumo ÷ lo que rinde.</summary>
    private static readonly Expression<Func<Referencia, ReferenciaDto>> ADto = r => new ReferenciaDto(
        r.Id, r.Codigo, r.Nombre, r.PrecioVenta,
        r.Receta.Sum(l => l.Cantidad * l.Producto!.PrecioCompra) / r.Rendimiento,
        r.Receta.Count);

    private async Task<ReferenciaDto> ObtenerAsync(int id) =>
        await _contexto.Referencias.AsNoTracking().Where(r => r.Id == id).Select(ADto).FirstAsync();

    private async Task ValidarAsync(ReferenciaGuardarDto datos, int? idActual)
    {
        var codigo = Codigo(datos.Codigo);
        if (await _contexto.Referencias.AnyAsync(r => r.Codigo == codigo && r.Id != idActual))
            throw new ConflictoException($"Ya existe una referencia con el código {codigo}.");

        if (datos.Receta.Count == 0)
            throw new ReglaNegocioException("La receta necesita al menos un insumo.");
        var insumos = datos.Receta.Select(l => l.ProductoId).ToList();
        if (insumos.Count != insumos.Distinct().Count())
            throw new ReglaNegocioException("Un insumo está dos veces en la receta. Deja una sola fila por insumo.");
        if (await _contexto.Productos.CountAsync(p => insumos.Contains(p.Id) && p.Activo) != insumos.Count)
            throw new ReglaNegocioException("Uno de los insumos de la receta no existe o está desactivado.");
    }

    /// <summary>
    /// La receta queda igual a la del formulario: se quitan, cambian o agregan las filas que hagan falta. Las que se
    /// quitan se borran de una vez (las relaciones son Restrict: no se borran solas al sacarlas de la lista).
    /// </summary>
    private void CopiarDatos(ReferenciaGuardarDto datos, Referencia referencia)
    {
        referencia.Codigo = Codigo(datos.Codigo);
        referencia.Nombre = datos.Nombre.Trim();
        referencia.Descripcion = string.IsNullOrWhiteSpace(datos.Descripcion) ? null : datos.Descripcion.Trim();
        referencia.PrecioVenta = datos.PrecioVenta;
        referencia.PesoGramos = datos.PesoGramos;
        referencia.Rendimiento = datos.Rendimiento;

        foreach (var quitada in referencia.Receta.Where(l => datos.Receta.All(d => d.ProductoId != l.ProductoId)).ToList())
        {
            referencia.Receta.Remove(quitada);
            _contexto.RecetasInsumos.Remove(quitada);
        }
        foreach (var linea in datos.Receta)
        {
            var guardada = referencia.Receta.FirstOrDefault(l => l.ProductoId == linea.ProductoId);
            if (guardada is null) referencia.Receta.Add(new RecetaInsumo { ProductoId = linea.ProductoId, Cantidad = linea.Cantidad });
            else guardada.Cantidad = linea.Cantidad;
        }
    }

    private static string Codigo(string codigo) => codigo.Trim().ToUpperInvariant();
}
