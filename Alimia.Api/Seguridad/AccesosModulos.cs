using System.Security.Claims;
using Alimia.Api.Data;
using Alimia.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Seguridad;

/// <summary>
/// Qué opciones del menú puede usar cada persona: solo las que tiene su empresa (EmpresasModulos, las decide el
/// Desarrollador). De ellas, Administrador y Desarrollador usan todas; los demás, las que el Administrador le dio a su
/// rol (RolesModulos). El rol se reconoce por su nivel, que es único.
/// </summary>
public class AccesosModulos
{
    private readonly AlimiaDbContext _contexto;

    public AccesosModulos(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<string>> ModulosDeAsync(ClaimsPrincipal usuario)
    {
        // Las opciones trabajan con datos de una empresa: el Desarrollador que aún no entra a una no ve ninguna.
        if (usuario.EmpresaId() is not { } empresaId) return [];
        var nivel = usuario.NivelAcceso();
        var habilitados = DeLaEmpresa(empresaId);
        if (nivel >= NivelesAcceso.Supervisor) return await habilitados.ToListAsync();
        return await _contexto.RolesModulos.AsNoTracking()
            .Where(rm => rm.Rol!.NivelAcceso == nivel && habilitados.Contains(rm.Modulo))
            .Select(rm => rm.Modulo)
            .ToListAsync();
    }

    /// <summary>Si puede usar al menos una de las opciones (y la empresa la tiene).</summary>
    public async Task<bool> PermiteAsync(ClaimsPrincipal usuario, params string[] modulos)
    {
        if (usuario.EmpresaId() is not { } empresaId) return false;
        var nivel = usuario.NivelAcceso();
        var habilitados = DeLaEmpresa(empresaId).Where(m => modulos.Contains(m));
        return nivel >= NivelesAcceso.Supervisor
            ? await habilitados.AnyAsync()
            : await _contexto.RolesModulos.AnyAsync(rm => rm.Rol!.NivelAcceso == nivel && habilitados.Contains(rm.Modulo));
    }

    /// <summary>Las opciones del menú que el Desarrollador le dio a la empresa (sin las vistas del Punto de venta).</summary>
    public IQueryable<string> DeLaEmpresa(int empresaId) =>
        Modulos(empresaId).Where(m => !m.StartsWith(VistasPuntoVenta.Prefijo));

    /// <summary>Las vistas del Punto de venta que tiene la empresa de la sesión (VistasPuntoVenta).</summary>
    public async Task<IReadOnlyList<string>> VistasPuntoVentaAsync(ClaimsPrincipal usuario)
    {
        if (usuario.EmpresaId() is not { } empresaId) return [];
        return await Modulos(empresaId).Where(m => m.StartsWith(VistasPuntoVenta.Prefijo))
            .Select(m => m.Substring(VistasPuntoVenta.Prefijo.Length)).ToListAsync();
    }

    private IQueryable<string> Modulos(int empresaId) =>
        _contexto.EmpresasModulos.AsNoTracking().Where(m => m.EmpresaId == empresaId).Select(m => m.Modulo);
}

/// <summary>Exige poder usar al menos una de estas opciones del menú.</summary>
public class AccesoModuloRequisito : IAuthorizationRequirement
{
    public AccesoModuloRequisito(params string[] modulos)
    {
        Modulos = modulos;
    }

    public string[] Modulos { get; }
}

/// <summary>
/// Exige que la empresa tenga al menos una de estas vistas del Punto de venta. Se suma a la política de la acción, que dice
/// quién de la empresa la puede usar.
/// </summary>
public class VistaPuntoVentaAttribute : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    public VistaPuntoVentaAttribute(params string[] vistas)
    {
        Vistas = vistas;
    }

    public string[] Vistas { get; }

    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [this];
}

public class VistaPuntoVentaManejador : AuthorizationHandler<VistaPuntoVentaAttribute>
{
    private readonly AccesosModulos _accesos;

    public VistaPuntoVentaManejador(AccesosModulos accesos)
    {
        _accesos = accesos;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext contexto, VistaPuntoVentaAttribute requisito)
    {
        if (contexto.User.Identity?.IsAuthenticated == true
            && (await _accesos.VistasPuntoVentaAsync(contexto.User)).Intersect(requisito.Vistas).Any())
            contexto.Succeed(requisito);
    }
}

/// <summary>
/// Exige poder eliminar ventas del Punto de venta: el administrador, si el Desarrollador se lo activó a su empresa
/// (Administración › Empresas); el Desarrollador, siempre.
/// </summary>
public class EliminarVentasRequisito : IAuthorizationRequirement;

public class EliminarVentasManejador : AuthorizationHandler<EliminarVentasRequisito>
{
    private readonly AlimiaDbContext _contexto;

    public EliminarVentasManejador(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext contexto, EliminarVentasRequisito requisito)
    {
        var usuario = contexto.User;
        if (usuario.Identity?.IsAuthenticated != true) return;
        var nivel = usuario.NivelAcceso();
        if (nivel >= NivelesAcceso.Desarrollador
            || (nivel >= NivelesAcceso.Total && await _contexto.Empresas.AnyAsync(e => e.Id == usuario.EmpresaId() && e.PermiteEliminarVentas)))
            contexto.Succeed(requisito);
    }
}

/// <summary>
/// Exige el permiso de la persona de ver el inventario del Punto de venta (costos y existencias). Quien supervisa lo
/// tiene siempre; a los demás se lo da el administrador en su usuario.
/// </summary>
public class InventarioPuntoVentaRequisito : IAuthorizationRequirement;

public class InventarioPuntoVentaManejador : AuthorizationHandler<InventarioPuntoVentaRequisito>
{
    private readonly AlimiaDbContext _contexto;

    public InventarioPuntoVentaManejador(AlimiaDbContext contexto)
    {
        _contexto = contexto;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext contexto, InventarioPuntoVentaRequisito requisito)
    {
        var usuario = contexto.User;
        if (usuario.Identity?.IsAuthenticated != true) return;
        if (usuario.NivelAcceso() >= NivelesAcceso.Supervisor
            || await _contexto.Usuarios.AnyAsync(u => u.Id == usuario.UsuarioId() && u.PuedeVerInventario))
            contexto.Succeed(requisito);
    }
}

public class AccesoModuloManejador : AuthorizationHandler<AccesoModuloRequisito>
{
    private readonly AccesosModulos _accesos;

    public AccesoModuloManejador(AccesosModulos accesos)
    {
        _accesos = accesos;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext contexto, AccesoModuloRequisito requisito)
    {
        if (contexto.User.Identity?.IsAuthenticated == true && await _accesos.PermiteAsync(contexto.User, requisito.Modulos))
            contexto.Succeed(requisito);
    }
}
