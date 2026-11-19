using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Productos;

public class ProductoServicio : IProductoServicio
{
    private const string Recurso = "El producto";
    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;

    public ProductoServicio(AlimiaDbContext contexto, IHttpContextAccessor http)
    {
        _contexto = contexto;
        _http = http;
    }

    private int UsuarioId => (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User.UsuarioId();

    public async Task<CatalogosInsumoDto> ObtenerCatalogosAsync(CancellationToken cancelacion) =>
        new(await _contexto.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre)
                .Select(c => new OpcionCatalogoDto(c.Id, c.Nombre)).ToListAsync(cancelacion),
            await _contexto.UnidadesMedida.AsNoTracking().OrderBy(u => u.Abreviatura)
                .Select(u => new OpcionCatalogoDto(u.Id, u.Abreviatura)).ToListAsync(cancelacion),
            await _contexto.Proveedores.AsNoTracking().Where(p => p.Activo).OrderBy(p => p.Nombre)
                .Select(p => new OpcionCatalogoDto(p.Id, p.Nombre)).ToListAsync(cancelacion));

    /// <summary>Quién vende el insumo, cómo y a qué precio (para su formulario).</summary>
    public async Task<IReadOnlyList<PresentacionProveedorDto>> ListarPresentacionesAsync(int productoId, CancellationToken cancelacion) =>
        await _contexto.ProductosProveedores.AsNoTracking()
            .Where(pp => pp.ProductoId == productoId && pp.Proveedor!.Activo)
            .OrderBy(pp => pp.Proveedor!.Nombre)
            .Select(pp => new PresentacionProveedorDto
            {
                ProveedorId = pp.ProveedorId, UnidadCompraId = pp.UnidadCompraId, FactorCompra = pp.FactorCompra, PrecioCompra = pp.PrecioCompra
            })
            .ToListAsync(cancelacion);

    public async Task<PaginaResultado<ProductoDto>> ListarAsync(ProductoFiltro filtro, CancellationToken cancelacion)
    {
        var consulta = Filtrar(filtro);
        var totalRegistros = await consulta.CountAsync(cancelacion);
        var productos = await (filtro.Descendente ? consulta.OrderByDescending(p => p.Nombre) : consulta.OrderBy(p => p.Nombre))
            .Skip((filtro.Pagina - 1) * filtro.TamanoPagina)
            .Take(filtro.TamanoPagina)
            .Select(Proyecciones.ProductoADto)
            .ToListAsync(cancelacion);

        return new PaginaResultado<ProductoDto>(productos, totalRegistros, filtro.Pagina, filtro.TamanoPagina);
    }

    /// <summary>Plata guardada en bodega: existencias × costo de los insumos que cumplen el filtro.</summary>
    public async Task<decimal> ValorAsync(ProductoFiltro filtro, CancellationToken cancelacion) =>
        await Filtrar(filtro).SumAsync(p => p.StockActual * p.PrecioCompra, cancelacion);

    public async Task<ProductoDto> ObtenerAsync(int id, CancellationToken cancelacion)
    {
        return await _contexto.Productos.AsNoTracking()
                   .Where(p => p.Id == id && p.Activo)
                   .Select(Proyecciones.ProductoADto)
                   .FirstOrDefaultAsync(cancelacion)
               ?? throw new RecursoNoEncontradoException(Recurso, id);
    }

    public async Task<AlertasInventarioDto> ObtenerAlertasAsync(CancellationToken cancelacion)
    {
        var fechaLimite = ReglasInventario.FechaLimiteVencimiento();

        var candidatos = await _contexto.Productos.AsNoTracking()
            .Where(p => p.Activo && (p.StockActual <= p.StockMinimo || p.FechaVencimiento <= fechaLimite))
            .OrderBy(p => p.Nombre)
            .Select(p => new
            {
                Resumen = new ProductoResumenDto(p.Id, p.Nombre, p.StockActual, p.StockMinimo, p.UnidadMedida!.Abreviatura, p.FechaVencimiento),
                Estado = ReglasInventario.CalcularEstado(p.StockActual, p.StockMinimo, p.FechaVencimiento)
            })
            .ToListAsync(cancelacion);

        List<ProductoResumenDto> ConEstado(string estado) =>
            candidatos.Where(c => c.Estado == estado).Select(c => c.Resumen).ToList();

        return new AlertasInventarioDto(
            ConEstado(ReglasInventario.Agotado),
            ConEstado(ReglasInventario.PorAgotarse),
            ConEstado(ReglasInventario.PorVencer));
    }

    public async Task<ProductoDto> CrearAsync(ProductoCrearDto datos)
    {
        await ValidarDatosAsync(datos, idProductoActual: null);

        var producto = new Producto();
        CopiarDatos(datos, producto);
        _contexto.Productos.Add(producto);
        await GuardarProveedoresAsync(producto, datos.Proveedores);

        // Lo que ya había en bodega entra como movimiento «Inicial», al costo escrito (sin pedido asociado).
        // Se guarda junto con el producto en la misma operación.
        if (datos.CantidadInicial > 0)
        {
            var inicial = ReglasInventario.RegistrarLlegada(producto, datos.CantidadInicial, fechaVencimiento: null,
                MotivoMovimiento.Inicial, valorPagado: null);
            inicial.UsuarioRegistroId = UsuarioId;
            _contexto.MovimientosInventario.Add(inicial);
        }
        await _contexto.SaveChangesAsync();

        return await ObtenerAsync(producto.Id, CancellationToken.None);
    }

    public async Task<ProductoDto> ActualizarAsync(int id, ProductoGuardarDto datos)
    {
        var producto = await BuscarActivoAsync(id);
        await ValidarDatosAsync(datos, idProductoActual: id);

        CopiarDatos(datos, producto);
        await GuardarProveedoresAsync(producto, datos.Proveedores);
        producto.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();

        return await ObtenerAsync(id, CancellationToken.None);
    }

    public async Task DesactivarAsync(int id)
    {
        var producto = await BuscarActivoAsync(id);

        producto.Activo = false;
        producto.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
    }

    // ---------------------------------------------------------------- Imagen (subida desde el equipo)

    // Fotos livianas: con 1 MB sobra para verse bien en la tabla y en la ficha del insumo.
    public const int TamanoMaximoImagenBytes = 1024 * 1024;
    private static readonly string[] TiposImagenPermitidos = [ImagenesSubidas.Jpg, ImagenesSubidas.Png];

    public async Task<ImagenesSubidas.Imagen> ObtenerImagenAsync(int id, CancellationToken cancelacion) =>
        await _contexto.ProductoImagenes.AsNoTracking()
            .Where(i => i.ProductoId == id)
            .Select(i => new ImagenesSubidas.Imagen(i.Imagen, i.TipoContenido))
            .FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException("La imagen del producto", id);

    public async Task<ProductoDto> GuardarImagenAsync(int id, IFormFile archivo)
    {
        var producto = await BuscarActivoAsync(id);
        var imagen = await ImagenesSubidas.LeerAsync(archivo, TamanoMaximoImagenBytes, TiposImagenPermitidos);
        var ahora = DateTime.Now;

        var guardada = await _contexto.ProductoImagenes.FindAsync(id);
        if (guardada is null)
        {
            guardada = new ProductoImagen { ProductoId = id };
            _contexto.ProductoImagenes.Add(guardada);
        }
        guardada.Imagen = imagen.Contenido;
        guardada.TipoContenido = imagen.TipoContenido;
        guardada.FechaActualizacion = ahora;

        // La tabla y la ficha siguen leyendo UrlImagen; la versión cambia con cada foto nueva (evita la caché vieja).
        producto.UrlImagen = $"/api/productos/{id}/imagen?v={ahora.Ticks}";
        producto.FechaModificacion = ahora;
        await _contexto.SaveChangesAsync();
        return await ObtenerAsync(id, CancellationToken.None);
    }

    public async Task<ProductoDto> QuitarImagenAsync(int id)
    {
        var producto = await BuscarActivoAsync(id);
        var guardada = await _contexto.ProductoImagenes.FindAsync(id);
        if (guardada is not null) _contexto.ProductoImagenes.Remove(guardada);
        producto.UrlImagen = null;
        producto.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
        return await ObtenerAsync(id, CancellationToken.None);
    }

    private IQueryable<Producto> Filtrar(ProductoFiltro filtro)
    {
        var consulta = _contexto.Productos.AsNoTracking().Where(p => p.Activo);

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            consulta = consulta.Where(p => p.Nombre.Contains(texto) || p.Codigo.Contains(texto));
        }

        if (filtro.CategoriaId.HasValue)
        {
            consulta = consulta.Where(p => p.CategoriaId == filtro.CategoriaId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            consulta = FiltrarPorEstado(consulta, filtro.Estado.Trim());
        }
        return consulta;
    }

    private static IQueryable<Producto> FiltrarPorEstado(IQueryable<Producto> consulta, string estado)
    {
        var fechaLimite = ReglasInventario.FechaLimiteVencimiento();

        return estado switch
        {
            ReglasInventario.Agotado => consulta.Where(p => p.StockActual == 0),
            ReglasInventario.PorVencer => consulta.Where(p => p.StockActual > 0 && p.FechaVencimiento <= fechaLimite),
            ReglasInventario.PorAgotarse => consulta.Where(p => p.StockActual > 0 && p.StockActual <= p.StockMinimo
                                                             && (p.FechaVencimiento == null || p.FechaVencimiento > fechaLimite)),
            ReglasInventario.Normal => consulta.Where(p => p.StockActual > p.StockMinimo
                                                        && (p.FechaVencimiento == null || p.FechaVencimiento > fechaLimite)),
            _ => throw new ReglaNegocioException(
                $"Estado '{estado}' no válido. Use: {ReglasInventario.Agotado}, {ReglasInventario.PorAgotarse}, {ReglasInventario.PorVencer} o {ReglasInventario.Normal}.")
        };
    }

    private async Task<Producto> BuscarActivoAsync(int id) =>
        await _contexto.Productos.FirstOrDefaultAsync(p => p.Id == id && p.Activo)
        ?? throw new RecursoNoEncontradoException(Recurso, id);

    private async Task ValidarDatosAsync(ProductoGuardarDto datos, int? idProductoActual)
    {
        var codigo = datos.Codigo.Trim();
        var codigoRepetido = await _contexto.Productos
            .AnyAsync(p => p.Codigo == codigo && p.Id != idProductoActual);
        if (codigoRepetido)
            throw new ConflictoException($"Ya existe un producto con el código {codigo}.");

        if (!await _contexto.Categorias.AnyAsync(c => c.Id == datos.CategoriaId && c.Activo))
            throw new ReglaNegocioException($"La categoría {datos.CategoriaId} no existe o está inactiva.");

        if (!await _contexto.UnidadesMedida.AnyAsync(u => u.Id == datos.UnidadMedidaId))
            throw new ReglaNegocioException($"La unidad de medida {datos.UnidadMedidaId} no existe.");

        var proveedores = datos.Proveedores.Select(p => p.ProveedorId).ToList();
        if (proveedores.Count != proveedores.Distinct().Count())
            throw new ReglaNegocioException("Un proveedor está dos veces en «Proveedores y precios». Deja una sola fila por proveedor.");
        if (await _contexto.Proveedores.CountAsync(p => proveedores.Contains(p.Id) && p.Activo) != proveedores.Count)
            throw new ReglaNegocioException("Uno de los proveedores no existe o está desactivado.");
        var unidades = datos.Proveedores.Select(p => p.UnidadCompraId).Distinct().ToList();
        if (await _contexto.UnidadesMedida.CountAsync(u => unidades.Contains(u.Id)) != unidades.Count)
            throw new ReglaNegocioException("Una de las unidades de compra no existe.");
    }

    /// <summary>
    /// Deja la lista de proveedores del insumo igual a la del formulario. Si se vende en la misma unidad de medida,
    /// trae 1. La fecha del precio cambia solo si cambió algo.
    /// </summary>
    private async Task GuardarProveedoresAsync(Producto producto, IReadOnlyList<PresentacionProveedorDto> filas)
    {
        var actuales = producto.Id == 0
            ? []
            : await _contexto.ProductosProveedores.Where(pp => pp.ProductoId == producto.Id).ToListAsync();
        _contexto.ProductosProveedores.RemoveRange(actuales.Where(a => filas.All(f => f.ProveedorId != a.ProveedorId)));

        var ahora = DateTime.Now;
        foreach (var fila in filas)
        {
            var factor = fila.UnidadCompraId == producto.UnidadMedidaId ? 1 : fila.FactorCompra;
            var guardada = actuales.FirstOrDefault(a => a.ProveedorId == fila.ProveedorId);
            if (guardada is null)
            {
                guardada = new ProductoProveedor { Producto = producto, ProveedorId = fila.ProveedorId };
                _contexto.ProductosProveedores.Add(guardada);
            }
            else if (guardada.UnidadCompraId == fila.UnidadCompraId && guardada.FactorCompra == factor && guardada.PrecioCompra == fila.PrecioCompra)
            {
                continue;
            }
            guardada.UnidadCompraId = fila.UnidadCompraId;
            guardada.FactorCompra = factor;
            guardada.PrecioCompra = fila.PrecioCompra;
            guardada.FechaActualizacion = ahora;
        }
    }

    private static void CopiarDatos(ProductoGuardarDto datos, Producto producto)
    {
        producto.Codigo = datos.Codigo.Trim().ToUpperInvariant();
        producto.Nombre = datos.Nombre.Trim();
        producto.Descripcion = datos.Descripcion?.Trim();
        producto.CategoriaId = datos.CategoriaId;
        producto.UnidadMedidaId = datos.UnidadMedidaId;
        producto.PrecioCompra = datos.PrecioCompra;
        producto.StockMinimo = datos.StockMinimo;
        producto.PrecioVenta = datos.PrecioVenta;
        producto.Ubicacion = datos.Ubicacion?.Trim();
        producto.FechaVencimiento = datos.FechaVencimiento;
    }
}
