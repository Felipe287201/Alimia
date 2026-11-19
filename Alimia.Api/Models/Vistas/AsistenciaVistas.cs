using Alimia.Api.Views.Ayudantes;

namespace Alimia.Api.Models.Vistas;

/// <summary>
/// Página de Asistencia: el empleado marca su ingreso y salida; el Administrador supervisa el turno (Hoy)
/// y las tablets de marcación.
/// </summary>
public record AsistenciaVista(EstadoMarcacionDto? MiEstado, HoyAsistenciaVista? Hoy, PaginaResultado<PuntoMarcacionDto>? Tablets)
{
    public bool EsSupervisor => Hoy is not null;
}

/// <summary>Puesto de una persona en la ilustración de su área, en % (x, y) del dibujo.</summary>
public record Puesto(int X, int Y);

public record CuartoPlano(string Nombre, string Escena, IReadOnlyList<(AsistenciaHoyDto Persona, Puesto Puesto)> EnPuesto,
    IReadOnlyList<AsistenciaHoyDto> Resto)
{
    public int Total => EnPuesto.Count + Resto.Count;
}

/// <param name="Registros">La página de la lista de esta sede (cada sede se pagina por separado).</param>
public record SedePlano(string Nombre, IReadOnlyList<CuartoPlano> Cuartos, IReadOnlyList<AsistenciaHoyDto> FueraDeTurno,
    PaginaResultado<AsistenciaHoyDto> Registros, int Activos, int Personas);

/// <summary>Quién trabaja hoy, sede por sede: el plano (último registro de cada persona) y la lista (todos los registros).</summary>
public record HoyAsistenciaVista(IReadOnlyList<SedePlano> Sedes, int Activos, int Personas)
{
    /// <summary>El área sale del usuario (Administración › Editar datos); quien no la tiene se agrupa aparte.</summary>
    public const string SinArea = "Sin área asignada";
    public const string SinSede = "Otras áreas";
    /// <summary>Colores de ropa de las figuras (.tono-0 a .tono-4 en app.css): cada persona conserva el suyo.</summary>
    public const int TonosRopa = 5;
    public const int FilasPorPagina = 10;
    /// <summary>Columnas de la tabla de la lista (las filas de título y de paginador las ocupan todas).</summary>
    public const int ColumnasLista = 8;
    private const string EscenaGenerica = "generica";

    /// <summary>
    /// Puestos de cada escena (asistencia/img/escenas/&lt;escena&gt;.svg). Si hay más gente que puestos, el resto queda
    /// debajo. El orden es el del lugar real: primero lo que cocina, luego el salón y la banda, y junto a la entrada,
    /// caja y bodega.
    /// </summary>
    private static readonly (string Escena, Puesto[] Puestos)[] Escenas =
    [
        ("cocina", [new(25, 47), new(47, 47), new(69, 47), new(18, 80), new(82, 80)]),
        ("asador", [new(25, 51), new(48, 51), new(71, 51), new(20, 82), new(82, 82)]),
        ("mesa-trabajo", [new(22, 22), new(45, 22), new(68, 22), new(25, 82), new(50, 82), new(72, 82)]),
        ("mesas", [new(35, 30), new(65, 30), new(35, 74), new(65, 74), new(50, 52)]),
        ("banda", [new(45, 25), new(65, 25), new(85, 25), new(20, 79), new(42, 79), new(62, 79)]),
        (EscenaGenerica, [new(40, 47), new(60, 47), new(25, 80), new(50, 80), new(75, 80)]),
        ("mostrador", [new(62, 23), new(40, 23), new(82, 23), new(20, 23), new(30, 82)]),
        ("estantes", [new(35, 48), new(58, 48), new(80, 48), new(35, 80), new(58, 80)])
    ];

    public static string SedeDe(string? sede) => sede ?? SinSede;
    public static string AreaDe(AsistenciaHoyDto r) => r.Area ?? SinArea;

    /// <param name="paginas">Página de la lista de cada sede (las que no estén, la primera).</param>
    public static HoyAsistenciaVista Armar(IReadOnlyList<AsistenciaHoyDto> registros, IReadOnlyList<AreaPlanoDto> areas,
        IReadOnlyDictionary<string, int> paginas)
    {
        // Una persona puede entrar y salir varias veces en el día: en el plano manda su último registro.
        var personas = registros.GroupBy(r => r.UsuarioId).Select(g => g.MaxBy(r => r.FechaEntrada)!).ToList();
        var sedes = areas.Select(a => SedeDe(a.Sede)).Concat(personas.Select(p => SedeDe(p.Sede))).Distinct()
            .Select(sede => ArmarSede(sede, areas, personas.Where(p => SedeDe(p.Sede) == sede).ToList(),
                PaginaResultado<AsistenciaHoyDto>.DeLista(registros.Where(r => SedeDe(r.Sede) == sede).ToList(),
                    paginas.GetValueOrDefault(sede, 1), FilasPorPagina)))
            .ToList();
        return new HoyAsistenciaVista(sedes, personas.Count(p => p.EnTurno), personas.Count);
    }

    /// <summary>Una sede: todas sus áreas (aunque estén vacías) con las personas activas, y quién está fuera de turno.</summary>
    private static SedePlano ArmarSede(string sede, IReadOnlyList<AreaPlanoDto> areas, List<AsistenciaHoyDto> personas,
        PaginaResultado<AsistenciaHoyDto> registros)
    {
        var activas = personas.Where(p => p.EnTurno).ToList();
        var areasSede = areas.Where(a => SedeDe(a.Sede) == sede).ToList();
        if (activas.Any(p => p.Area is null)) areasSede.Add(new AreaPlanoDto(SinArea, sede, EscenaGenerica));

        var cuartos = areasSede.OrderBy(a => OrdenEscena(a.Escena)).Select(area =>
        {
            var puestos = PuestosDe(area.Escena);
            var enArea = activas.Where(p => AreaDe(p) == area.Nombre).ToList();
            return new CuartoPlano(area.Nombre, EscenaConocida(area.Escena),
                enArea.Take(puestos.Length).Select((p, i) => (p, puestos[i])).ToList(),
                enArea.Skip(puestos.Length).ToList());
        }).ToList();

        return new SedePlano(sede, cuartos, personas.Where(p => !p.EnTurno).ToList(), registros, activas.Count, personas.Count);
    }

    private static string EscenaConocida(string escena) => Escenas.Any(e => e.Escena == escena) ? escena : EscenaGenerica;
    private static Puesto[] PuestosDe(string escena) => Escenas.First(e => e.Escena == EscenaConocida(escena)).Puestos;
    private static int OrdenEscena(string escena) => Array.FindIndex(Escenas, e => e.Escena == EscenaConocida(escena));
}

/// <summary>Textos de la persona en el plano y en la lista.</summary>
public static class PersonaTurno
{
    public static string Estado(AsistenciaHoyDto r) => r.EnTurno ? "Activo" : "Fuera de turno";

    public static string? Salida(AsistenciaHoyDto r) =>
        r.EnTurno ? null : r.FechaSalida is { } salida ? $"Salió {Formatos.Hora(salida)}" : "Sin salida";

    private const int MinutosPorHora = 60;

    /// <summary>Cuánto lleva en turno, para la tarjeta «Mi asistencia» (asistencia.js lo actualiza cada minuto).</summary>
    public static string TiempoEnTurno(DateTime desde)
    {
        var minutos = Math.Max(0, (int)(DateTime.Now - desde).TotalMinutes);
        var horas = minutos / MinutosPorHora;
        return horas > 0 ? $"{horas} h {minutos % MinutosPorHora} min" : $"{minutos} min";
    }
}
