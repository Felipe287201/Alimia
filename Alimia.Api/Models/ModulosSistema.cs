namespace Alimia.Api.Models;

/// <summary>
/// Opciones del menú que el Administrador da por perfil. La clave es la dirección de la opción (/productos…),
/// con la que se arma el menú y se marca la opción abierta; debe estar también en CK_RolesModulos_Modulo.
/// </summary>
public static class ModulosSistema
{
    public const string Inventario = "productos";
    public const string Registro = "registro";
    public const string Produccion = "produccion";
    public const string Ventas = "ventas";
    public const string Clientes = "clientes";
    public const string Caja = "caja";
    public const string Resultados = "resultados";
    public const string Asistencia = "asistencia";
    public const string PuntoVenta = "puntoventa";

    public record Modulo(string Clave, string Nombre, string Descripcion, string Icono);

    /// <summary>Opción que aún no existe: solo el Administrador la ve en el menú, como aviso de lo que viene.</summary>
    public record ModuloProximo(string Nombre, string Icono);

    public static readonly IReadOnlyList<Modulo> Todos =
    [
        new(Inventario, "Inventario", "Analizar existencias, alertas, consumo y pedidos; crear, editar y desactivar insumos.", "caja"),
        new(Registro, "Registro", "Registrar entradas y salidas, recibir pedidos y contar.", "portapapeles"),
        new(Produccion, "Producción", "Planear la producción del día, registrar lo producido y contar el producto terminado.", "olla"),
        new(Ventas, "Ventas", "Registrar sus ventas a clientes desde el celular, ver las del día y su quincena.", "recibo"),
        new(Clientes, "Clientes", "Ver los clientes y sus listas de precios (crearlos y cambiarlos es del administrador).", "personas"),
        new(Caja, "Caja", "Ver el saldo de sus cajas, anotar ingresos y gastos, transferir y cuadrar.", "billete"),
        new(Resultados, "Resultados", "Ver el estado de resultados y el inventario valorizado de un período.", "grafica"),
        new(Asistencia, "Asistencia", "Marcar su ingreso con foto y su salida.", "reloj"),
        new(PuntoVenta, "Punto de venta", "Vender, dar entrada y consultar prendas con la pistola, e imprimir tiquetes y etiquetas.", "codigo-barras")
    ];

    public static readonly IReadOnlyList<ModuloProximo> Proximos = [];

    /// <summary>
    /// Opciones de una empresa con Sistema POS: solo el Punto de venta (ahí mismo se crean las prendas), con las vistas que
    /// se le escojan (VistasPuntoVenta). Sus ventas igual entran a Caja por dentro, aunque la opción no se vea.
    /// </summary>
    public static readonly IReadOnlyList<string> SistemaPos = [PuntoVenta];

    public static bool Existe(string clave) => Todos.Any(m => m.Clave == clave);
}
