namespace Alimia.Api.Models;

/// <summary>
/// Vistas (pestañas) del Punto de venta, en el orden en que salen. El Desarrollador marca cuáles tiene cada empresa en
/// Administración › Empresas: toda vista nueva se agrega aquí y sale sola en esa lista, apagada para las empresas que ya
/// existen. Se guardan con las opciones del menú (EmpresasModulos) como «puntoventa/caja».
/// </summary>
public static class VistasPuntoVenta
{
    public const string Vender = "vender";
    public const string Entrada = "entrada";
    public const string Ingresadas = "ingresadas";
    public const string Consultar = "consultar";
    public const string Caja = "caja";
    public const string VentasDia = "ventas-dia";
    public const string Inventario = "inventario";
    public const string Resumen = "resumen";
    public const string Metas = "metas";
    public const string VentasVendedor = "ventas-vendedor";

    public record Vista(string Clave, string Nombre, string Descripcion);

    public static readonly IReadOnlyList<Vista> Todas =
    [
        new(Vender, "Vender", "Cobrar con la pistola e imprimir el tiquete. Siempre va: es lo básico del Punto de venta."),
        new(Entrada, "Entrada", "Crear prendas y sus colores, y registrar devoluciones y cambios."),
        new(Ingresadas, "Prendas ingresadas", "Lo que llegó cada día, para revisarlo y corregirlo. La ve quien tenga permiso de ver el inventario."),
        new(Consultar, "Consultar", "Ver el precio de una prenda y cuántas quedan."),
        new(Caja, "Caja", "Base, quién tiene la caja, lo vendido hoy y cerrar caja."),
        new(VentasDia, "Ventas del día", "Historial de lo vendido por turno."),
        new(Inventario, "Inventario", "Existencias, costos, categorías y etiquetas. La ve quien tenga ese permiso en su usuario."),
        new(Resumen, "Resumen", "Gráficas de ventas. Solo la ve el administrador."),
        new(Metas, "Meta de vendedores", "Configurar las metas y lo que gana el vendedor. Solo la ve el administrador."),
        new(VentasVendedor, "Ventas por vendedor", "Lo que vendió cada vendedor frente a las metas.")
    ];

    /// <summary>Con lo que empiezan en EmpresasModulos; las opciones del menú no llevan «/».</summary>
    public const string Prefijo = ModulosSistema.PuntoVenta + "/";

    public static string Modulo(string vista) => Prefijo + vista;

    public static bool Existe(string clave) => Todas.Any(v => v.Clave == clave);
}
