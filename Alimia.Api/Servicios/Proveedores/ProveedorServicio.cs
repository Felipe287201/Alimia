using System.Linq.Expressions;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Proveedores;

/// <summary>
/// Proveedores de la empresa (Inventario › Proveedores). Qué insumo vende cada uno y a qué precio se define en el
/// formulario del insumo. Desactivar no borra: sus pedidos y compras siguen en el historial.
/// </summary>
public class ProveedorServicio : IProveedorServicio
{
    private const string Recurso = "El proveedor";
    private readonly AlimiaDbContext _contexto;

    public ProveedorServicio(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<ProveedorDto>> ListarAsync(CancellationToken cancelacion) =>
        await Activos().OrderBy(p => p.Nombre).Select(ADto).ToListAsync(cancelacion);

    public async Task<ProveedorDto> ObtenerAsync(int id, CancellationToken cancelacion) =>
        await Activos().Where(p => p.Id == id).Select(ADto).FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException(Recurso, id);

    public async Task<ProveedorDto> CrearAsync(ProveedorGuardarDto datos)
    {
        var proveedor = new Proveedor();
        await CopiarDatosAsync(datos, proveedor);
        _contexto.Proveedores.Add(proveedor);
        await _contexto.SaveChangesAsync();
        return await ObtenerAsync(proveedor.Id, CancellationToken.None);
    }

    public async Task<ProveedorDto> ActualizarAsync(int id, ProveedorGuardarDto datos)
    {
        var proveedor = await BuscarActivoAsync(id);
        await CopiarDatosAsync(datos, proveedor);
        await _contexto.SaveChangesAsync();
        return await ObtenerAsync(id, CancellationToken.None);
    }

    /// <summary>Deja de aparecer para pedir y en las listas de los insumos; no se puede si tiene pedidos por llegar.</summary>
    public async Task DesactivarAsync(int id)
    {
        var proveedor = await BuscarActivoAsync(id);
        if (await _contexto.Pedidos.AnyAsync(p => p.ProveedorId == id && p.Estado == EstadoPedido.Pendiente))
            throw new ConflictoException($"{proveedor.Nombre} tiene pedidos por llegar. Confírmalos antes de desactivarlo.");
        proveedor.Activo = false;
        await _contexto.SaveChangesAsync();
    }

    private IQueryable<Proveedor> Activos() => _contexto.Proveedores.AsNoTracking().Where(p => p.Activo);

    private static readonly Expression<Func<Proveedor, ProveedorDto>> ADto = p => new ProveedorDto(
        p.Id, p.Nit, p.Nombre, p.NombreContacto, p.Telefono, p.CorreoElectronico, p.Direccion,
        p.ProductosProveedores.Count(pp => pp.Producto!.Activo));

    private async Task<Proveedor> BuscarActivoAsync(int id) =>
        await _contexto.Proveedores.FirstOrDefaultAsync(p => p.Id == id && p.Activo)
        ?? throw new RecursoNoEncontradoException(Recurso, id);

    private async Task CopiarDatosAsync(ProveedorGuardarDto datos, Proveedor proveedor)
    {
        var nit = datos.Nit.Trim();
        if (await _contexto.Proveedores.AnyAsync(p => p.Nit == nit && p.Id != proveedor.Id))
            throw new ConflictoException($"Ya existe un proveedor con el NIT {nit}.");

        proveedor.Nit = nit;
        proveedor.Nombre = datos.Nombre.Trim();
        proveedor.NombreContacto = Limpiar(datos.NombreContacto);
        proveedor.Telefono = Limpiar(datos.Telefono);
        proveedor.CorreoElectronico = Limpiar(datos.CorreoElectronico);
        proveedor.Direccion = Limpiar(datos.Direccion);
    }

    private static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
