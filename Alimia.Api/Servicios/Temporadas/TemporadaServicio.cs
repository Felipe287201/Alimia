using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Temporadas;

/// <summary>Imágenes del login por época del año. Las administra solo el Desarrollador; el login las consulta sin sesión.</summary>
public class TemporadaServicio : ITemporadaServicio
{
    private const string Recurso = "La temporada";
    public const int TamanoMaximoImagenBytes = 2 * 1024 * 1024;
    // Año bisiesto de referencia: así el 29 de febrero es una fecha válida.
    private const int AnioReferencia = 2024;

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;
    private readonly Auditoria _auditoria;

    public TemporadaServicio(AlimiaDbContext contexto, IHttpContextAccessor http, Auditoria auditoria)
    {
        _contexto = contexto;
        _http = http;
        _auditoria = auditoria;
    }

    private int UsuarioId => (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User.UsuarioId();

    public async Task<TemporadaActualDto?> ObtenerActualAsync(CancellationToken cancelacion)
    {
        var hoy = DateTime.Today;
        var temporadas = await ConsultarSinImagen(_contexto.TemporadasLogin.Where(t => t.Activa), cancelacion);
        // Si dos temporadas se cruzan, gana la más corta: es la más específica (ej. Año Nuevo dentro de diciembre).
        var actual = temporadas
            .Where(t => EstaVigente(t, hoy))
            .OrderBy(DuracionEnDias)
            .FirstOrDefault();
        return actual is null ? null : new TemporadaActualDto(actual.Id, actual.Nombre, actual.Version);
    }

    public async Task<ImagenTemporadaDto> ObtenerImagenAsync(int id, CancellationToken cancelacion) =>
        await _contexto.TemporadasLogin.AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new ImagenTemporadaDto(t.Imagen, t.TipoContenido))
            .FirstOrDefaultAsync(cancelacion)
        ?? throw new RecursoNoEncontradoException(Recurso, id);

    public async Task<IReadOnlyList<TemporadaDto>> ListarAsync(CancellationToken cancelacion)
    {
        var hoy = DateTime.Today;
        var temporadas = await ConsultarSinImagen(_contexto.TemporadasLogin, cancelacion);
        return temporadas
            .OrderBy(t => t.MesInicio).ThenBy(t => t.DiaInicio)
            .Select(t => new TemporadaDto(t.Id, t.Nombre, t.MesInicio, t.DiaInicio, t.MesFin, t.DiaFin, t.Activa,
                t.Activa && EstaVigente(t, hoy), t.Version))
            .ToList();
    }

    public async Task<TemporadaDto> CrearAsync(GuardarTemporadaDto datos)
    {
        ValidarFechas(datos);
        if (datos.Imagen is null) throw new ReglaNegocioException("Elige una imagen para la temporada.");

        var temporada = new TemporadaLogin();
        Copiar(datos, temporada);
        await AsignarImagenAsync(temporada, datos.Imagen);
        _contexto.TemporadasLogin.Add(temporada);
        await RegistrarCambioAsync($"Temporada «{temporada.Nombre}» creada");
        return await ObtenerAsync(temporada.Id);
    }

    public async Task<TemporadaDto> ActualizarAsync(int id, GuardarTemporadaDto datos)
    {
        ValidarFechas(datos);
        var temporada = await _contexto.TemporadasLogin.FindAsync(id) ?? throw new RecursoNoEncontradoException(Recurso, id);
        Copiar(datos, temporada);
        if (datos.Imagen is not null) await AsignarImagenAsync(temporada, datos.Imagen);
        temporada.FechaActualizacion = DateTime.Now;
        await RegistrarCambioAsync($"Temporada «{temporada.Nombre}» actualizada");
        return await ObtenerAsync(id);
    }

    public async Task EliminarAsync(int id)
    {
        var temporada = await _contexto.TemporadasLogin.FindAsync(id) ?? throw new RecursoNoEncontradoException(Recurso, id);
        _contexto.TemporadasLogin.Remove(temporada);
        await RegistrarCambioAsync($"Temporada «{temporada.Nombre}» eliminada");
    }

    // ---------------------------------------------------------------- Reglas

    private sealed record TemporadaSinImagen(int Id, string Nombre, int MesInicio, int DiaInicio, int MesFin, int DiaFin, bool Activa,
        DateTime FechaActualizacion)
    {
        public long Version => FechaActualizacion.Ticks;
    }

    /// <summary>Las imágenes pesan: se consultan solo cuando se piden. El filtro va antes de la proyección para que EF lo traduzca a SQL.</summary>
    private static Task<List<TemporadaSinImagen>> ConsultarSinImagen(IQueryable<TemporadaLogin> consulta, CancellationToken cancelacion) =>
        consulta.AsNoTracking().Select(t => new TemporadaSinImagen(
            t.Id, t.Nombre, t.MesInicio, t.DiaInicio, t.MesFin, t.DiaFin, t.Activa, t.FechaActualizacion)).ToListAsync(cancelacion);

    private async Task<TemporadaDto> ObtenerAsync(int id) =>
        (await ListarAsync(CancellationToken.None)).First(t => t.Id == id);

    /// <summary>Compara mes y día (sin año). Un rango que pasa de diciembre a enero, como Año Nuevo, también vale.</summary>
    private static bool EstaVigente(TemporadaSinImagen t, DateTime fecha)
    {
        var hoy = fecha.Month * 100 + fecha.Day;
        var inicio = t.MesInicio * 100 + t.DiaInicio;
        var fin = t.MesFin * 100 + t.DiaFin;
        return inicio <= fin ? hoy >= inicio && hoy <= fin : hoy >= inicio || hoy <= fin;
    }

    private static int DuracionEnDias(TemporadaSinImagen t)
    {
        var inicio = new DateTime(AnioReferencia, t.MesInicio, t.DiaInicio);
        var fin = new DateTime(AnioReferencia, t.MesFin, t.DiaFin);
        if (fin < inicio) fin = fin.AddYears(1);
        return (fin - inicio).Days;
    }

    private static void ValidarFechas(GuardarTemporadaDto datos)
    {
        if (datos.DiaInicio > DateTime.DaysInMonth(AnioReferencia, datos.MesInicio))
            throw new ReglaNegocioException("La fecha de inicio no existe en ese mes.");
        if (datos.DiaFin > DateTime.DaysInMonth(AnioReferencia, datos.MesFin))
            throw new ReglaNegocioException("La fecha de fin no existe en ese mes.");
    }

    private static void Copiar(GuardarTemporadaDto datos, TemporadaLogin temporada)
    {
        temporada.Nombre = datos.Nombre.Trim();
        temporada.MesInicio = datos.MesInicio;
        temporada.DiaInicio = datos.DiaInicio;
        temporada.MesFin = datos.MesFin;
        temporada.DiaFin = datos.DiaFin;
        temporada.Activa = datos.Activa;
    }

    private static readonly string[] TiposPermitidos = [ImagenesSubidas.Jpg, ImagenesSubidas.Png, ImagenesSubidas.Webp];

    /// <summary>SVG no se acepta al subir: puede llevar código y el login es una página pública.</summary>
    private static async Task AsignarImagenAsync(TemporadaLogin temporada, IFormFile archivo)
    {
        var imagen = await ImagenesSubidas.LeerAsync(archivo, TamanoMaximoImagenBytes, TiposPermitidos);
        temporada.Imagen = imagen.Contenido;
        temporada.TipoContenido = imagen.TipoContenido;
        temporada.FechaActualizacion = DateTime.Now;
    }

    private async Task RegistrarCambioAsync(string detalle)
    {
        var usuario = await _contexto.Usuarios.FindAsync(UsuarioId);
        _auditoria.Registrar(EventosAuditoria.TemporadaCambiada, true, usuario, detalle);
        await _contexto.SaveChangesAsync();
    }
}
