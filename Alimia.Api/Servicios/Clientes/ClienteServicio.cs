using System.Linq.Expressions;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Clientes;

/// <summary>
/// Clientes y listas de precios. Lo crea y cambia el administrador (la API lo exige). Desactivar no borra: lo vendido
/// sigue en el historial.
/// </summary>
public class ClienteServicio : IClienteServicio
{
    private const string RecursoCliente = "El cliente";
    private const string RecursoLista = "La lista de precios";
    private readonly AlimiaDbContext _contexto;

    public ClienteServicio(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    // ---------------------------------------------------------------- Clientes
    public async Task<IReadOnlyList<ClienteDto>> ListarAsync(CancellationToken cancelacion) =>
        await ClientesActivos().OrderBy(c => c.Nombre).Select(ClienteADto).ToListAsync(cancelacion);

    public async Task<ClienteDto> ObtenerAsync(int id, CancellationToken cancelacion) =>
        await ClientesActivos().Where(c => c.Id == id).Select(ClienteADto).FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException(RecursoCliente, id);

    public async Task<ClienteDto> CrearAsync(ClienteGuardarDto datos)
    {
        var cliente = new Cliente();
        await CopiarDatosAsync(datos, cliente);
        _contexto.Clientes.Add(cliente);
        await _contexto.SaveChangesAsync();
        return await ObtenerAsync(cliente.Id, CancellationToken.None);
    }

    public async Task<ClienteDto> ActualizarAsync(int id, ClienteGuardarDto datos)
    {
        var cliente = await _contexto.Clientes.FirstOrDefaultAsync(c => c.Id == id && c.Activo)
            ?? throw new RecursoNoEncontradoException(RecursoCliente, id);
        await CopiarDatosAsync(datos, cliente);
        cliente.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
        return await ObtenerAsync(id, CancellationToken.None);
    }

    public async Task DesactivarAsync(int id)
    {
        var cliente = await _contexto.Clientes.FirstOrDefaultAsync(c => c.Id == id && c.Activo)
            ?? throw new RecursoNoEncontradoException(RecursoCliente, id);
        cliente.Activo = false;
        cliente.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
    }

    private IQueryable<Cliente> ClientesActivos() => _contexto.Clientes.AsNoTracking().Where(c => c.Activo);

    private static readonly Expression<Func<Cliente, ClienteDto>> ClienteADto = c => new ClienteDto(
        c.Id, c.Nombre, c.Documento, c.NombreContacto, c.Telefono, c.Direccion, c.ListaPrecioId,
        c.ListaPrecio == null ? null : c.ListaPrecio.Nombre);

    private async Task CopiarDatosAsync(ClienteGuardarDto datos, Cliente cliente)
    {
        var documento = Limpiar(datos.Documento);
        if (documento is not null && await _contexto.Clientes.AnyAsync(c => c.Documento == documento && c.Id != cliente.Id))
            throw new ConflictoException($"Ya existe un cliente con el NIT o cédula {documento}.");
        if (datos.ListaPrecioId is { } listaId && !await _contexto.ListasPrecios.AnyAsync(l => l.Id == listaId && l.Activo))
            throw new RecursoNoEncontradoException(RecursoLista, listaId);

        cliente.Nombre = datos.Nombre.Trim();
        cliente.Documento = documento;
        cliente.NombreContacto = Limpiar(datos.NombreContacto);
        cliente.Telefono = Limpiar(datos.Telefono);
        cliente.Direccion = Limpiar(datos.Direccion);
        cliente.ListaPrecioId = datos.ListaPrecioId;
    }

    // ---------------------------------------------------------------- Listas de precios
    public async Task<IReadOnlyList<ListaPrecioDto>> ListarListasAsync(CancellationToken cancelacion) =>
        await ListasActivas().OrderBy(l => l.Nombre).Select(ListaADto).ToListAsync(cancelacion);

    public async Task<ListaPrecioDetalleDto> ObtenerListaAsync(int? id, CancellationToken cancelacion)
    {
        var lista = id is { } listaId
            ? await ListasActivas().Where(l => l.Id == listaId)
                  .Select(l => new { l.Nombre, l.Descuento, Especiales = l.Especiales.Select(e => new { e.ReferenciaId, e.Precio }).ToList() })
                  .FirstOrDefaultAsync(cancelacion)
              ?? throw new RecursoNoEncontradoException(RecursoLista, listaId)
            : null;
        var especiales = lista?.Especiales.ToDictionary(e => e.ReferenciaId, e => e.Precio) ?? [];
        var descuento = lista?.Descuento ?? 0;

        var referencias = await _contexto.Referencias.AsNoTracking().Where(r => r.Activo).OrderBy(r => r.Nombre)
            .Select(r => new { r.Id, r.Codigo, r.Nombre, r.PrecioVenta }).ToListAsync(cancelacion);
        var precios = referencias.Select(r =>
        {
            decimal? especial = especiales.TryGetValue(r.Id, out var precio) ? precio : null;
            return new PrecioReferenciaDto(r.Id, r.Codigo, r.Nombre, r.PrecioVenta, especial,
                ReglasPrecios.Precio(r.PrecioVenta, descuento, especial));
        }).ToList();

        return new ListaPrecioDetalleDto(id, lista?.Nombre ?? string.Empty, descuento, precios);
    }

    public async Task<ListaPrecioDto> CrearListaAsync(ListaPrecioGuardarDto datos)
    {
        var lista = new ListaPrecio();
        await CopiarDatosAsync(datos, lista);
        _contexto.ListasPrecios.Add(lista);
        await _contexto.SaveChangesAsync();
        return await ObtenerResumenAsync(lista.Id);
    }

    public async Task<ListaPrecioDto> ActualizarListaAsync(int id, ListaPrecioGuardarDto datos)
    {
        var lista = await _contexto.ListasPrecios.Include(l => l.Especiales).FirstOrDefaultAsync(l => l.Id == id && l.Activo)
            ?? throw new RecursoNoEncontradoException(RecursoLista, id);
        await CopiarDatosAsync(datos, lista);
        lista.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
        return await ObtenerResumenAsync(id);
    }

    /// <summary>No se puede mientras algún cliente la use: primero se le cambia la lista.</summary>
    public async Task DesactivarListaAsync(int id)
    {
        var lista = await _contexto.ListasPrecios.FirstOrDefaultAsync(l => l.Id == id && l.Activo)
            ?? throw new RecursoNoEncontradoException(RecursoLista, id);
        var clientes = await _contexto.Clientes.CountAsync(c => c.ListaPrecioId == id && c.Activo);
        if (clientes > 0)
            throw new ConflictoException($"{lista.Nombre} la usan {clientes} cliente(s). Cámbiales la lista antes de desactivarla.");
        lista.Activo = false;
        lista.FechaModificacion = DateTime.Now;
        await _contexto.SaveChangesAsync();
    }

    private IQueryable<ListaPrecio> ListasActivas() => _contexto.ListasPrecios.AsNoTracking().Where(l => l.Activo);

    private static readonly Expression<Func<ListaPrecio, ListaPrecioDto>> ListaADto = l => new ListaPrecioDto(
        l.Id, l.Nombre, l.Descuento, l.Especiales.Count(e => e.Referencia!.Activo), l.Clientes.Count(c => c.Activo));

    private async Task<ListaPrecioDto> ObtenerResumenAsync(int id) =>
        await ListasActivas().Where(l => l.Id == id).Select(ListaADto).FirstAsync();

    private async Task CopiarDatosAsync(ListaPrecioGuardarDto datos, ListaPrecio lista)
    {
        var nombre = datos.Nombre.Trim();
        if (await _contexto.ListasPrecios.AnyAsync(l => l.Nombre == nombre && l.Id != lista.Id))
            throw new ConflictoException($"Ya existe una lista de precios llamada {nombre}.");
        if (datos.Especiales.GroupBy(e => e.ReferenciaId).Any(g => g.Count() > 1))
            throw new ReglaNegocioException("Una referencia está repetida en los precios especiales.");
        var ids = datos.Especiales.Select(e => e.ReferenciaId).ToList();
        if (await _contexto.Referencias.CountAsync(r => ids.Contains(r.Id) && r.Activo) != ids.Count)
            throw new ReglaNegocioException("Alguna referencia de los precios especiales ya no existe. Recarga la página.");

        lista.Nombre = nombre;
        lista.Descuento = datos.Descuento;
        // Las relaciones no borran en cascada: lo que se quita se borra a mano.
        foreach (var quitado in lista.Especiales.Where(e => !ids.Contains(e.ReferenciaId)).ToList())
        {
            lista.Especiales.Remove(quitado);
            _contexto.PreciosEspeciales.Remove(quitado);
        }
        foreach (var especial in datos.Especiales)
        {
            var guardado = lista.Especiales.FirstOrDefault(e => e.ReferenciaId == especial.ReferenciaId);
            if (guardado is null) lista.Especiales.Add(new PrecioEspecial { ReferenciaId = especial.ReferenciaId, Precio = especial.Precio });
            else guardado.Precio = especial.Precio;
        }
    }

    private static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
