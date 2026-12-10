using Alimia.Api.Data;
using Alimia.Api.Models;

namespace Alimia.Api.Servicios.PuntoVenta;

/// <summary>La empresa de la sesión: su nombre va en tiquetes y etiquetas, y guarda la base de la caja.</summary>
public static class Tienda
{
    public static IQueryable<Empresa> Actual(AlimiaDbContext contexto)
    {
        var empresaId = contexto.EmpresaActual;
        return contexto.Empresas.Where(e => e.Id == empresaId);
    }
}
