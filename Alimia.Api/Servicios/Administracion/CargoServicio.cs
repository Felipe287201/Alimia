using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Administracion;

/// <summary>
/// Cargos (Mesero, Cajero, Operario…): qué hace cada persona, se elige al crear o editar su usuario. Los crea el
/// administrador (la API lo exige). El de Desarrollador no se toca desde aquí. Desactivar no borra: si se vuelve a
/// crear con el mismo nombre, se reactiva.
/// </summary>
public class CargoServicio : ICargoServicio
{
    private const string RecursoCargo = "El cargo";

    private readonly AlimiaDbContext _contexto;

    public CargoServicio(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <summary>Los que se manejan desde la app: todos menos el de Desarrollador.</summary>
    private IQueryable<Cargo> Editables() =>
        _contexto.Cargos.Where(c => c.RolSugerido == null || c.RolSugerido.NivelAcceso < NivelesAcceso.Desarrollador);

    public async Task<IReadOnlyList<CargoDto>> ListarAsync(CancellationToken cancelacion) =>
        await Editables().AsNoTracking().Where(c => c.Activo).OrderBy(c => c.Nombre)
            .Select(c => new CargoDto(c.Id, c.Nombre, c.Descripcion, c.Usuarios.Count(u => u.Activo)))
            .ToListAsync(cancelacion);

    public async Task<CargoDto> ObtenerAsync(int id, CancellationToken cancelacion) =>
        await Editables().AsNoTracking().Where(c => c.Id == id && c.Activo)
            .Select(c => new CargoDto(c.Id, c.Nombre, c.Descripcion, 0)).FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException(RecursoCargo, id);

    public async Task CrearAsync(CargoGuardarDto datos)
    {
        var nombre = datos.Nombre.Trim();
        var cargo = await _contexto.Cargos.FirstOrDefaultAsync(c => c.Nombre == nombre);
        if (cargo is { Activo: true }) throw new ConflictoException($"Ya existe el cargo {nombre}.");
        if (cargo is null) _contexto.Cargos.Add(cargo = new Cargo { Nombre = nombre });
        else if (!await Editables().AnyAsync(c => c.Id == cargo.Id)) throw new ConflictoException($"El nombre {nombre} está reservado.");
        cargo.Activo = true;
        cargo.Descripcion = Limpiar(datos.Descripcion);
        await _contexto.SaveChangesAsync();
    }

    public async Task ActualizarAsync(int id, CargoGuardarDto datos)
    {
        var cargo = await Editables().FirstOrDefaultAsync(c => c.Id == id && c.Activo)
                    ?? throw new RecursoNoEncontradoException(RecursoCargo, id);
        var nombre = datos.Nombre.Trim();
        if (await _contexto.Cargos.AnyAsync(c => c.Nombre == nombre && c.Id != id))
            throw new ConflictoException($"Ya existe un cargo llamado {nombre} (activo o desactivado).");
        cargo.Nombre = nombre;
        cargo.Descripcion = Limpiar(datos.Descripcion);
        await _contexto.SaveChangesAsync();
    }

    /// <summary>No se puede mientras alguien activo lo tenga: primero se le cambia el cargo en Usuarios.</summary>
    public async Task DesactivarAsync(int id)
    {
        var cargo = await Editables().FirstOrDefaultAsync(c => c.Id == id && c.Activo)
                    ?? throw new RecursoNoEncontradoException(RecursoCargo, id);
        var personas = await _contexto.Usuarios.CountAsync(u => u.Activo && u.CargoId == id);
        if (personas > 0)
            throw new ConflictoException($"{personas} persona(s) tienen el cargo {cargo.Nombre}. Cámbiaselo en Usuarios primero.");
        cargo.Activo = false;
        await _contexto.SaveChangesAsync();
    }

    private static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
