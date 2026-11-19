using System.Linq.Expressions;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Pedidos;

/// <summary>
/// Pedidos a proveedores: se crean desde las alertas en la presentación del proveedor (bultos…) con su precio, y al
/// confirmar la llegada suman al stock en la unidad de medida del insumo.
/// </summary>
public class PedidoServicio : IPedidoServicio
{
    private const string Recurso = "El pedido";
    /// <summary>Diferencia aceptada entre el total escrito y precio × cantidad (redondeo de pesos).</summary>
    private const decimal ToleranciaTotal = 1m;
    /// <summary>Pedidos.PrecioUnitario guarda 2 decimales.</summary>
    private const int DecimalesPrecio = 2;
    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;

    public PedidoServicio(AlimiaDbContext contexto, IHttpContextAccessor http)
    {
        _contexto = contexto;
        _http = http;
    }

    private int UsuarioId => (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User.UsuarioId();

    public async Task<IReadOnlyList<PedidoDto>> ListarAsync(string? estado, CancellationToken cancelacion)
    {
        var consulta = _contexto.Pedidos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(estado))
        {
            if (!Enum.TryParse<EstadoPedido>(estado.Trim(), ignoreCase: true, out var estadoBuscado))
                throw new ReglaNegocioException($"Estado '{estado}' no válido. Use: {string.Join(", ", Enum.GetNames<EstadoPedido>())}.");
            consulta = consulta.Where(p => p.Estado == estadoBuscado);
        }

        // Los más antiguos primero: son los que llevan más tiempo esperando.
        return await consulta
            .OrderBy(p => p.FechaPedido)
            .Select(ADto)
            .ToListAsync(cancelacion);
    }

    public async Task<IReadOnlyList<ProveedorDeProductoDto>> ListarProveedoresAsync(int productoId, CancellationToken cancelacion)
    {
        if (!await _contexto.Productos.AnyAsync(p => p.Id == productoId && p.Activo, cancelacion))
            throw new RecursoNoEncontradoException("El producto", productoId);

        return await _contexto.ProductosProveedores.AsNoTracking()
            .Where(pp => pp.ProductoId == productoId && pp.Proveedor!.Activo)
            .OrderBy(pp => pp.Proveedor!.Nombre)
            .Select(pp => new ProveedorDeProductoDto(pp.ProveedorId, pp.Proveedor!.Nombre, pp.Proveedor.NombreContacto, pp.Proveedor.Telefono,
                pp.UnidadCompra!.Abreviatura, pp.FactorCompra, pp.PrecioCompra, pp.Producto!.UnidadMedida!.Abreviatura))
            .ToListAsync(cancelacion);
    }

    /// <summary>
    /// La cantidad viene en la presentación del proveedor y se guarda también en la unidad de medida. Si el precio
    /// cambió, queda en la lista del proveedor para la próxima vez.
    /// </summary>
    public async Task<PedidoDto> CrearAsync(CrearPedidoDto datos)
    {
        if (!await _contexto.Productos.AnyAsync(p => p.Id == datos.ProductoId && p.Activo))
            throw new RecursoNoEncontradoException("El producto", datos.ProductoId);
        var presentacion = await _contexto.ProductosProveedores.FirstOrDefaultAsync(pp =>
                               pp.ProductoId == datos.ProductoId && pp.ProveedorId == datos.ProveedorId && pp.Proveedor!.Activo)
                           ?? throw new ReglaNegocioException("Ese proveedor no surte este insumo.");
        var precio = datos.PrecioUnitario!.Value;
        var total = datos.ValorTotal!.Value;
        if (Math.Abs(precio * datos.Cantidad - total) > ToleranciaTotal)
            throw new ReglaNegocioException("El precio por unidad y el valor total no cuadran con la cantidad. Revísalos.");

        if (presentacion.PrecioCompra != precio)
        {
            presentacion.PrecioCompra = precio;
            presentacion.FechaActualizacion = DateTime.Now;
        }
        var pedido = new Pedido
        {
            ProductoId = datos.ProductoId,
            ProveedorId = datos.ProveedorId,
            Cantidad = datos.Cantidad * presentacion.FactorCompra,
            UnidadCompraId = presentacion.UnidadCompraId,
            FactorCompra = presentacion.FactorCompra,
            CantidadCompra = datos.Cantidad,
            PrecioUnitario = precio,
            ValorTotal = total,
            Estado = EstadoPedido.Pendiente,
            FechaPedido = DateTime.Now,
            UsuarioRegistroId = UsuarioId
        };
        _contexto.Pedidos.Add(pedido);
        await _contexto.SaveChangesAsync();

        return await ObtenerAsync(pedido.Id);
    }

    /// <summary>
    /// Marca el pedido como recibido, suma la cantidad al stock y deja el movimiento de compra, todo junto.
    /// El valor es el que escribió quien pidió, o el de la factura si quien recibe lo corrige: con él se actualiza el
    /// costo del insumo (los pedidos sin valor, al costo de hoy) y queda la deuda con el proveedor.
    /// </summary>
    public async Task<PedidoDto> ConfirmarLlegadaAsync(int id, DateOnly? fechaVencimiento = null, decimal? valorTotal = null)
    {
        var pedido = await _contexto.Pedidos.Include(p => p.Producto).FirstOrDefaultAsync(p => p.Id == id)
                     ?? throw new RecursoNoEncontradoException(Recurso, id);
        if (pedido.Estado != EstadoPedido.Pendiente)
            throw new ConflictoException($"El pedido ya está {pedido.Estado.ToString().ToLowerInvariant()}.");
        if (valorTotal is { } valor && valor != pedido.ValorTotal)
        {
            pedido.ValorTotal = valor;
            if (pedido.CantidadCompra is > 0 and var cantidadCompra)
                pedido.PrecioUnitario = Math.Round(valor / cantidadCompra, DecimalesPrecio);
        }

        var llegada = ReglasInventario.RegistrarLlegada(pedido.Producto!, pedido.Cantidad, fechaVencimiento, MotivoMovimiento.Compra, pedido.ValorTotal);
        llegada.PedidoId = pedido.Id;
        llegada.ProveedorId = pedido.ProveedorId;
        llegada.UsuarioRegistroId = UsuarioId;
        pedido.Estado = EstadoPedido.Recibido;
        pedido.FechaRecepcion = llegada.FechaMovimiento;
        // Desde que llega se le debe al proveedor; se paga en Caja › Por pagar.
        pedido.PorPagar = pedido.ValorTotal > 0;
        _contexto.MovimientosInventario.Add(llegada);
        // Un solo SaveChanges: el pedido, las existencias y el movimiento se guardan juntos o nada.
        await _contexto.SaveChangesAsync();

        return await ObtenerAsync(id);
    }

    private async Task<PedidoDto> ObtenerAsync(int id) =>
        await _contexto.Pedidos.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(ADto)
            .FirstOrDefaultAsync()
        ?? throw new RecursoNoEncontradoException(Recurso, id);

    private static readonly Expression<Func<Pedido, PedidoDto>> ADto = p => new PedidoDto(
        p.Id, p.ProductoId, p.Producto!.Nombre, p.Producto.UnidadMedida!.Abreviatura,
        p.ProveedorId, p.Proveedor!.Nombre, p.Cantidad, p.CantidadCompra, p.UnidadCompra!.Abreviatura,
        p.Estado, p.FechaPedido, p.FechaRecepcion, p.ValorTotal);
}
