using Alimia.Api.Views.Ayudantes;

namespace Alimia.Api.Models.Vistas;

/// <summary>La tabla de inventario y si las unidades se pueden corregir ahí mismo (el administrador).</summary>
public record InventarioPrendasVista(InventarioPrendasDto Datos, bool CorrigeExistencias);

/// <summary>Consultar: la prenda leída y cuántas hay de cada uno de sus colores (vacío si no tiene colores).</summary>
public record PrendaConsultaVista(PrendaDto Prenda, IReadOnlyList<ColorPrendaDto> Colores)
{
    /// <summary>Lo que hay en el inventario de la prenda: con colores, la suma de todos; sin colores, la suya.</summary>
    public decimal Quedan => Colores.Count > 0 ? Colores.Sum(c => c.Hay) : Prenda.StockActual;
}
/// <summary>Meta de vendedores (solo el administrador): las metas configuradas de cada sección.</summary>
public record MetaVendedoresVista(IReadOnlyList<MetaVentaDto> Metas)
{
    public IReadOnlyList<MetaVentaDto> MetasDe(SeccionPrenda seccion) => Metas.Where(m => m.Seccion == seccion).ToList();
}

/// <summary>Una fila de las metas de una sección; vacía (Meta null): la plantilla para agregar.</summary>
public record FilaMetaVista(SeccionPrenda Seccion, int Indice, MetaVentaDto? Meta);

/// <summary>
/// Un renglón de Ventas del día: una prenda o una venta eliminada de su turno; sin ninguna, el turno que se cerró sin vender.
/// </summary>
/// <param name="Turno">Null: lo vendido después del último cierre.</param>
public record RenglonDia(TurnoCajaDto? Turno, PrendaVendidaDto? Prenda, VentaEliminadaDto? Eliminada = null);

/// <summary>
/// Ventas del día: una página de la tabla, con las prendas agrupadas por turno (lo que va de un cierre de caja al
/// siguiente), de lo último a lo primero: arriba, lo vendido después del último cierre. Es el historial de la caja: los
/// turnos que no vendieron y las ventas eliminadas también salen (sin sumar). Los totales de cada turno y del día son de todo el día.
/// </summary>
/// <param name="PuedeEliminar">Si quien la ve puede eliminar una venta registrada por error (Politicas.EliminarVentas).</param>
public record PrendasDiaVista(PrendasDiaDto Dia, IReadOnlyList<TurnoCajaDto> Turnos, int Pagina, bool PuedeEliminar)
{
    /// <summary>Un día fuerte trae muchas filas: se ven de a 25 (al imprimir salen todas).</summary>
    public const int FilasPorPagina = 25;

    public IReadOnlyList<RenglonDia> Renglones { get; } =
    [
        .. RenglonesDe(null, Dia, Turnos),
        .. Turnos.Reverse().SelectMany(t => RenglonesDe(t, Dia, Turnos).DefaultIfEmpty(new RenglonDia(t, null)))
    ];

    public PaginaResultado<RenglonDia> Filas => PaginaResultado<RenglonDia>.DeLista(Renglones, Pagina, FilasPorPagina);

    private static IEnumerable<RenglonDia> RenglonesDe(TurnoCajaDto? turno, PrendasDiaDto dia, IReadOnlyList<TurnoCajaDto> turnos) =>
    [
        .. dia.Prendas.Where(p => TurnoDe(p.Fecha, turnos) == turno).Select(p => new RenglonDia(turno, p)),
        .. dia.Eliminadas.Where(e => TurnoDe(e.Fecha, turnos) == turno).Select(e => new RenglonDia(turno, null, e))
    ];

    /// <summary>El turno en que se vendió; null si fue después del último cierre (o ese día no se cerró).</summary>
    private static TurnoCajaDto? TurnoDe(DateTime fecha, IReadOnlyList<TurnoCajaDto> turnos) =>
        turnos.FirstOrDefault(t => fecha >= t.Desde && fecha < t.Hasta);

    /// <summary>Los tiquetes con varias prendas, numerados en el orden en que salen.</summary>
    private readonly Dictionary<int, int> _tiquetesAgrupados = Dia.Prendas.GroupBy(p => p.VentaId).Where(g => g.Count() > 1)
        .Select((g, indice) => (g.Key, indice)).ToDictionary(t => t.Key, t => t.indice);

    /// <summary>
    /// La clase que marca con un mismo color las prendas de un tiquete (se alternan dos, para que no se confundan dos
    /// tiquetes seguidos); vacía si el tiquete lleva una sola.
    /// </summary>
    public string ClaseTiquete(int ventaId) => !_tiquetesAgrupados.TryGetValue(ventaId, out var indice) ? ""
        : indice % 2 == 0 ? "tiquete-agrupado" : "tiquete-agrupado tiquete-alterno";

    /// <summary>Cuántas prendas lleva el tiquete: al eliminarlo se van todas.</summary>
    public decimal PrendasDelTiquete(int ventaId) => Dia.Prendas.Where(p => p.VentaId == ventaId).Sum(p => p.Cantidad);

    public static string Titulo(TurnoCajaDto? turno) => turno is null ? "Sin cerrar" : $"Turno de {turno.Encargado}";

    public string Detalle(TurnoCajaDto? turno) => turno is not null
        ? $"Cierre N.º {turno.Id} · {Formatos.Hora(turno.Desde)} a {Formatos.Hora(turno.Hasta)}"
        : Turnos.Count == 0 ? "Ese día no se cerró la caja" : "Después del último cierre";

    /// <summary>
    /// Lo que se eliminó después de cerrar el turno: el cierre ya lo había contado. Null si no hay nada. A crédito no entró a caja.
    /// </summary>
    public string? EliminadoDespues(TurnoCajaDto? turno)
    {
        var ventas = Renglones.Where(r => turno is not null && r.Turno == turno).Select(r => r.Eliminada).OfType<VentaEliminadaDto>()
            .Where(e => e.FechaEliminada >= turno!.Hasta && !e.Formas.Contains(FormaPago.Credito)).ToList();
        return ventas.Count == 0 ? null
            : $"Eliminado después del cierre: {Formatos.Plural(ventas.Count, "venta")} · {Formatos.Pesos(-ventas.Sum(e => e.Valor))}";
    }

    /// <summary>Cuántas prendas y por cuánto se vendieron en el turno (en todo el día, no solo en esta página).</summary>
    public (decimal Prendas, decimal Valor) TotalesDe(TurnoCajaDto? turno)
    {
        var prendas = Renglones.Where(r => r.Turno == turno).Select(r => r.Prenda).OfType<PrendaVendidaDto>().ToList();
        return (prendas.Sum(p => p.Cantidad), prendas.Sum(p => p.Valor));
    }
}

/// <summary>Los retiros de la caja abierta y si quien los ve puede anular uno mal escrito (el administrador).</summary>
public record RetirosCajaVista(IReadOnlyList<RetiroCajaDto> Retiros, bool PuedeAnular);

/// <summary>Lo que se hace con la prenda que lee la pistola.</summary>
public enum ModoPuntoVenta { Vender, Consultar }

/// <summary>
/// Página del Punto de venta, con las vistas que tiene la empresa y puede ver quien entra (lo de las demás viene null): el
/// resumen (gráficas), las metas, lo que vendió cada vendedor hoy, la caja de hoy, las prendas vendidas hoy, las cuentas a donde llegan transferencias y tarjeta, las categorías,
/// tallas y colores de la tienda (filtros de la tabla, sugerencias y lista para escoger al crear o editar una prenda, y
/// Entrada › Colores), la tabla de inventario y las prendas ingresadas hoy.
/// </summary>
public record PuntoVentaVista(IReadOnlyList<string> Vistas, ResumenVista? Resumen, MetaVendedoresVista? Metas, MetasVendedoresDto? VentasVendedor,
    CajaAbiertaDto? Caja, PrendasDiaVista? PrendasDia,
    IReadOnlyList<CajaOpcionDto> Cuentas, IReadOnlyList<OpcionVendedorDto> Vendedores, IReadOnlyList<OpcionCategoriaDto> Categorias,
    IReadOnlyList<string> Tallas, IReadOnlyList<ColorTiendaDto> Colores, InventarioPrendasVista? Inventario,
    PrendasIngresadasDto? Ingresadas)
{
    /// <summary>Si la página trae esa vista (VistasPuntoVenta).</summary>
    public bool Ve(string vista) => Vistas.Contains(vista);

    public IReadOnlyList<Pestana> Pestanas => VistasPuntoVenta.Todas.Where(v => Ve(v.Clave)).Select(v => new Pestana(v.Clave, v.Nombre)).ToList();

    /// <summary>Entrada › Colores muestra de a 5 para que la lista no crezca sin fin.</summary>
    public const int ColoresPorPagina = 5;

    public PaginaResultado<ColorTiendaDto> PrimerosColores => PaginaResultado<ColorTiendaDto>.DeLista(Colores, 1, ColoresPorPagina);

    /// <summary>De dónde puede salir un retiro de la caja.</summary>
    public static readonly FormaPago[] FormasRetiro = [FormaPago.Efectivo, FormaPago.Transferencia];

    /// <summary>Formas de pago del mostrador (a crédito no: no hay cliente).</summary>
    public static readonly FormaPago[] FormasPago = [FormaPago.Efectivo, FormaPago.Transferencia, FormaPago.Tarjeta];

    /// <summary>Secciones que se escogen al crear una prenda (cada una con su meta de venta).</summary>
    public static readonly SeccionPrenda[] Secciones = Enum.GetValues<SeccionPrenda>();

    /// <summary>Billetes con que suelen pagar: botones de «¿Con cuánto paga?» para no escribirlos.</summary>
    public static readonly int[] BilletesComunes = [20_000, 50_000, 100_000];

    /// <summary>Encabezados de la tabla de inventario: texto, orden que aplica y si es número (va a la derecha).</summary>
    public static readonly (string Texto, OrdenInventario Orden, bool Numero)[] Columnas =
    [
        ("Prenda", OrdenInventario.Prenda, false), ("Color", OrdenInventario.Color, false), ("Talla", OrdenInventario.Talla, false), ("Costo", OrdenInventario.Costo, true),
        ("Precio", OrdenInventario.Precio, true), ("Cantidad actual", OrdenInventario.Hay, true), ("Total costo", OrdenInventario.ValorCosto, true),
        ("Total venta", OrdenInventario.Valor, true)
    ];

    /// <summary>En la dirección de las etiquetas: «hoja=true» las imprime juntas en hojas carta; si no, una por etiqueta del rollo.</summary>
    public const string ParametroHoja = "hoja";

    public static bool EnHoja(string? valor) => bool.TryParse(valor, out var enHoja) && enHoja;

    /// <summary>«el 14 ago 2026», o «del… al…» si son varios días.</summary>
    public static string Periodo(VendidoPeriodoDto p) =>
        p.Desde == p.Hasta ? $"el {Formatos.Dia(p.Desde)}" : $"del {Formatos.Dia(p.Desde)} al {Formatos.Dia(p.Hasta)}";

    /// <summary>Lo más vendido como barras (unidades).</summary>
    public static IReadOnlyList<Barra> Barras(IEnumerable<MasVendidaDto> masVendidas) =>
        masVendidas.Select(m => new Barra(m.Nombre, m.Unidades, $"{Formatos.Numero(m.Unidades)} vendidas", Formatos.Numero(m.Unidades))).ToList();

    /// <summary>Lo que vendió cada vendedor como barras (pesos).</summary>
    public static IReadOnlyList<Barra> Barras(IEnumerable<VendedorPuntoDto> vendedores) =>
        vendedores.Select(v => new Barra(v.Nombre, v.Total, Formatos.Pesos(v.Total), Formatos.Pesos(v.Total))).ToList();
    /// <summary>Pestañas a las que se vuelve después de imprimir.</summary>
    private static readonly string[] PestanasRegreso = ["vender", "entrada", "consultar", "caja", "ventas-dia", "inventario"];

    /// <summary>La pestaña de donde se mandó a imprimir; si no es una conocida, la indicada.</summary>
    public static string Regreso(string? pestana, string predeterminada) =>
        $"/puntoventa#{(PestanasRegreso.Contains(pestana) ? pestana : predeterminada)}";
}

/// <summary>El Resumen: lo vendido y las prendas que hay que comprar.</summary>
public record ResumenVista(ResumenPuntoDto Ventas, PrendasPorComprarVista PorComprar);

/// <summary>Resumen › Prendas por comprar: las agotadas y las que se están acabando (<see cref="FilaPrendaDto.UmbralPocas"/> o menos).</summary>
/// <param name="Prendas">De la que menos tiene a la que más.</param>
public record PrendasPorComprarVista(IReadOnlyList<FilaPrendaDto> Prendas, int Pagina)
{
    private const int PrendasPorPagina = 6;

    public int Agotadas => Prendas.Count(p => p.Agotada);
    public int PorAcabarse => Prendas.Count - Agotadas;
    public PaginaResultado<FilaPrendaDto> Filas => PaginaResultado<FilaPrendaDto>.DeLista(Prendas, Pagina, PrendasPorPagina);

    /// <summary>Entre menos quedan, más llena la barra: agotada, completa.</summary>
    public IReadOnlyList<Barra> Barras => Filas.Elementos.Select(p =>
    {
        var quedan = p.Agotada ? "Agotada" : $"{(p.Hay == 1 ? "Queda" : "Quedan")} {Formatos.Numero(p.Hay)}";
        return new Barra(Tallas.ConNombre(p.Nombre, p.Talla, p.Color), Lleno - Math.Max(p.Hay, 0), quedan, quedan,
            p.Agotada ? "estado-agotado" : "estado-agotarse", Lleno);
    }).ToList();

    private const decimal Lleno = FilaPrendaDto.UmbralPocas + 1;
}

/// <summary>Una fila de las gráficas de barras horizontales del Resumen (_Barras).</summary>
/// <param name="Descripcion">Lo que leen los lectores de pantalla después del texto («3 vendidas»).</param>
/// <param name="ValorTexto">Lo que se ve al lado del texto.</param>
/// <param name="Estado">Clase de estado que da el color (estado-agotado…); sin ella, el de siempre.</param>
/// <param name="Maximo">El valor de la barra completa; sin él, el mayor de la gráfica.</param>
public record Barra(string Texto, decimal Valor, string Descripcion, string ValorTexto, string? Estado = null, decimal? Maximo = null);
