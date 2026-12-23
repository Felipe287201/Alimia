using System.Security.Claims;
using Alimia.Api.Controllers.Ayudantes;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Seguridad;

public static class Reclamos
{
    public const string Nivel = "alimia:nivel";
    public const string Sello = "alimia:sello";
    public const string DebeCambiarClave = "alimia:debe-cambiar-clave";
    /// <summary>Empresa con la que trabaja la sesión. Sin él (Desarrollador que aún no entra a una empresa) solo ve lo global.</summary>
    public const string Empresa = "alimia:empresa";

    public static int UsuarioId(this ClaimsPrincipal usuario) =>
        int.Parse(usuario.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("Sesión sin usuario."));

    public static int? EmpresaId(this ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirstValue(Empresa), out var empresa) ? empresa : null;

    public static int NivelAcceso(this ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirstValue(Nivel), out var nivel) ? nivel : 0;
}

public static class Politicas
{
    /// <summary>Sesión iniciada aunque aún deba cambiar la clave temporal.</summary>
    public const string SesionIniciada = "SesionIniciada";
    // Por opción del menú: Administrador y Desarrollador siempre; los demás, si su rol la tiene (Accesos por perfil).
    public const string Inventario = "Inventario";
    public const string Registro = "Registro";
    public const string Produccion = "Produccion";
    public const string Ventas = "Ventas";
    public const string Clientes = "Clientes";
    public const string Caja = "Caja";
    public const string Resultados = "Resultados";
    public const string Asistencia = "Asistencia";
    public const string PuntoVenta = "PuntoVenta";
    /// <summary>La pestaña Inventario del Punto de venta: además de la opción, el permiso de la persona.</summary>
    public const string InventarioPuntoVenta = "InventarioPuntoVenta";
    /// <summary>Eliminar ventas del Punto de venta: el administrador, si su empresa lo tiene activado.</summary>
    public const string EliminarVentas = "EliminarVentas";
    public const string Administrador = "Administrador";
    public const string Desarrollador = "Desarrollador";

    public static void Configurar(AuthorizationOptions opciones)
    {
        // Por defecto todo exige sesión completa (sin clave temporal pendiente de cambio y con la membresía al día).
        opciones.FallbackPolicy = SesionCompleta().Build();
        opciones.DefaultPolicy = opciones.FallbackPolicy;

        opciones.AddPolicy(SesionIniciada, p => p.RequireAuthenticatedUser());
        opciones.AddPolicy(Inventario, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.Inventario)));
        opciones.AddPolicy(Registro, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.Registro)));
        opciones.AddPolicy(Produccion, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.Produccion)));
        opciones.AddPolicy(Ventas, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.Ventas)));
        opciones.AddPolicy(Clientes, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.Clientes)));
        opciones.AddPolicy(Caja, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.Caja)));
        opciones.AddPolicy(Resultados, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.Resultados)));
        opciones.AddPolicy(Asistencia, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.Asistencia)));
        opciones.AddPolicy(PuntoVenta, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.PuntoVenta)));
        opciones.AddPolicy(InventarioPuntoVenta, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.PuntoVenta),
            new InventarioPuntoVentaRequisito()));
        opciones.AddPolicy(EliminarVentas, p => ConEmpresa(p).AddRequirements(new AccesoModuloRequisito(ModulosSistema.PuntoVenta),
            new EliminarVentasRequisito()));
        // El Desarrollador entra a Administración aunque aún no haya escogido empresa (Configuraciones generales).
        opciones.AddPolicy(Administrador, p => SesionCompleta(p).RequireAssertion(c => c.User.NivelAcceso() >= NivelesAcceso.Total
            && (c.User.EmpresaId() is not null || c.User.NivelAcceso() >= NivelesAcceso.Desarrollador)));
        opciones.AddPolicy(Desarrollador, p => SesionCompleta(p).RequireAssertion(c => c.User.NivelAcceso() >= NivelesAcceso.Desarrollador));
    }

    /// <summary>Las opciones del menú trabajan con los datos de una empresa: sin ella no hay nada que mostrar.</summary>
    private static AuthorizationPolicyBuilder ConEmpresa(AuthorizationPolicyBuilder constructor) =>
        SesionCompleta(constructor).RequireAssertion(c => c.User.EmpresaId() is not null);

    private static AuthorizationPolicyBuilder SesionCompleta(AuthorizationPolicyBuilder? constructor = null) =>
        (constructor ?? new AuthorizationPolicyBuilder())
            .RequireAuthenticatedUser()
            .RequireAssertion(c => !c.User.HasClaim(Reclamos.DebeCambiarClave, "1"))
            .AddRequirements(new MembresiaAlDiaRequisito());
}

/// <summary>Exige que la empresa de la sesión tenga su membresía al día. Va en todas las páginas y la API (sesión completa).</summary>
public class MembresiaAlDiaRequisito : IAuthorizationRequirement;

public class MembresiaAlDiaManejador : AuthorizationHandler<MembresiaAlDiaRequisito>
{
    private readonly ContextoEmpresa _empresa;

    public MembresiaAlDiaManejador(ContextoEmpresa empresa)
    {
        _empresa = empresa;
    }

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext contexto, MembresiaAlDiaRequisito requisito)
    {
        if (!_empresa.MembresiaVencida) contexto.Succeed(requisito);
        return Task.CompletedTask;
    }
}

public class Sesiones
{
    public const string NombreCookie = "alimia.sesion";
    public static readonly TimeSpan Inactividad = TimeSpan.FromMinutes(20);

    public static void ConfigurarCookie(CookieAuthenticationOptions opciones)
    {
        opciones.Cookie.Name = NombreCookie;
        opciones.Cookie.HttpOnly = true;
        opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        opciones.Cookie.SameSite = SameSiteMode.Strict;
        opciones.Cookie.IsEssential = true;
        opciones.ExpireTimeSpan = Inactividad;
        opciones.SlidingExpiration = true;
        opciones.LoginPath = Paginas.Ingreso;

        // La API responde 401/403; las páginas llevan al ingreso, a cambiar la clave temporal, al letrero de membresía o al inicio.
        opciones.Events.OnRedirectToLogin = c =>
        {
            // Sin sesión válida: el navegador descarta páginas internas que haya guardado en caché.
            c.Response.Headers["Clear-Site-Data"] = "\"cache\"";
            return Responder(c, StatusCodes.Status401Unauthorized, Paginas.Ingreso);
        };
        opciones.Events.OnRedirectToAccessDenied = c =>
        {
            if (c.HttpContext.User.HasClaim(Reclamos.DebeCambiarClave, "1"))
                return Responder(c, StatusCodes.Status403Forbidden, Paginas.CambiarClave);
            if (!c.HttpContext.RequestServices.GetRequiredService<ContextoEmpresa>().MembresiaVencida)
                return Responder(c, StatusCodes.Status403Forbidden, Paginas.Inicio);
            // Con la pantalla ya abierta, el JS muestra el motivo.
            if (Paginas.EsDeDatos(c.Request)) throw new MembresiaVencidaException();
            return Responder(c, StatusCodes.Status403Forbidden, Paginas.Membresia);
        };
        opciones.Events.OnValidatePrincipal = ValidarAsync;
    }

    private static Task Responder(RedirectContext<CookieAuthenticationOptions> contexto, int estadoApi, string pagina)
    {
        if (Paginas.EsDeDatos(contexto.Request)) contexto.Response.StatusCode = estadoApi;
        else contexto.Response.Redirect(pagina);
        return Task.CompletedTask;
    }

    /// <summary>
    /// En cada petición confirma que el usuario siga activo, que su sello de seguridad no haya cambiado y que su
    /// empresa no esté suspendida, y anota si su membresía venció (MembresiaAlDiaRequisito). Cambiar la clave o reiniciar los métodos cambia el sello y cierra las demás sesiones.
    /// </summary>
    private static async Task ValidarAsync(CookieValidatePrincipalContext contexto)
    {
        var principal = contexto.Principal;
        if (principal is null || !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
        {
            contexto.RejectPrincipal();
            return;
        }

        // Aún no hay usuario en la petición: la empresa se toma de la cookie que se está validando.
        contexto.HttpContext.RequestServices.GetRequiredService<ContextoEmpresa>().Usar(principal.EmpresaId());
        var bd = contexto.HttpContext.RequestServices.GetRequiredService<AlimiaDbContext>();
        // El filtro por empresa ya descarta a quien no sea de la empresa de la sesión (salvo el Desarrollador, que es global).
        var actual = await bd.Usuarios.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new
            {
                u.Activo, u.SelloSeguridad,
                EmpresaActiva = u.EmpresaId == null || bd.Empresas.Any(e => e.Id == u.EmpresaId && e.Activa),
                MembresiaHasta = bd.Empresas.Where(e => e.Id == u.EmpresaId).Select(e => e.MembresiaHasta).FirstOrDefault()
            })
            .FirstOrDefaultAsync();

        if (actual is null || !actual.Activo || !actual.EmpresaActiva || actual.SelloSeguridad.ToString() != principal.FindFirstValue(Reclamos.Sello))
        {
            contexto.RejectPrincipal();
            await contexto.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }
        contexto.HttpContext.RequestServices.GetRequiredService<ContextoEmpresa>().MembresiaVencida = Membresia.Vencida(actual.MembresiaHasta);
    }

    /// <param name="empresaId">La del usuario; el Desarrollador (global) entra sin empresa o a la que escoja.</param>
    public static async Task IniciarAsync(HttpContext http, Usuario usuario, int? empresaId)
    {
        var reclamos = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.NombreCompleto),
            new(Reclamos.Nivel, (usuario.Rol?.NivelAcceso ?? 0).ToString()),
            new(Reclamos.Sello, usuario.SelloSeguridad.ToString())
        };
        if (usuario.DebeCambiarClave) reclamos.Add(new Claim(Reclamos.DebeCambiarClave, "1"));
        if (empresaId is not null) reclamos.Add(new Claim(Reclamos.Empresa, empresaId.Value.ToString()));

        // Se descarta cualquier cookie anterior: la sesión nueva siempre tiene un identificador nuevo.
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(reclamos, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = true });
    }
}

/// <summary>El secreto de la app autenticadora se guarda cifrado con la clave de máquina (Data Protection).</summary>
public class SecretosTotp
{
    private readonly IDataProtector _protector;

    public SecretosTotp(IDataProtectionProvider proveedor)
    {
        _protector = proveedor.CreateProtector("Alimia.Totp.v1");
    }

    public string Proteger(byte[] secreto) => _protector.Protect(Convert.ToBase64String(secreto));

    public byte[] Desproteger(string protegido) => Convert.FromBase64String(_protector.Unprotect(protegido));
}
