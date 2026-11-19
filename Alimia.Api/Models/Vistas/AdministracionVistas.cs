using Alimia.Api.Seguridad;

namespace Alimia.Api.Models.Vistas;

/// <summary>
/// Página de Administración. Panel general (el Desarrollador sin empresa): Empresas, Configuraciones generales y
/// Temporadas del login. Dentro de una empresa: sus solicitudes, usuarios, sedes y cargos. Lo que no aplica llega en
/// null y no se muestra. La auditoría siempre (la de la empresa, o la general).
/// </summary>
public record AdministracionVista(
    EmpresasVista? Empresas,
    IReadOnlyList<SolicitudReinicioVistaDto>? Solicitudes,
    UsuariosVista? Usuarios,
    IReadOnlyList<ParametroDto>? Parametros,
    IReadOnlyList<TemporadaDto>? Temporadas,
    IReadOnlyList<SedeConAreasDto>? Sedes,
    IReadOnlyList<CargoDto>? Cargos,
    PaginaResultado<EventoAuditoriaDto> Auditoria)
{
    public bool PanelGeneral => Empresas is not null;
    public bool EnEmpresa => Usuarios is not null;
    public int Pendientes => Solicitudes?.Count(s => s.Estado == EstadosSolicitud.Pendiente) ?? 0;
}

/// <summary>Empresas cliente y la de la sesión (marcada como «Estás aquí», sin botón Entrar).</summary>
public record EmpresasVista(IReadOnlyList<EmpresaDto> Lista, int? Actual);

/// <summary>Usuarios del sistema; la cuenta propia no se gestiona desde aquí.</summary>
public record UsuariosVista(IReadOnlyList<UsuarioSeguridadDto> Lista, int MiId);

/// <summary>Formulario para crear (Usuario null) o editar un usuario, con sus listas.</summary>
public record FormularioUsuarioVista(UsuarioEdicionDto? Usuario, IReadOnlyList<OpcionDto> Cargos, IReadOnlyList<RolOpcionDto> Roles,
    IReadOnlyList<OpcionDto> Areas)
{
    /// <summary>Administrador y Desarrollador supervisan: no marcan asistencia ni llevan área de trabajo.</summary>
    public static bool Supervisa(RolOpcionDto rol) => rol.NivelAcceso >= NivelesAcceso.Supervisor;
}

/// <summary>Valores permitidos de las configuraciones que no son texto libre.</summary>
public static class OpcionesParametro
{
    private static readonly string[] SiNo = ["true", "false"];

    public static readonly IReadOnlyDictionary<string, string[]> PorClave = new Dictionary<string, string[]>
    {
        ["TwoFactorHabilitado"] = SiNo,
        ["PasskeysHabilitado"] = SiNo,
        ["TwoFactorAlcance"] = [AlcancesDobleFactor.SuperAdmin, AlcancesDobleFactor.Todos]
    };

    /// <summary>Cambiarla invalida todas las passkeys registradas: se pregunta antes de guardar.</summary>
    public const string DominioPasskeys = "WebAuthnRpId";
}

/// <summary>Fechas de las temporadas del login (se repiten cada año).</summary>
public static class FechasTemporada
{
    public static readonly string[] Meses = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto",
        "septiembre", "octubre", "noviembre", "diciembre"];

    private const int LetrasAbreviatura = 3;

    public static string Rango(TemporadaDto t) =>
        $"{t.DiaInicio} {Abreviar(t.MesInicio)} – {t.DiaFin} {Abreviar(t.MesFin)}";

    private static string Abreviar(int mes) => Meses[mes - 1][..LetrasAbreviatura];
}

/// <summary>Campos del área (vacíos para crear, con la sede elegida si viene de una) y las sedes para elegir.</summary>
public record FormularioAreaVista(AreaSedeDto? Area, IReadOnlyList<SedeDto> Sedes, int? SedeId);
