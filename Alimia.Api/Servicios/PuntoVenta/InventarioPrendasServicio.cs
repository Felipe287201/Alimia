using System.Globalization;
using System.Text;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>
/// La pestaña Inventario del Punto de venta: la hoja de cálculo de la tienda, que se llena sola con ventas y entradas.
/// Buscar, filtrar, ordenar, descargar para Excel, cambiar nombre y precio, e imprimir etiquetas de muchas a la vez.
/// </summary>
public class InventarioPrendasServicio : IInventarioPrendasServicio
{
    public const int EtiquetasMaximas = 500;
    // Excel en español separa las columnas con punto y coma y lee los decimales con coma.
    private const char SeparadorExcel = ';';
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    private readonly AlimiaDbContext _contexto;

    public InventarioPrendasServicio(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<InventarioPrendasDto> ListarAsync(InventarioFiltro filtro, CancellationToken cancelacion)
    {
        var hoy = DateTime.Today;
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var consulta = Filtrar(_contexto.Productos.AsNoTracking(), filtro);
        var filas = await consulta.Select(p => new FilaPrendaDto(p.Id, p.CodigoBarras ?? p.Codigo, p.Nombre, p.Talla, p.CategoriaId,
                p.Categoria!.Nombre, p.PrecioCompra, p.PrecioVenta, p.StockActual,
                _contexto.VentasProductos.Where(l => l.ProductoId == p.Id && !l.Venta!.Anulada && l.Venta.FechaVenta >= inicioMes)
                    .Sum(l => (decimal?)(l.Cantidad - l.CantidadDevuelta)) ?? 0))
            .ToListAsync(cancelacion);
        return new InventarioPrendasDto(Ordenar(filas, filtro), filtro);
    }

    /// <summary>Las prendas activas que deja ver el filtro de la tabla.</summary>
    private static IQueryable<Producto> Filtrar(IQueryable<Producto> productos, InventarioFiltro filtro)
    {
        var consulta = productos.Where(p => p.Activo);
        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            consulta = consulta.Where(p => p.Nombre.Contains(texto) || p.Codigo.Contains(texto) || p.CodigoBarras!.Contains(texto));
        }
        if (filtro.CategoriaId is { } categoriaId) consulta = consulta.Where(p => p.CategoriaId == categoriaId);
        if (Tallas.Limpiar(filtro.Talla) is { } talla) consulta = consulta.Where(p => p.Talla == talla);
        if (filtro.Pocas) consulta = consulta.Where(p => p.StockActual <= FilaPrendaDto.UmbralPocas);
        return consulta;
    }

    /// <summary>Las tallas que ya usa la tienda: para el filtro y para sugerirlas al escribir.</summary>
    public async Task<IReadOnlyList<string>> ListarTallasAsync(CancellationToken cancelacion) =>
        await _contexto.Productos.AsNoTracking().Where(p => p.Activo && p.Talla != null)
            .Select(p => p.Talla!).Distinct().OrderBy(t => t).ToListAsync(cancelacion);

    private static IReadOnlyList<FilaPrendaDto> Ordenar(IEnumerable<FilaPrendaDto> filas, InventarioFiltro filtro)
    {
        Func<FilaPrendaDto, object?> clave = filtro.Orden switch
        {
            OrdenInventario.Talla => f => f.Talla,
            OrdenInventario.Categoria => f => f.Categoria,
            OrdenInventario.Costo => f => f.Costo,
            OrdenInventario.Precio => f => f.Precio,
            OrdenInventario.Hay => f => f.Hay,
            OrdenInventario.Vendidas => f => f.VendidasMes,
            OrdenInventario.Valor => f => f.Valor,
            _ => f => f.Nombre
        };
        var ordenadas = filtro.Descendente ? filas.OrderByDescending(clave) : filas.OrderBy(clave);
        return ordenadas.ThenBy(f => f.Nombre).ToList();
    }

    /// <summary>La misma tabla en un archivo que Excel abre directo (CSV con tildes y separador de Excel en español).</summary>
    public async Task<byte[]> DescargarAsync(InventarioFiltro filtro, CancellationToken cancelacion)
    {
        var tabla = await ListarAsync(filtro, cancelacion);
        var texto = new StringBuilder();
        Linea(texto, "Código", "Prenda", "Talla", "Categoría", "Costo", "Precio", "Hay", "Vendidas este mes", "Valor en tienda");
        foreach (var f in tabla.Filas)
            Linea(texto, f.Codigo, f.Nombre, f.Talla ?? "", f.Categoria, Numero(f.Costo), f.Precio is { } precio ? Numero(precio) : "",
                Numero(f.Hay), Numero(f.VendidasMes), Numero(f.Valor));
        Linea(texto, "", "TOTAL", "", "", "", "", Numero(tabla.TotalHay), Numero(tabla.TotalVendidas), Numero(tabla.TotalValor));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(texto.ToString())).ToArray();
    }

    private static string Numero(decimal valor) => valor.ToString("0.##", Colombia);

    private static void Linea(StringBuilder texto, params string[] celdas) =>
        texto.AppendLine(string.Join(SeparadorExcel, celdas.Select(c => c.Contains(SeparadorExcel) || c.Contains('"') ? $"\"{c.Replace("\"", "\"\"")}\"" : c)));

    /// <summary>Nombre, talla, categoría y precios. Las existencias no: esas cambian con ventas y entradas (quedan registradas).</summary>
    public async Task EditarAsync(int id, EditarPrendaDto datos)
    {
        var producto = await _contexto.Productos.FirstOrDefaultAsync(p => p.Id == id && p.Activo)
                       ?? throw new RecursoNoEncontradoException("La prenda", id);
        producto.Nombre = datos.Nombre.Trim();
        producto.Talla = Tallas.Limpiar(datos.Talla);
        producto.CategoriaId = await Categorias.IdAsync(_contexto, datos.Categoria);
        producto.PrecioVenta = datos.PrecioVenta;
        if (datos.Costo is { } costo) producto.PrecioCompra = costo;
        producto.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<OpcionCategoriaDto>> ListarCategoriasAsync(CancellationToken cancelacion) =>
        await _contexto.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre)
            .Select(c => new OpcionCategoriaDto(c.Id, c.Nombre)).ToListAsync(cancelacion);

    // ---------------------------------------------------------------- Categorías (cada tienda arma las suyas)

    public async Task<IReadOnlyList<CategoriaPrendasDto>> ListarCategoriasConPrendasAsync(CancellationToken cancelacion) =>
        await _contexto.Categorias.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre)
            .Select(c => new CategoriaPrendasDto(c.Id, c.Nombre, c.Productos.Count(p => p.Activo))).ToListAsync(cancelacion);

    /// <summary>Si ya existió y se desactivó, vuelve.</summary>
    public async Task CrearCategoriaAsync(NombreCategoriaDto datos)
    {
        var nombre = datos.Nombre.Trim();
        if (await _contexto.Categorias.AnyAsync(c => c.Nombre == nombre && c.Activo))
            throw new ConflictoException($"Ya existe la categoría {nombre}.");
        await Categorias.IdAsync(_contexto, nombre);
    }

    public async Task RenombrarCategoriaAsync(int id, NombreCategoriaDto datos)
    {
        var categoria = await CategoriaActivaAsync(id);
        var nombre = datos.Nombre.Trim();
        if (await _contexto.Categorias.AnyAsync(c => c.Nombre == nombre && c.Id != id))
            throw new ConflictoException($"Ya existe una categoría llamada {nombre} (activa o desactivada).");
        categoria.Nombre = nombre;
        await _contexto.SaveChangesAsync();
    }

    /// <summary>No se borra (las ventas viejas la nombran); solo deja de salir. Con prendas activas no se puede.</summary>
    public async Task DesactivarCategoriaAsync(int id)
    {
        var categoria = await CategoriaActivaAsync(id);
        var prendas = await _contexto.Productos.CountAsync(p => p.CategoriaId == id && p.Activo);
        if (prendas > 0)
            throw new ConflictoException($"{categoria.Nombre} tiene {prendas} prenda(s). Cámbiales la categoría con ✏️ en la tabla primero.");
        categoria.Activo = false;
        await _contexto.SaveChangesAsync();
    }

    private async Task<Categoria> CategoriaActivaAsync(int id) =>
        await _contexto.Categorias.FirstOrDefaultAsync(c => c.Id == id && c.Activo) ?? throw new RecursoNoEncontradoException("La categoría", id);

    // ---------------------------------------------------------------- Etiquetas

    public async Task<EtiquetasDto> EtiquetasAsync(int productoId, int cantidad)
    {
        if (cantidad is < 1 or > EtiquetasMaximas)
            throw new ReglaNegocioException($"Se imprimen de 1 a {EtiquetasMaximas} etiquetas a la vez.");
        var producto = await _contexto.Productos.FirstOrDefaultAsync(p => p.Id == productoId && p.Activo)
                       ?? throw new RecursoNoEncontradoException("La prenda", productoId);
        return await ArmarAsync([producto], _ => cantidad);
    }

    public async Task<EtiquetasDto> EtiquetasDeExistenciasAsync() =>
        await EtiquetasDeAsync(_contexto.Productos.Where(p => p.Activo && p.StockActual > 0), p => (int)Math.Ceiling(p.StockActual));

    /// <summary>Si se marcó una agotada, sale una para tenerla.</summary>
    public async Task<EtiquetasDto> EtiquetasDeMarcadasAsync(IReadOnlyList<int> ids) =>
        await EtiquetasDeAsync(_contexto.Productos.Where(p => p.Activo && ids.Contains(p.Id)), p => Math.Max(1, (int)Math.Ceiling(p.StockActual)));

    private async Task<EtiquetasDto> EtiquetasDeAsync(IQueryable<Producto> consulta, Func<Producto, int> cantidad)
    {
        var productos = await consulta.OrderBy(p => p.Nombre).ToListAsync();
        if (productos.Count == 0) throw new ReglaNegocioException("No hay prendas para etiquetar.");
        var total = productos.Sum(cantidad);
        if (total > EtiquetasMaximas)
            throw new ReglaNegocioException($"Serían {total} etiquetas; se imprimen hasta {EtiquetasMaximas} a la vez. Marca menos prendas o filtra por categoría.");
        return await ArmarAsync(productos, cantidad);
    }

    /// <summary>La primera vez que se imprimen, las prendas reciben su código.</summary>
    private async Task<EtiquetasDto> ArmarAsync(IReadOnlyList<Producto> productos, Func<Producto, int> cantidad)
    {
        await CodigosBarras.AsignarAsync(_contexto, productos);
        await _contexto.SaveChangesAsync();
        var empresaId = _contexto.EmpresaActual;
        var empresa = await _contexto.Empresas.AsNoTracking().Where(e => e.Id == empresaId).Select(e => e.Nombre).FirstAsync();
        return new EtiquetasDto(empresa, productos.Select(p => new EtiquetaPrendaDto(Tallas.ConNombre(p.Nombre, p.Talla), p.CodigoBarras!, p.PrecioVenta, cantidad(p))).ToList());
    }
}
