using Alimia.Api.Data;
using Alimia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Empresas;

/// <summary>
/// Lo mínimo para que una empresa nueva funcione: cargos de partida, las categorías de su tipo de negocio, la caja principal (ahí
/// entra el efectivo de quien no tiene caja) y que los empleados vean Registro y Asistencia. Lo demás (sedes, áreas,
/// más cargos, categorías de Caja) lo crea su administrador. Se agrega al contexto, que debe estar ya en la empresa nueva.
/// </summary>
public static class DatosInicialesEmpresa
{
    public const string CargoAdministrador = "Administrador(a)";

    private static readonly (string Nombre, string Descripcion, int Nivel)[] Cargos =
    [
        (CargoAdministrador, "Dirige la operación del negocio", NivelesAcceso.Total),
        ("Auxiliar de bodega", "Recibe y organiza el inventario", NivelesAcceso.Inventario),
        ("Operario(a)", "Usa los insumos en producción", NivelesAcceso.Consulta)
    ];

    private static readonly string[] ModulosEmpleados = [ModulosSistema.Registro, ModulosSistema.Asistencia];

    /// <returns>El cargo para el primer administrador.</returns>
    public static async Task<Cargo> AgregarAsync(AlimiaDbContext contexto, TipoNegocio tipoNegocio)
    {
        var roles = await contexto.Roles.ToDictionaryAsync(r => r.NivelAcceso, r => r.Id);
        var cargos = Cargos.Select(c => new Cargo { Nombre = c.Nombre, Descripcion = c.Descripcion, RolSugeridoId = roles[c.Nivel] }).ToList();
        contexto.Cargos.AddRange(cargos);
        contexto.Categorias.AddRange(TiposNegocio.Categorias(tipoNegocio).Select(nombre => new Categoria { Nombre = nombre }));
        contexto.Cajas.Add(new Caja { Nombre = "Caja principal", Tipo = TipoCaja.Efectivo, Principal = true });
        contexto.RolesModulos.AddRange(
            from nivel in roles.Keys where nivel < NivelesAcceso.Supervisor
            from modulo in ModulosEmpleados
            select new RolModulo { RolId = roles[nivel], Modulo = modulo });
        return cargos.First(c => c.Nombre == CargoAdministrador);
    }
}
