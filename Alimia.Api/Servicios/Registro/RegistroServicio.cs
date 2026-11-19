using System.Security.Claims;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Registro;

/// <summary>
/// Registro de lo que entra y sale de la bodega, lo hace cualquier empleado. Cada movimiento cambia las
/// existencias y queda con quién lo registró; analizarlo (alertas, consumo, pedidos) es del Inventario.
/// </summary>
public class RegistroServicio : IRegistroServicio
{
    private const string Recurso = "El insumo";
    private const int SugerenciasMaximas = 8;
    /// <summary>ProductosProveedores.PrecioCompra guarda 2 decimales.</summary>
    private const int DecimalesPrecio = 2;

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;

    public RegistroServicio(AlimiaDbContext contexto, IHttpContextAccessor http)
    {
        _contexto = contexto;
        _http = http;
    }

    private ClaimsPrincipal Usuario =>
        (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User;
    private int UsuarioId => Usuario.UsuarioId();

    /// <summary>Compras directas: quien supervisa siempre; los empleados, si el administrador les dio el permiso.</summary>
    public async Task<bool> PuedeComprarAsync(CancellationToken cancelacion) =>
        Usuario.NivelAcceso() >= NivelesAcceso.Supervisor
        || await _contexto.Usuarios.AnyAsync(u => u.Id == UsuarioId && u.PuedeComprar, cancelacion);

    public async Task<InsumosRegistroDto> BuscarInsumosAsync(string? buscar, CancellationToken cancelacion)
    {
        var consulta = _contexto.Productos.AsNoTracking().Where(p => p.Activo);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim();
            consulta = consulta.Where(p => p.Nombre.Contains(texto) || p.Codigo.Contains(texto));
        }

        var total = await consulta.CountAsync(cancelacion);
        var elementos = await consulta
            .OrderBy(p => p.Nombre)
            .Take(SugerenciasMaximas)
            .Select(p => new InsumoRegistroDto(p.Id, p.Codigo, p.Nombre, p.UnidadMedida!.Abreviatura))
            .ToListAsync(cancelacion);
        return new InsumosRegistroDto(elementos, total);
    }

    /// <summary>
    /// Lo que llega se guarda en la unidad de medida. En una compra a un proveedor de la lista, la cantidad viene en su
    /// presentación (bultos…) y se convierte; si se dijo cuánto se pagó, ese precio queda en su lista.
    /// </summary>
    public async Task<MovimientoRegistradoDto> RegistrarEntradaAsync(RegistrarEntradaDto datos)
    {
        ReglasInventario.ValidarMotivo(datos.Motivo, ReglasInventario.MotivosEntrada);
        var esCompra = datos.Motivo == MotivoMovimiento.Compra;
        if (esCompra && !await PuedeComprarAsync(CancellationToken.None))
            throw new AccesoDenegadoException("No tienes permiso para registrar compras. Pídeselo al administrador.");
        var producto = await BuscarActivoAsync(datos.ProductoId);
        // Solo una compra tiene valor pagado y proveedor: lo que vuelve (devolución) entra al costo de hoy.
        var valorPagado = esCompra ? datos.ValorPagado : null;
        var cantidad = datos.Cantidad;
        int? proveedorId = null;
        if (esCompra && datos.ProveedorId is { } idProveedor)
        {
            var presentacion = await _contexto.ProductosProveedores.FirstOrDefaultAsync(pp =>
                                   pp.ProductoId == producto.Id && pp.ProveedorId == idProveedor && pp.Proveedor!.Activo)
                               ?? throw new ReglaNegocioException("Ese proveedor no surte este insumo.");
            cantidad *= presentacion.FactorCompra;
            proveedorId = idProveedor;
            if (valorPagado is { } valor && presentacion.PrecioCompra != valor / datos.Cantidad)
            {
                presentacion.PrecioCompra = Math.Round(valor / datos.Cantidad, DecimalesPrecio);
                presentacion.FechaActualizacion = DateTime.Now;
            }
        }

        var llegada = ReglasInventario.RegistrarLlegada(producto, cantidad, datos.FechaVencimiento, datos.Motivo, valorPagado);
        llegada.ProveedorId = proveedorId;
        await GuardarAsync(llegada);
        return new MovimientoRegistradoDto(producto.Nombre, cantidad, producto.UnidadMedida!.Abreviatura);
    }

    public async Task<MovimientoRegistradoDto> RegistrarSalidaAsync(RegistrarSalidaDto datos)
    {
        ReglasInventario.ValidarMotivo(datos.Motivo, ReglasInventario.MotivosSalida);
        var producto = await BuscarActivoAsync(datos.ProductoId);
        await GuardarAsync(ReglasInventario.RegistrarRetiro(producto, datos.Cantidad, datos.Motivo));
        return new MovimientoRegistradoDto(producto.Nombre, datos.Cantidad, producto.UnidadMedida!.Abreviatura);
    }

    /// <summary>Conteo físico: las existencias quedan en lo contado y la diferencia, como ajuste con quién y cuándo.</summary>
    public async Task<ConteoRegistradoDto> RegistrarConteoAsync(RegistrarConteoDto datos)
    {
        var producto = await BuscarActivoAsync(datos.ProductoId);
        var sistema = producto.StockActual;
        if (ReglasInventario.RegistrarConteo(producto, datos.CantidadContada) is { } ajuste)
            await GuardarAsync(ajuste);
        return new ConteoRegistradoDto(producto.Nombre, sistema, datos.CantidadContada, producto.UnidadMedida!.Abreviatura);
    }

    private async Task<Producto> BuscarActivoAsync(int id) =>
        await _contexto.Productos.Include(p => p.UnidadMedida).FirstOrDefaultAsync(p => p.Id == id && p.Activo)
        ?? throw new RecursoNoEncontradoException(Recurso, id);

    private async Task GuardarAsync(MovimientoInventario movimiento)
    {
        movimiento.UsuarioRegistroId = UsuarioId;
        _contexto.MovimientosInventario.Add(movimiento);
        await _contexto.SaveChangesAsync();
    }
}
