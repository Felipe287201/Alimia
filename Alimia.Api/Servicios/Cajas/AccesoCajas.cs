using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Alimia.Api.Views.Ayudantes;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Cajas;

/// <summary>
/// Qué cajas ve y mueve quien hace la petición (las suyas; el administrador, todas), su saldo y si alcanza para sacar
/// plata. Lo usan la Caja y las cuentas por cobrar y por pagar.
/// </summary>
public class AccesoCajas
{
    private const string RecursoCaja = "La caja";

    private readonly AlimiaDbContext _contexto;
    private readonly IHttpContextAccessor _http;

    public AccesoCajas(AlimiaDbContext contexto, IHttpContextAccessor http)
    {
        _contexto = contexto;
        _http = http;
    }

    private System.Security.Claims.ClaimsPrincipal Usuario =>
        (_http.HttpContext ?? throw new InvalidOperationException("Sin petición HTTP.")).User;
    public int UsuarioId => Usuario.UsuarioId();
    public bool VeTodas => Usuario.NivelAcceso() >= NivelesAcceso.Total;

    /// <summary>Las cajas activas que esta persona ve y maneja.</summary>
    public IQueryable<Caja> Visibles()
    {
        var cajas = _contexto.Cajas.Where(c => c.Activo);
        if (VeTodas) return cajas;
        var usuarioId = UsuarioId;
        return cajas.Where(c => c.UsuarioResponsableId == usuarioId);
    }

    /// <summary>Cada caja con su saldo y su último cuadre, en orden: la principal primero y luego por nombre.</summary>
    public IQueryable<CajaDto> Proyectar(IQueryable<Caja> cajas) => cajas.AsNoTracking()
        .OrderByDescending(c => c.Principal).ThenBy(c => c.Nombre)
        .Select(c => new CajaDto(
            c.Id, c.Nombre, c.Tipo, c.UsuarioResponsableId,
            c.Responsable == null ? null : c.Responsable.Nombres + " " + c.Responsable.Apellidos,
            c.Principal,
            c.Movimientos.AsQueryable().Sum(ReglasCaja.ValorConSigno),
            _contexto.CuadresCaja.Where(q => q.CajaId == c.Id).Max(q => (DateTime?)q.FechaCuadre)));

    public async Task<decimal> SaldoAsync(int cajaId) =>
        await _contexto.MovimientosCaja.Where(m => m.CajaId == cajaId).SumAsync(ReglasCaja.ValorConSigno);

    /// <summary>Una caja que esta persona ve (de la que puede sacar plata o anotar en ella).</summary>
    public async Task<Caja> VisibleAsync(int id) =>
        await Visibles().AsNoTracking().FirstOrDefaultAsync(c => c.Id == id)
        ?? throw new RecursoNoEncontradoException(RecursoCaja, id);

    public async Task ValidarAlcanzaAsync(Caja caja, decimal valor)
    {
        var saldo = await SaldoAsync(caja.Id);
        if (valor > saldo)
            throw new ReglaNegocioException($"En {caja.Nombre} hay {Formatos.Pesos(saldo)}: no alcanza para sacar {Formatos.Pesos(valor)}.");
    }
}
