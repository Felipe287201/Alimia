using Alimia.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Servicios.Inicio;

/// <summary>
/// Guía «Primeros pasos» del administrador: el orden para dejar Alimia lista, de los datos base a la primera venta y el
/// cuadre. Cada paso se da por hecho cuando ya existe lo que pide, así que se marca solo a medida que se trabaja.
/// </summary>
public class InicioServicio : IInicioServicio
{
    private readonly AlimiaDbContext _db;

    public InicioServicio(AlimiaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PasoInicioDto>> PrimerosPasosAsync(CancellationToken cancelacion = default) =>
    [
        new("Usuarios y accesos",
            "Crea a cada persona con su perfil y, en «Accesos por perfil», elige qué opciones del menú ve cada perfil.",
            "/administracion#usuarios", await _db.Usuarios.CountAsync(u => u.Activo, cancelacion) > 1),
        new("Proveedores", "Crea a quién le compras: nombre, NIT, contacto y teléfono.",
            "/productos#proveedores", await _db.Proveedores.AnyAsync(p => p.Activo, cancelacion)),
        new("Insumos", "Crea cada insumo con su unidad de medida, costo, stock mínimo y qué proveedor lo vende.",
            "/productos/nuevo", await _db.Productos.AnyAsync(p => p.Activo, cancelacion)),
        new("Existencias de hoy", "En Registro › Conteo, escribe lo que hay de verdad en bodega de cada insumo.",
            "/registro", await _db.Productos.AnyAsync(p => p.Activo && p.StockActual > 0, cancelacion)),
        new("Referencias y recetas", "Crea lo que produces y vendes, con su precio y la receta (cuánto gasta de cada insumo).",
            "/productos#referencias", await _db.Referencias.AnyAsync(r => r.Activo && r.Receta.Any(), cancelacion)),
        new("Listas de precios", "Crea las listas (por ruta o canal) con su descuento o precios especiales.",
            "/clientes#listas", await _db.ListasPrecios.AnyAsync(l => l.Activo, cancelacion)),
        new("Clientes", "Crea los clientes y asígnale a cada uno su lista de precios.",
            "/clientes#clientes", await _db.Clientes.AnyAsync(c => c.Activo, cancelacion)),
        new("Cajas y categorías", "Crea las cajas de efectivo y las cuentas, con su responsable, y revisa las categorías de ingresos y gastos.",
            "/caja#cajas", await _db.Cajas.AnyAsync(c => c.Activo, cancelacion)),
        new("Forma de pago de los vendedores", "En Ventas › Quincena › Forma de pago: fijo, porcentaje y tramos de cada vendedor.",
            "/ventas#quincena", await _db.ComisionesVendedores.AnyAsync(cancelacion), Opcional: true),
        new("Plan de producción", "En Producción › Plan del día, pon la capacidad y cuánto producir de cada referencia.",
            "/produccion#plan", await _db.PlanesProduccion.AnyAsync(cancelacion)),
        new("Registrar lo producido", "En el plan del día, «Registrar» cuántas salieron: descuenta los insumos y suma al producto terminado.",
            "/produccion#plan", await _db.PlanesProduccionReferencias.AnyAsync(p => p.CantidadProducida != null, cancelacion)),
        new("Primera venta", "En Ventas › Nueva venta, elige el cliente, la forma de pago y las cantidades.",
            "/ventas#nueva", await _db.Ventas.AnyAsync(cancelacion)),
        new("Planilla de ruta", "Si vendes en ruta: abre la planilla, carga el carro y ciérrala al volver.",
            "/ventas#ruta", await _db.PlanillasRuta.AnyAsync(cancelacion), Opcional: true),
        new("Cuadre de caja", "En Caja, cuenta el efectivo de cada caja y cuádrala con lo que dice el sistema.",
            "/caja#cajas", await _db.CuadresCaja.AnyAsync(cancelacion))
    ];
}
