using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Administracion;

/// <summary>
/// Sedes (Restaurante, Fábrica…) y sus áreas de trabajo (Salón, Cocina…), con el dibujo de cada área. El plano de
/// Asistencia se arma solo con esto: un recuadro por sede y un cuarto por área. Lo maneja el administrador (la API lo
/// exige). Desactivar no borra: si se vuelve a crear con el mismo nombre, se reactiva.
/// </summary>
public class SedeServicio : ISedeServicio
{
    private const string RecursoSede = "La sede";
    private const string RecursoArea = "El área";
    private const string SinSede = "Sin sede";

    private readonly AlimiaDbContext _contexto;

    public SedeServicio(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    // ---------------------------------------------------------------- Listas
    public async Task<IReadOnlyList<SedeConAreasDto>> ListarAsync(CancellationToken cancelacion)
    {
        var sedes = await ListarSedesAsync(cancelacion);
        var areas = await _contexto.AreasTrabajo.AsNoTracking().Where(a => a.Activo).OrderBy(a => a.Nombre)
            .Select(a => new AreaSedeDto(a.Id, a.Nombre, a.SedeId, a.Escena,
                _contexto.Usuarios.Count(u => u.Activo && u.AreaTrabajoId == a.Id)))
            .ToListAsync(cancelacion);
        var lista = sedes.Select(s => new SedeConAreasDto(s.Id, s.Nombre, areas.Where(a => a.SedeId == s.Id).ToList())).ToList();
        // Un área cuya sede se desactivó (o que nunca tuvo) queda aquí para asignarle una.
        var sueltas = areas.Where(a => sedes.All(s => s.Id != a.SedeId)).ToList();
        if (sueltas.Count > 0) lista.Add(new SedeConAreasDto(null, SinSede, sueltas));
        return lista;
    }

    public async Task<IReadOnlyList<SedeDto>> ListarSedesAsync(CancellationToken cancelacion) =>
        await _contexto.Sedes.AsNoTracking().Where(s => s.Activo).OrderBy(s => s.Nombre)
            .Select(s => new SedeDto(s.Id, s.Nombre)).ToListAsync(cancelacion);

    public async Task<SedeDto> ObtenerSedeAsync(int id, CancellationToken cancelacion) =>
        await _contexto.Sedes.AsNoTracking().Where(s => s.Id == id && s.Activo)
            .Select(s => new SedeDto(s.Id, s.Nombre)).FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException(RecursoSede, id);

    public async Task<AreaSedeDto> ObtenerAreaAsync(int id, CancellationToken cancelacion) =>
        await _contexto.AreasTrabajo.AsNoTracking().Where(a => a.Id == id && a.Activo)
            .Select(a => new AreaSedeDto(a.Id, a.Nombre, a.SedeId, a.Escena, 0)).FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException(RecursoArea, id);

    // ---------------------------------------------------------------- Sedes
    public async Task CrearSedeAsync(SedeGuardarDto datos)
    {
        var nombre = datos.Nombre.Trim();
        var sede = await _contexto.Sedes.FirstOrDefaultAsync(s => s.Nombre == nombre);
        if (sede is { Activo: true }) throw new ConflictoException($"Ya existe la sede {nombre}.");
        if (sede is null) _contexto.Sedes.Add(new Sede { Nombre = nombre });
        else sede.Activo = true;
        await _contexto.SaveChangesAsync();
    }

    public async Task ActualizarSedeAsync(int id, SedeGuardarDto datos)
    {
        var sede = await _contexto.Sedes.FirstOrDefaultAsync(s => s.Id == id && s.Activo)
                   ?? throw new RecursoNoEncontradoException(RecursoSede, id);
        var nombre = datos.Nombre.Trim();
        if (await _contexto.Sedes.AnyAsync(s => s.Nombre == nombre && s.Id != id))
            throw new ConflictoException($"Ya existe una sede llamada {nombre} (activa o desactivada).");
        sede.Nombre = nombre;
        await _contexto.SaveChangesAsync();
    }

    /// <summary>No se puede mientras tenga áreas activas: primero se pasan a otra sede o se desactivan.</summary>
    public async Task DesactivarSedeAsync(int id)
    {
        var sede = await _contexto.Sedes.FirstOrDefaultAsync(s => s.Id == id && s.Activo)
                   ?? throw new RecursoNoEncontradoException(RecursoSede, id);
        var areas = await _contexto.AreasTrabajo.CountAsync(a => a.SedeId == id && a.Activo);
        if (areas > 0)
            throw new ConflictoException($"{sede.Nombre} tiene {areas} área(s). Pásalas a otra sede o desactívalas primero.");
        sede.Activo = false;
        await _contexto.SaveChangesAsync();
    }

    // ---------------------------------------------------------------- Áreas
    public async Task CrearAreaAsync(AreaGuardarDto datos)
    {
        await ValidarAsync(datos);
        var nombre = datos.Nombre.Trim();
        var area = await _contexto.AreasTrabajo.FirstOrDefaultAsync(a => a.Nombre == nombre);
        if (area is { Activo: true }) throw new ConflictoException($"Ya existe el área {nombre}.");
        if (area is null) _contexto.AreasTrabajo.Add(area = new AreaTrabajo { Nombre = nombre });
        area.Activo = true;
        area.SedeId = datos.SedeId;
        area.Escena = datos.Escena;
        await _contexto.SaveChangesAsync();
    }

    public async Task ActualizarAreaAsync(int id, AreaGuardarDto datos)
    {
        var area = await _contexto.AreasTrabajo.FirstOrDefaultAsync(a => a.Id == id && a.Activo)
                   ?? throw new RecursoNoEncontradoException(RecursoArea, id);
        await ValidarAsync(datos);
        var nombre = datos.Nombre.Trim();
        if (await _contexto.AreasTrabajo.AnyAsync(a => a.Nombre == nombre && a.Id != id))
            throw new ConflictoException($"Ya existe un área llamada {nombre} (activa o desactivada).");
        area.Nombre = nombre;
        area.SedeId = datos.SedeId;
        area.Escena = datos.Escena;
        await _contexto.SaveChangesAsync();
    }

    /// <summary>No se puede mientras alguien activo trabaje ahí: primero se le cambia el área en Usuarios.</summary>
    public async Task DesactivarAreaAsync(int id)
    {
        var area = await _contexto.AreasTrabajo.FirstOrDefaultAsync(a => a.Id == id && a.Activo)
                   ?? throw new RecursoNoEncontradoException(RecursoArea, id);
        var personas = await _contexto.Usuarios.CountAsync(u => u.Activo && u.AreaTrabajoId == id);
        if (personas > 0)
            throw new ConflictoException($"En {area.Nombre} trabajan {personas} persona(s). Cámbiales el área en Usuarios primero.");
        area.Activo = false;
        await _contexto.SaveChangesAsync();
    }

    private async Task ValidarAsync(AreaGuardarDto datos)
    {
        if (!EscenasArea.Existe(datos.Escena)) throw new ReglaNegocioException("Elige un dibujo de la lista.");
        if (!await _contexto.Sedes.AnyAsync(s => s.Id == datos.SedeId && s.Activo))
            throw new RecursoNoEncontradoException(RecursoSede, datos.SedeId);
    }
}
