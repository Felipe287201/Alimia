using System.Text.RegularExpressions;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Alimia.Api.Servicios.Administracion;

/// <summary>
/// Bandeja «Solicitudes de seguridad», gestión de usuarios, configuraciones generales y auditoría.
/// Regla de jerarquía: nadie gestiona a un usuario de su mismo nivel o superior.
/// El Desarrollador gestiona a todos; el Administrador, solo a Inventario y Consulta.
/// </summary>
public class AdministracionServicio : IAdministracionServicio
{
    private static readonly Regex Dominio = new(@"^(?=.{1,253}$)([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?)(\.[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?)*$", RegexOptions.Compiled);

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;
    private readonly IMemoryCache _cache;
    private readonly ConfiguracionSeguridad _configuracion;
    private readonly Auditoria _auditoria;
    private readonly Notificador _notificador;
    private readonly AccesosModulos _accesos;

    public AdministracionServicio(AlimiaDbContext contexto, IHttpContextAccessor http, IMemoryCache cache,
        ConfiguracionSeguridad configuracion, Auditoria auditoria, Notificador notificador, AccesosModulos accesos)
    {
        _accesos = accesos;
        _contexto = contexto;
        _http = http;
        _cache = cache;
        _configuracion = configuracion;
        _auditoria = auditoria;
        _notificador = notificador;
    }

    private HttpContext Http => _http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.");
    private int AdministradorId => Http.User.UsuarioId();
    private int NivelPropio => Http.User.NivelAcceso();

    // ---------------------------------------------------------------- Solicitudes de reinicio

    public async Task<IReadOnlyList<SolicitudReinicioVistaDto>> ListarSolicitudesAsync(string? estado, CancellationToken cancelacion)
    {
        var nivel = NivelPropio;
        var consulta = _contexto.SolicitudesReinicioAuth.AsNoTracking().Where(s => s.Usuario!.Rol!.NivelAcceso < nivel);
        if (!string.IsNullOrWhiteSpace(estado)) consulta = consulta.Where(s => s.Estado == estado);

        return await consulta
            .OrderByDescending(s => s.FechaSolicitud)
            .Take(100)
            .Select(s => new SolicitudReinicioVistaDto(
                s.Id, s.Tipo, s.UsuarioId, s.Usuario!.Nombres + " " + s.Usuario.Apellidos, s.Usuario.Cedula,
                s.Telefono, s.Mensaje, s.Ip, s.Navegador, s.Estado, s.FechaSolicitud,
                s.ResueltaPor == null ? null : s.ResueltaPor.Nombres + " " + s.ResueltaPor.Apellidos,
                s.FechaResolucion, s.NotaResolucion))
            .ToListAsync(cancelacion);
    }

    public async Task<ClaveTemporalDto?> AprobarSolicitudAsync(int id, ResolverSolicitudDto datos)
    {
        if (!datos.IdentidadVerificada)
            throw new ReglaNegocioException("Marca que verificaste la identidad del usuario por otro canal (llamada o videollamada).");

        var solicitud = await SolicitudPendienteAsync(id);
        var usuario = solicitud.Usuario!;
        ClaveTemporalDto? claveTemporal = null;

        if (solicitud.Tipo == TiposSolicitud.Clave)
        {
            // La contraseña la entrega el administrador en persona; el usuario debe cambiarla al entrar.
            var temporal = Claves.GenerarTemporal();
            PoliticaClaves.Asignar(usuario, temporal, debeCambiarla: true);
            claveTemporal = new ClaveTemporalDto(usuario.Id, usuario.Cedula, temporal, usuario.Ingreso);
            _auditoria.Registrar(EventosAuditoria.SolicitudClaveAprobada, true, usuario, $"Solicitud #{solicitud.Id}. {datos.Nota}");
            _notificador.AvisarUsuario(usuario, "Te asignaron una contraseña temporal",
                "Un administrador aprobó tu solicitud y te entregará personalmente una contraseña temporal. Al entrar deberás cambiarla.");
        }
        else
        {
            await ReiniciarMetodosDeAsync(usuario);
            _auditoria.Registrar(EventosAuditoria.SolicitudAprobada, true, usuario, $"Solicitud #{solicitud.Id}. {datos.Nota}");
            _notificador.AvisarUsuario(usuario, "Tus métodos de autenticación se reiniciaron",
                "Un administrador aprobó tu solicitud. En tu siguiente ingreso configura de nuevo la app autenticadora (y, si quieres, tus passkeys).");
        }

        Resolver(solicitud, EstadosSolicitud.Aprobada, datos.Nota);
        await _contexto.SaveChangesAsync();
        return claveTemporal;
    }

    public async Task RechazarSolicitudAsync(int id, ResolverSolicitudDto datos)
    {
        var solicitud = await SolicitudPendienteAsync(id);
        Resolver(solicitud, EstadosSolicitud.Rechazada, datos.Nota);

        _auditoria.Registrar(EventosAuditoria.SolicitudRechazada, true, solicitud.Usuario, $"Solicitud #{solicitud.Id}. {datos.Nota}");
        var queSePidio = solicitud.Tipo == TiposSolicitud.Clave ? "una contraseña nueva" : "reiniciar los métodos de autenticación";
        _notificador.AvisarUsuario(solicitud.Usuario!, "Tu solicitud de seguridad fue rechazada",
            $"Un administrador rechazó tu solicitud para {queSePidio}. Si fuiste tú, comunícate con él directamente.");
        await _contexto.SaveChangesAsync();
    }

    private async Task<SolicitudReinicioAuth> SolicitudPendienteAsync(int id)
    {
        var solicitud = await _contexto.SolicitudesReinicioAuth.Include(s => s.Usuario).ThenInclude(u => u!.Rol)
                            .FirstOrDefaultAsync(s => s.Id == id)
                        ?? throw new RecursoNoEncontradoException("La solicitud", id);
        if (solicitud.UsuarioId == AdministradorId) throw new AccesoDenegadoException("Nadie puede resolver su propia solicitud.");
        if ((solicitud.Usuario?.Rol?.NivelAcceso ?? 0) >= NivelPropio)
            throw new AccesoDenegadoException("Esta solicitud solo la puede resolver alguien de nivel superior.");
        if (solicitud.Estado != EstadosSolicitud.Pendiente) throw new ConflictoException("La solicitud ya fue resuelta.");
        return solicitud;
    }

    private void Resolver(SolicitudReinicioAuth solicitud, string estado, string? nota)
    {
        solicitud.Estado = estado;
        solicitud.ResueltaPorId = AdministradorId;
        solicitud.FechaResolucion = DateTime.Now;
        solicitud.NotaResolucion = nota?.Trim();
    }

    // ---------------------------------------------------------------- Usuarios

    public async Task<IReadOnlyList<UsuarioSeguridadDto>> ListarUsuariosAsync(CancellationToken cancelacion)
    {
        var nivel = NivelPropio;
        var yo = AdministradorId;
        // Las cuentas globales (Desarrollador) no son de la empresa: no se listan.
        return await _contexto.Usuarios.AsNoTracking().Where(u => u.EmpresaId != null)
            .OrderByDescending(u => u.Rol!.NivelAcceso).ThenBy(u => u.Nombres).ThenBy(u => u.Apellidos)
            .Select(u => new UsuarioSeguridadDto(
                u.Id, u.Ingreso, u.Cedula, u.Nombres + " " + u.Apellidos, u.Rol!.Nombre, u.CorreoElectronico, u.Activo,
                u.TotpActivo, u.Passkeys.Count, u.DebeCambiarClave,
                u.BloqueadoHasta > DateTime.Now ? u.BloqueadoHasta : null, u.FechaUltimoAcceso,
                u.Id != yo && u.Rol.NivelAcceso < nivel))
            .ToListAsync(cancelacion);
    }

    /// <summary>Solo los roles por debajo del propio: un Administrador no puede crear otro Administrador.</summary>
    public async Task<IReadOnlyList<RolOpcionDto>> ListarRolesAsync(CancellationToken cancelacion)
    {
        var nivel = NivelPropio;
        return await _contexto.Roles.AsNoTracking().Where(r => r.NivelAcceso < nivel)
            .OrderByDescending(r => r.NivelAcceso).Select(r => new RolOpcionDto(r.Id, r.Nombre, r.NivelAcceso)).ToListAsync(cancelacion);
    }

    // ---------------------------------------------------------------- Accesos por perfil
    // Solo roles por debajo de Administrador (y del propio nivel): Administrador y Desarrollador ven todo siempre.
    private IQueryable<Rol> PerfilesGestionables()
    {
        var limite = Math.Min(NivelPropio, NivelesAcceso.Supervisor);
        return _contexto.Roles.Where(r => r.NivelAcceso < limite);
    }

    /// <summary>Solo se reparten las opciones que tiene la empresa (las decide el Desarrollador).</summary>
    private async Task<IReadOnlyList<ModulosSistema.Modulo>> ModulosDeLaEmpresaAsync(CancellationToken cancelacion)
    {
        var habilitados = Http.User.EmpresaId() is { } empresaId ? await _accesos.DeLaEmpresa(empresaId).ToListAsync(cancelacion) : [];
        return ModulosSistema.Todos.Where(m => habilitados.Contains(m.Clave)).ToList();
    }

    public async Task<AccesosPerfilesDto> ListarAccesosPerfilesAsync(CancellationToken cancelacion)
    {
        var modulos = await ModulosDeLaEmpresaAsync(cancelacion);
        var claves = modulos.Select(m => m.Clave).ToList();
        var perfiles = await PerfilesGestionables().AsNoTracking()
            .OrderByDescending(r => r.NivelAcceso)
            .Select(r => new PerfilAccesosDto(r.Id, r.Nombre, r.Modulos.Select(m => m.Modulo).Where(m => claves.Contains(m)).ToList()))
            .ToListAsync(cancelacion);
        return new AccesosPerfilesDto(modulos.Select(m => new ModuloAccesoDto(m.Clave, m.Nombre, m.Descripcion)).ToList(), perfiles);
    }

    public async Task GuardarAccesosPerfilAsync(int rolId, GuardarAccesosPerfilDto datos)
    {
        var rol = await PerfilesGestionables().Include(r => r.Modulos).FirstOrDefaultAsync(r => r.Id == rolId)
                  ?? throw new AccesoDenegadoException("Solo puedes dar accesos a los perfiles por debajo del tuyo.");
        var modulos = datos.Modulos.Distinct().ToList();
        var deLaEmpresa = (await ModulosDeLaEmpresaAsync(CancellationToken.None)).Select(m => m.Clave).ToList();
        var desconocido = modulos.FirstOrDefault(m => !deLaEmpresa.Contains(m));
        if (desconocido is not null) throw new ReglaNegocioException($"La opción '{desconocido}' no existe o la empresa no la tiene.");

        // Las opciones que la empresa no tiene no se tocan: quedan como estaban por si se las vuelven a dar.
        rol.Modulos.RemoveAll(m => deLaEmpresa.Contains(m.Modulo) && !modulos.Contains(m.Modulo));
        rol.Modulos.AddRange(modulos.Where(m => rol.Modulos.All(actual => actual.Modulo != m)).Select(m => new RolModulo { Modulo = m }));
        var nombres = ModulosSistema.Todos.Where(m => modulos.Contains(m.Clave)).Select(m => m.Nombre);
        _auditoria.Registrar(EventosAuditoria.AccesosPerfilCambiados, true, null,
            $"Perfil {rol.Nombre}: {(modulos.Count == 0 ? "sin opciones" : string.Join(", ", nombres))}. Por el usuario {AdministradorId}");
        await _contexto.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<OpcionDto>> ListarAreasTrabajoAsync(CancellationToken cancelacion) =>
        await _contexto.AreasTrabajo.AsNoTracking().Where(a => a.Activo).OrderBy(a => a.Nombre)
            .Select(a => new OpcionDto(a.Id, a.Sede == null ? a.Nombre : a.Nombre + " · " + a.Sede.Nombre)).ToListAsync(cancelacion);

    public async Task<CamposUsuarioDto> CamposUsuarioAsync(CancellationToken cancelacion)
    {
        var modulos = Http.User.EmpresaId() is { } empresaId ? await _accesos.DeLaEmpresa(empresaId).ToListAsync(cancelacion) : [];
        var parametros = await _configuracion.ObtenerAsync();
        return new CamposUsuarioDto(modulos.Contains(ModulosSistema.Asistencia), modulos.Contains(ModulosSistema.Registro),
            modulos.Contains(ModulosSistema.PuntoVenta), parametros.TwoFactorHabilitado);
    }

    public async Task<IReadOnlyList<OpcionDto>> ListarCargosAsync(CancellationToken cancelacion) =>
        await CargosAsignables().OrderBy(c => c.Nombre).Select(c => new OpcionDto(c.Id, c.Nombre)).ToListAsync(cancelacion);

    /// <summary>El cargo de Desarrollador no se asigna desde la app: hay uno solo y se crea por base de datos.</summary>
    private IQueryable<Cargo> CargosAsignables() =>
        _contexto.Cargos.AsNoTracking().Where(c => c.Activo
            && (c.RolSugerido == null || c.RolSugerido.NivelAcceso < NivelesAcceso.Desarrollador));

    /// <summary>Devuelve la contraseña temporal para entregar en persona; nada si no entra a Alimia.</summary>
    public async Task<ClaveTemporalDto?> CrearUsuarioAsync(CrearUsuarioDto datos)
    {
        var (rol, campos) = await ValidarDatosUsuarioAsync(datos, usuarioId: null);

        var usuario = new Usuario { FechaIngreso = datos.FechaIngreso };
        AplicarDatos(usuario, datos, rol, campos);
        var claveTemporal = AsignarClaveInicial(usuario);

        _contexto.Usuarios.Add(usuario);
        await _contexto.SaveChangesAsync();
        await _auditoria.RegistrarYGuardarAsync(EventosAuditoria.UsuarioCreado, true, usuario,
            $"Por el usuario {AdministradorId}. {DescripcionIngreso(usuario.Ingreso)}");

        return claveTemporal is null ? null : new ClaveTemporalDto(usuario.Id, usuario.Cedula, claveTemporal, usuario.Ingreso);
    }

    /// <summary>
    /// Quien entra recibe una contraseña temporal. Quien no entra queda con una clave aleatoria que nadie conoce (la
    /// columna la exige); además el ingreso lo rechaza.
    /// </summary>
    private static string? AsignarClaveInicial(Usuario usuario)
    {
        var clave = Claves.GenerarTemporal();
        PoliticaClaves.Asignar(usuario, clave, debeCambiarla: true);
        return usuario.Ingreso == FormaIngreso.Ninguno ? null : clave;
    }

    private static string DescripcionIngreso(FormaIngreso ingreso) => ingreso switch
    {
        FormaIngreso.CodigoLocal => "Cuenta del local: entra con el código del local",
        FormaIngreso.Ninguno => "Solo registrado: no entra a Alimia",
        _ => "Entra con su cédula"
    };

    public async Task<UsuarioEdicionDto> ObtenerUsuarioAsync(int id, CancellationToken cancelacion)
    {
        var u = await UsuarioAsync(id, cancelacion);
        return new UsuarioEdicionDto(u.Id, u.Ingreso, u.Cedula, u.Nombres, u.Apellidos, u.CargoId, u.RolId, u.AreaTrabajoId, u.Telefono,
            u.CorreoElectronico, u.PuedeComprar, u.PuedeVerInventario, u.UsaDobleFactor);
    }

    /// <summary>Si antes no entraba y ahora sí, devuelve su contraseña temporal para entregarla en persona.</summary>
    public async Task<ClaveTemporalDto?> EditarUsuarioAsync(int id, DatosUsuarioDto datos)
    {
        var usuario = await UsuarioAsync(id, CancellationToken.None);
        var (rol, campos) = await ValidarDatosUsuarioAsync(datos, usuario.Id);

        // El rol viaja en la sesión: si cambia, se cierran sus sesiones para que entre con los permisos nuevos.
        var cambioRol = usuario.RolId != rol.Id;
        var ingreso = usuario.Ingreso;
        var permisoCompras = usuario.PuedeComprar;
        var permisoInventario = usuario.PuedeVerInventario;
        var dobleFactor = usuario.UsaDobleFactor;
        AplicarDatos(usuario, datos, rol, campos);
        // Cambiar cómo entra es cambiar sus métodos: se cierran sus sesiones (igual que al cambiar el rol).
        var cambioIngreso = usuario.Ingreso != ingreso;
        var cambioDobleFactor = usuario.UsaDobleFactor != dobleFactor;
        if (cambioRol || cambioDobleFactor || cambioIngreso) usuario.SelloSeguridad = Guid.NewGuid();
        // Quien deja de entrar pierde su app autenticadora y sus passkeys; quien empieza, recibe contraseña temporal.
        if (cambioIngreso && usuario.Ingreso == FormaIngreso.Ninguno) await ReiniciarMetodosDeAsync(usuario);
        var claveTemporal = cambioIngreso && ingreso == FormaIngreso.Ninguno ? AsignarClaveInicial(usuario) : null;

        var cambios = (cambioIngreso ? $". {DescripcionIngreso(usuario.Ingreso)}" : "") +
                      (cambioRol ? ". Cambió el rol" : "") +
                      (usuario.PuedeComprar != permisoCompras ? (usuario.PuedeComprar ? ". Ahora puede registrar compras" : ". Ya no puede registrar compras") : "") +
                      (usuario.PuedeVerInventario != permisoInventario ? (usuario.PuedeVerInventario ? ". Ahora puede ver el inventario" : ". Ya no puede ver el inventario") : "") +
                      (cambioDobleFactor ? (usuario.UsaDobleFactor ? ". Ahora usa doble factor" : ". Ya no usa doble factor") : "");
        _auditoria.Registrar(EventosAuditoria.UsuarioEditado, true, usuario, $"Por el usuario {AdministradorId}{cambios}");
        await _contexto.SaveChangesAsync();

        return claveTemporal is null ? null : new ClaveTemporalDto(usuario.Id, usuario.Cedula, claveTemporal, usuario.Ingreso);
    }

    /// <summary>
    /// Reglas comunes de crear y editar; <paramref name="usuarioId"/> es null al crear. Devuelve el rol que queda: el
    /// elegido, o el perfil más bajo si no entra a Alimia (no lo usa, pero la columna lo exige).
    /// </summary>
    private async Task<(Rol Rol, CamposUsuarioDto Campos)> ValidarDatosUsuarioAsync(DatosUsuarioDto datos, int? usuarioId)
    {
        var campos = await CamposUsuarioAsync(CancellationToken.None);
        var local = datos.Ingreso == FormaIngreso.CodigoLocal;
        if (local && !campos.TienePuntoVenta)
            throw new ReglaNegocioException("La cuenta del local es para el Punto de venta, y esta empresa no lo tiene.");

        var cedula = datos.Cedula.Trim();
        if (!local && cedula.Length < LargoMinimoCedula)
            throw new ReglaNegocioException($"La cédula lleva al menos {LargoMinimoCedula} números.");
        // Con la cédula (o el código del local) se sabe a qué empresa entra: es única en todo Alimia.
        if (await _contexto.CedulasIngreso.AnyAsync(c => c.Cedula == cedula && c.UsuarioId != usuarioId))
            throw new ConflictoException(local ? $"El código {cedula} ya está en uso en Alimia. Escoge otro."
                                               : $"La cédula {cedula} ya tiene una cuenta en Alimia.");
        var correo = CorreoNormalizado(datos);
        if (correo is not null && await _contexto.Usuarios.AnyAsync(u => u.EmpresaId != null && u.CorreoElectronico == correo && u.Id != usuarioId))
            throw new ConflictoException("Ese correo ya está registrado en otro usuario.");

        var rol = datos.Ingreso == FormaIngreso.Ninguno
            ? await _contexto.Roles.OrderBy(r => r.NivelAcceso).FirstAsync()
            : await _contexto.Roles.FirstOrDefaultAsync(r => r.Id == datos.RolId)
              ?? throw new ReglaNegocioException("Seleccione un rol.");
        if (rol.NivelAcceso >= NivelPropio)
            throw new AccesoDenegadoException("Solo puedes asignar un rol inferior al tuyo.");
        if (local && rol.NivelAcceso >= NivelesAcceso.Supervisor)
            throw new ReglaNegocioException("La cuenta del local no puede ser de Administrador: la usan los empleados.");
        if (local) return (rol, campos);

        if (string.IsNullOrWhiteSpace(datos.Apellidos)) throw new ReglaNegocioException("Escribe los apellidos.");
        if (!await CargosAsignables().AnyAsync(c => c.Id == datos.CargoId))
            throw new ReglaNegocioException("Seleccione un cargo activo.");
        if (rol.NivelAcceso >= NivelesAcceso.Supervisor || !campos.PideArea) return (rol, campos);
        if (datos.AreaTrabajoId is null)
            throw new ReglaNegocioException("Seleccione un área de trabajo.");
        if (!await _contexto.AreasTrabajo.AnyAsync(a => a.Id == datos.AreaTrabajoId && a.Activo))
            throw new ReglaNegocioException($"El área de trabajo {datos.AreaTrabajoId} no existe o está inactiva.");
        return (rol, campos);
    }

    /// <summary>La cédula de una persona; el código de un local puede ser más corto (desde 3 números, ver DatosUsuarioDto).</summary>
    private const int LargoMinimoCedula = 5;

    private static void AplicarDatos(Usuario usuario, DatosUsuarioDto datos, Rol rol, CamposUsuarioDto campos)
    {
        var local = datos.Ingreso == FormaIngreso.CodigoLocal;
        var entra = datos.Ingreso != FormaIngreso.Ninguno;
        var empleado = rol.NivelAcceso < NivelesAcceso.Supervisor;
        usuario.Ingreso = datos.Ingreso;
        usuario.Cedula = datos.Cedula.Trim();
        usuario.Nombres = datos.Nombres.Trim();
        // La cuenta de un local no es una persona: no lleva apellidos, cargo, área ni permiso de compras.
        usuario.Apellidos = local ? string.Empty : datos.Apellidos!.Trim();
        usuario.CargoId = local ? null : datos.CargoId;
        usuario.AreaTrabajoId = !local && empleado && campos.PideArea ? datos.AreaTrabajoId : null;
        // Quien supervisa siempre puede comprar: el permiso es solo para los empleados (y si la empresa tiene Registro).
        usuario.PuedeComprar = entra && !local && empleado && campos.PermiteCompras && datos.PuedeComprar;
        usuario.PuedeVerInventario = entra && empleado && campos.TienePuntoVenta && datos.PuedeVerInventario;
        // Quien supervisa lo usa siempre. Con el doble factor apagado la casilla no sale: se deja lo que tenía.
        usuario.UsaDobleFactor = entra && empleado && (campos.PideDobleFactor ? datos.UsaDobleFactor : usuario.UsaDobleFactor);
        usuario.RolId = rol.Id;
        usuario.Telefono = string.IsNullOrWhiteSpace(datos.Telefono) ? null : datos.Telefono.Trim();
        usuario.CorreoElectronico = CorreoNormalizado(datos);
    }

    private static string? CorreoNormalizado(DatosUsuarioDto datos) =>
        string.IsNullOrWhiteSpace(datos.CorreoElectronico) ? null : datos.CorreoElectronico.Trim();

    public async Task<ClaveTemporalDto> AsignarClaveTemporalAsync(int id)
    {
        var usuario = await UsuarioAsync(id, CancellationToken.None);
        if (usuario.Ingreso == FormaIngreso.Ninguno)
            throw new ReglaNegocioException($"{usuario.NombreCompleto} no entra a Alimia. Para darle acceso, edita sus datos.");
        var claveTemporal = Claves.GenerarTemporal();
        PoliticaClaves.Asignar(usuario, claveTemporal, debeCambiarla: true);

        _auditoria.Registrar(EventosAuditoria.ClaveTemporalAsignada, true, usuario, $"Por el usuario {AdministradorId}");
        _notificador.AvisarUsuario(usuario, "Te asignaron una contraseña temporal",
            "Un administrador te asignó una contraseña temporal; te la entregará personalmente. Al entrar deberás cambiarla. Se cerraron tus sesiones abiertas.");
        await _contexto.SaveChangesAsync();

        return new ClaveTemporalDto(usuario.Id, usuario.Cedula, claveTemporal, usuario.Ingreso);
    }

    /// <summary>Botón «Reiniciar métodos de autenticación», para cuando el administrador ya verificó la identidad.</summary>
    public async Task ReiniciarMetodosAsync(int id)
    {
        var usuario = await UsuarioAsync(id, CancellationToken.None);
        await ReiniciarMetodosDeAsync(usuario);

        _auditoria.Registrar(EventosAuditoria.MetodosReiniciados, true, usuario, $"Reinicio directo por el usuario {AdministradorId}");
        _notificador.AvisarUsuario(usuario, "Tus métodos de autenticación se reiniciaron",
            "Un administrador reinició tu app autenticadora y tus passkeys. En tu siguiente ingreso configúralas de nuevo.");
        await _contexto.SaveChangesAsync();
    }

    public async Task DesbloquearAsync(int id)
    {
        var usuario = await UsuarioAsync(id, CancellationToken.None, permitirPropio: true);
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        _auditoria.Registrar(EventosAuditoria.CuentaDesbloqueada, true, usuario, $"Por el usuario {AdministradorId}");
        await _contexto.SaveChangesAsync();
    }

    public async Task CambiarActivoAsync(int id, CambiarActivoDto datos)
    {
        var usuario = await UsuarioAsync(id, CancellationToken.None);
        usuario.Activo = datos.Activo;
        if (!datos.Activo) usuario.SelloSeguridad = Guid.NewGuid();
        _auditoria.Registrar(datos.Activo ? EventosAuditoria.UsuarioActivado : EventosAuditoria.UsuarioDesactivado, true, usuario,
            $"Por el usuario {AdministradorId}");
        await _contexto.SaveChangesAsync();
    }

    private async Task<Usuario> UsuarioAsync(int id, CancellationToken cancelacion, bool permitirPropio = false)
    {
        var propio = id == AdministradorId;
        if (propio && !permitirPropio)
            throw new AccesoDenegadoException("No puedes hacer esto sobre tu propia cuenta.");

        var usuario = await _contexto.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.Id == id, cancelacion)
                      ?? throw new RecursoNoEncontradoException("El usuario", id);
        if (!propio && (usuario.Rol?.NivelAcceso ?? 0) >= NivelPropio)
            throw new AccesoDenegadoException("No puedes gestionar a un usuario de tu mismo nivel o superior.");
        return usuario;
    }

    private async Task ReiniciarMetodosDeAsync(Usuario usuario)
    {
        var passkeys = await _contexto.UsuarioPasskeys.Where(p => p.UsuarioId == usuario.Id).ToListAsync();
        _contexto.UsuarioPasskeys.RemoveRange(passkeys);
        usuario.TotpSecreto = null;
        usuario.TotpActivo = false;
        usuario.TotpUltimoPaso = null;
        usuario.PasskeyAviso = null;
        usuario.PasskeyAvisoHasta = null;
        usuario.SelloSeguridad = Guid.NewGuid();
        _cache.Remove(ClavesCache.Reconfirmacion(usuario.Id));
    }

    // ---------------------------------------------------------------- Configuraciones generales

    public async Task<IReadOnlyList<ParametroDto>> ListarParametrosAsync(CancellationToken cancelacion) =>
        await _contexto.ConfiguracionSistema.AsNoTracking()
            .OrderBy(c => c.Categoria).ThenBy(c => c.Clave)
            .Select(c => new ParametroDto(c.Clave, c.Valor, c.Categoria, c.Descripcion))
            .ToListAsync(cancelacion);

    public async Task<ParametroDto> ActualizarParametroAsync(string clave, ActualizarParametroDto datos)
    {
        var parametro = await _contexto.ConfiguracionSistema.FirstOrDefaultAsync(c => c.Clave == clave)
                        ?? throw new RecursoNoEncontradoException("El parámetro", clave);

        var valor = datos.Valor.Trim().ToLowerInvariant();
        var valido = clave switch
        {
            "TwoFactorHabilitado" or "PasskeysHabilitado" => valor is "true" or "false",
            "PasskeysMaximoPorUsuario" => int.TryParse(valor, out var n) && n is >= 1 and <= 20,
            "WebAuthnRpId" => Dominio.IsMatch(valor),
            _ => true
        };
        if (!valido) throw new ReglaNegocioException($"Valor no válido para {clave}.");

        var anterior = parametro.Valor;
        parametro.Valor = valor;
        _auditoria.Registrar(EventosAuditoria.ConfiguracionCambiada, true, detalle: $"{clave}: «{anterior}» → «{valor}» por el usuario {AdministradorId}");
        await _contexto.SaveChangesAsync();
        _configuracion.Invalidar();

        return new ParametroDto(parametro.Clave, parametro.Valor, parametro.Categoria, parametro.Descripcion);
    }

    // ---------------------------------------------------------------- Auditoría

    public async Task<PaginaResultado<EventoAuditoriaDto>> ListarAuditoriaAsync(PaginacionFiltro filtro, CancellationToken cancelacion)
    {
        // Cada quien ve lo suyo y lo de los niveles inferiores (más los eventos sin usuario, como intentos con cédulas inexistentes).
        var nivel = NivelPropio;
        var yo = AdministradorId;
        var consulta = _contexto.AuditoriaAccesos.AsNoTracking().Where(a =>
            a.UsuarioId == null || a.UsuarioId == yo ||
            _contexto.Usuarios.Any(u => u.Id == a.UsuarioId && u.Rol!.NivelAcceso < nivel));
        var total = await consulta.CountAsync(cancelacion);
        var eventos = await consulta
            .OrderByDescending(a => a.Id)
            .Skip((filtro.Pagina - 1) * filtro.TamanoPagina)
            .Take(filtro.TamanoPagina)
            .Select(a => new EventoAuditoriaDto(
                a.Id, a.Fecha, a.Evento, a.Exito, a.Cedula,
                _contexto.Usuarios.Where(u => u.Id == a.UsuarioId).Select(u => u.Nombres + " " + u.Apellidos).FirstOrDefault(),
                a.Ip, a.Navegador, a.Detalle))
            .ToListAsync(cancelacion);

        return new PaginaResultado<EventoAuditoriaDto>(eventos, total, filtro.Pagina, filtro.TamanoPagina);
    }
}
