using System.ComponentModel.DataAnnotations;
using Alimia.Api.Models;

namespace Alimia.Api.Models.Dtos;

/// <summary>Prenda leída con la pistola (o buscada por nombre), con su color y talla en el nombre. Sin precio de venta no se puede vender.</summary>
public record PrendaDto(int Id, string Codigo, string? CodigoBarras, string Nombre, string Categoria, decimal? PrecioVenta,
    decimal StockActual, string UnidadMedida);

/// <summary>Cuántas hay de un color de la prenda consultada (mismo nombre y talla).</summary>
/// <param name="Tono">#rrggbb; vacío si el color no está en la lista de la tienda.</param>
public record ColorPrendaDto(string Color, string? Tono, decimal Hay);

/// <summary>Lo que se buscó: una prenda, varias que coinciden por nombre o ninguna.</summary>
public record BusquedaPrendaDto(string Texto, IReadOnlyList<PrendaDto> Prendas);

public class VenderDto
{
    [EnumDataType(typeof(FormaPago), ErrorMessage = "Elige cómo pagó.")]
    public FormaPago FormaPago { get; set; }

    /// <summary>Transferencia o tarjeta: a qué cuenta llegó la plata (vacío si no hay cuentas creadas).</summary>
    public int? CuentaId { get; set; }

    /// <summary>Si pagó con varias formas: cuánto con cada una (suman lo que paga). Vacío: todo con FormaPago.</summary>
    public List<PagoVentaDto> Pagos { get; set; } = [];

    [MinLength(1, ErrorMessage = "Escanea al menos una prenda.")]
    public List<LineaInsumoVentaDto> Lineas { get; set; } = [];

    /// <summary>Quién vendió: el equipo es de todos, así que no se toma de la sesión.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Elige quién vendió.")]
    public int VendedorId { get; set; }

    /// <summary>Lo que se le rebaja al cliente sobre lo que se lleva; 0 si no hay descuento.</summary>
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El descuento no puede ser negativo.")]
    public decimal Descuento { get; set; }

    /// <summary>Si es un cambio: lo que el cliente devuelve de otro tiquete (se descuenta de lo que paga).</summary>
    public DevolverVentaDto? Cambio { get; set; }

    /// <summary>Identifica este cobro: si se repite porque se cayó la red, no se guarda otra venta.</summary>
    public Guid? Clave { get; set; }
}

public record VentaPuntoDto(int Id);

/// <summary>Prenda creada desde el punto de venta, con las que llegaron. El código y el de barras los pone Alimia.</summary>
public class PrendaNuevaDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(Tallas.Maxima, ErrorMessage = "La talla admite hasta 20 caracteres.")]
    public string? Talla { get; set; }

    [StringLength(Colores.Maximo, ErrorMessage = "El color admite hasta 30 caracteres.")]
    public string? Color { get; set; }

    /// <summary>Si no existe en la empresa, se crea.</summary>
    [Required(ErrorMessage = "Escribe o elige la categoría."), StringLength(60, ErrorMessage = "La categoría admite hasta 60 caracteres.")]
    public string Categoria { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escoge la sección."), EnumDataType(typeof(SeccionPrenda), ErrorMessage = "Escoge la sección.")]
    public SeccionPrenda? Seccion { get; set; }

    [Range(typeof(decimal), "1", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe el precio de venta.")]
    public decimal PrecioVenta { get; set; }

    /// <summary>Lo que costó cada una; vacío si no se sabe.</summary>
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El costo no puede ser negativo.")]
    public decimal? Costo { get; set; }

    [Range(0, 9999, ErrorMessage = "Escribe cuántas llegaron (de 0 a 9999).")]
    public int Cantidad { get; set; }
}

public record PrendaCreadaDto(int Id, int Cantidad);

/// <summary>La prenda que ya tiene ese nombre, talla y color: lo que llega se le suma en vez de crear otra con otro código.</summary>
/// <param name="Nombre">Con su color y talla, si tiene.</param>
public record PrendaExistenteDto(int Id, string Nombre, decimal Hay, decimal? PrecioVenta);

/// <summary>Entrada › Ingresar prenda existente: las primeras que coinciden y cuántas son en total.</summary>
public record PrendasExistentesDto(IReadOnlyList<PrendaExistenteDto> Elementos, int TotalCoincidencias);

/// <summary>Llegaron más de una prenda que ya existe: se suman a sus existencias, con el mismo código.</summary>
public class SumarUnidadesDto
{
    [Range(1, 9999, ErrorMessage = "Escribe cuántas llegaron (de 1 a 9999).")]
    public int Cantidad { get; set; }

    /// <summary>Lo que costó cada una; vacío si no se sabe. El costo de la prenda queda en el promedio.</summary>
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El costo no puede ser negativo.")]
    public decimal? Costo { get; set; }

    /// <summary>El precio de venta nuevo; vacío para dejar el que tiene.</summary>
    [Range(typeof(decimal), "1", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El precio de venta debe ser mayor que cero.")]
    public decimal? PrecioVenta { get; set; }
}

/// <summary>Prendas ingresadas entre dos fechas (incluidas), de a una página.</summary>
/// <param name="Llegaron">Las unidades que entraron en esas fechas.</param>
/// <param name="Corregidas">Lo que se quitó (negativo) o se agregó al corregir en esas fechas.</param>
public record PrendasIngresadasDto(DateOnly Desde, DateOnly Hasta, PaginaResultado<PrendaIngresadaDto> Filas, decimal Llegaron, decimal Corregidas);

/// <param name="Prenda">Con su color y talla, si tiene.</param>
/// <param name="Motivo">Inicial (prenda nueva), Compra (llegó más de una que ya existía) o Ajuste (corrección).</param>
/// <param name="Cantidad">Negativa si la corrección quitó unidades.</param>
/// <param name="Hay">Las que quedan hoy.</param>
/// <param name="Activa">Falso si la prenda ya se eliminó del inventario.</param>
public record PrendaIngresadaDto(int ProductoId, DateTime Fecha, string Prenda, MotivoMovimiento Motivo, decimal Cantidad, string Registro,
    decimal Hay, bool Activa)
{
    /// <summary>Lo que llegó y todavía se puede quitar.</summary>
    public bool SeCorrige => Motivo != MotivoMovimiento.Ajuste && Activa && Hay > 0;
}

/// <summary>Unidades que sobran de una prenda (ej. se escribieron 11 y eran 10): se restan como ajuste.</summary>
public class QuitarUnidadesDto
{
    [Range(1, 9999, ErrorMessage = "Escribe cuántas quitas (de 1 a 9999).")]
    public int Cantidad { get; set; }
}

/// <summary>Lo que de verdad hay de una prenda (ej. decía 10 y son 5): la diferencia queda como ajuste. Solo el administrador.</summary>
public class CorregirExistenciasDto
{
    [Range(0, 9999, ErrorMessage = "Escribe cuántas hay (de 0 a 9999).")]
    public int Hay { get; set; }
}

/// <param name="Nombre">Con su color y talla, si tiene.</param>
/// <param name="Hay">Las existencias después de sumar, quitar o corregir.</param>
public record ExistenciasPrendaDto(string Nombre, decimal Hay);

public record OpcionCategoriaDto(int Id, string Nombre);

/// <summary>Categoría con cuántas prendas activas tiene (con prendas no se puede desactivar).</summary>
public record CategoriaPrendasDto(int Id, string Nombre, int Prendas);

public class NombreCategoriaDto
{
    [Required(ErrorMessage = "Escribe el nombre de la categoría."), StringLength(60, ErrorMessage = "La categoría admite hasta 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>Color de la tienda con cuántas prendas activas lo usan (en uso no se puede eliminar).</summary>
public record ColorTiendaDto(int Id, string Nombre, string Tono, int Prendas);

public class ColorGuardarDto
{
    [Required(ErrorMessage = "Escribe el nombre del color."), StringLength(Colores.Maximo, ErrorMessage = "El color admite hasta 30 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escoge el tono del color."), RegularExpression(Colores.PatronTono, ErrorMessage = "Escoge el tono del color.")]
    public string Tono { get; set; } = string.Empty;
}

/// <summary>Etiquetas para pegar: por cada prenda, una por unidad (todas con su mismo código).</summary>
public record EtiquetasDto(string Empresa, IReadOnlyList<EtiquetaPrendaDto> Prendas);

/// <param name="Nombre">Con su color y talla, si tiene.</param>
public record EtiquetaPrendaDto(string Nombre, string CodigoBarras, decimal? PrecioVenta, int Cantidad);

/// <summary>Columnas de la tabla de inventario por las que se puede ordenar.</summary>
public enum OrdenInventario { Prenda, Color, Talla, Costo, Precio, Hay, ValorCosto, Valor }

public class InventarioFiltro
{
    [StringLength(80)]
    public string? Buscar { get; set; }

    public int? CategoriaId { get; set; }

    [StringLength(Tallas.Maxima)]
    public string? Talla { get; set; }

    [StringLength(Colores.Maximo)]
    public string? Color { get; set; }

    /// <summary>Solo las que se están acabando (<see cref="FilaPrendaDto.UmbralPocas"/> o menos).</summary>
    public bool Pocas { get; set; }

    public OrdenInventario Orden { get; set; } = OrdenInventario.Prenda;
    public bool Descendente { get; set; }
}

/// <summary>Una fila de la tabla de inventario, como en su hoja de cálculo.</summary>
public record FilaPrendaDto(int Id, string Codigo, string Nombre, string? Color, string? Talla, int CategoriaId, string Categoria, decimal Costo,
    decimal? Precio, decimal Hay)
{
    /// <summary>Con estas o menos sale en el filtro «Solo las que se acaban».</summary>
    public const int UmbralPocas = 5;

    /// <summary>Lo que se espera recibir al vender lo que hay, a su precio de venta.</summary>
    public decimal Valor => Hay * (Precio ?? 0);
    /// <summary>Lo invertido en lo que hay, a su costo.</summary>
    public decimal ValorCosto => Hay * Costo;
    public bool Agotada => Hay <= 0;
}

/// <summary>La tabla con sus totales (de lo que se ve con el filtro).</summary>
public record InventarioPrendasDto(IReadOnlyList<FilaPrendaDto> Filas, InventarioFiltro Filtro)
{
    public decimal TotalHay => Filas.Sum(f => f.Hay);
    public decimal TotalValor => Filas.Sum(f => f.Valor);
    public decimal TotalCosto => Filas.Sum(f => f.ValorCosto);

    /// <summary>Las prendas de cada categoría, por nombre de categoría y en el orden de la tabla.</summary>
    public IReadOnlyList<CategoriaInventarioDto> PorCategoria => Filas.GroupBy(f => new { f.CategoriaId, f.Categoria }).OrderBy(g => g.Key.Categoria)
        .Select(g => new CategoriaInventarioDto(g.Key.CategoriaId, g.Key.Categoria, g.ToList())).ToList();
}

/// <summary>Una categoría del inventario con sus prendas (cada color y talla es una fila).</summary>
public record CategoriaInventarioDto(int Id, string Nombre, IReadOnlyList<FilaPrendaDto> Filas)
{
    public decimal Hay => Filas.Sum(f => f.Hay);
}

/// <summary>Las prendas marcadas en la tabla para eliminarlas juntas.</summary>
public class EliminarPrendasDto
{
    [MinLength(1, ErrorMessage = "Marca al menos una prenda.")]
    public List<int> Ids { get; set; } = [];
}

/// <summary>Lo que se cambia de una prenda desde la tabla (✏️). Sus existencias cambian con ventas y entradas.</summary>
public class EditarPrendaDto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(Tallas.Maxima, ErrorMessage = "La talla admite hasta 20 caracteres.")]
    public string? Talla { get; set; }

    [StringLength(Colores.Maximo, ErrorMessage = "El color admite hasta 30 caracteres.")]
    public string? Color { get; set; }

    [Required(ErrorMessage = "Escribe o elige la categoría."), StringLength(60, ErrorMessage = "La categoría admite hasta 60 caracteres.")]
    public string Categoria { get; set; } = string.Empty;

    [Range(typeof(decimal), "1", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe el precio de venta.")]
    public decimal PrecioVenta { get; set; }

    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "El costo no puede ser negativo.")]
    public decimal? Costo { get; set; }
}

/// <summary>Tiquete de la venta para el cliente.</summary>
public record TiqueteDto(string Empresa, string? Nit, VentaDetalleDto Venta, decimal? Recibido)
{
    /// <summary>Lo que se le dio de vueltas: lo recibido menos la parte que pagó en efectivo.</summary>
    public decimal? Cambio => Recibido is { } recibido && Venta.Pagos.FirstOrDefault(p => p.FormaPago == FormaPago.Efectivo) is { } efectivo
        && recibido >= efectivo.Valor ? recibido - efectivo.Valor : null;
}

/// <summary>Ventas de cada uno de los últimos días, y cuánto, quién y qué se vendió en un periodo (hoy, al abrir).</summary>
public record ResumenPuntoDto(IReadOnlyList<VentaDiaDto> Dias, VendidoPeriodoDto Periodo);

/// <summary>Entre dos fechas (incluidas): lo que vendió cada vendedor, de mayor a menor, y lo que más se vendió.</summary>
public record VendidoPeriodoDto(DateOnly Desde, DateOnly Hasta, IReadOnlyList<VendedorPuntoDto> Vendedores, IReadOnlyList<MasVendidaDto> MasVendidas)
{
    /// <summary>Todo lo vendido, en pesos.</summary>
    public decimal Total => Vendedores.Sum(v => v.Total);
}

/// <param name="Total">Lo que vendió, en pesos.</param>
public record VendedorPuntoDto(string Nombre, decimal Total);

/// <summary>
/// Meta de vendedores: las metas que cumplió cada persona entre dos fechas (un día o un rango), por sección, y la
/// comisión que suman. Las metas son por día. Sin anuladas ni lo devuelto.
/// </summary>
/// <param name="Desde">Primer día, incluido.</param>
/// <param name="Hasta">Último día, incluido.</param>
/// <param name="Metas">Las metas configuradas de todas las secciones (las columnas de la tabla), de menos a más prendas.</param>
public record MetasVendedoresDto(DateOnly Desde, DateOnly Hasta, IReadOnlyList<MetaVentaDto> Metas, IReadOnlyList<VendedorMetaDto> Vendedores)
{
    public bool UnDia => Desde == Hasta;

    public IReadOnlyList<MetaVentaDto> MetasDe(SeccionPrenda seccion) => Metas.Where(m => m.Seccion == seccion).ToList();
}

/// <param name="Secciones">Todas las secciones, en el orden de <see cref="SeccionPrenda"/> (en cero si no vendió de esa).</param>
public record VendedorMetaDto(string Nombre, IReadOnlyList<AvanceMetaDto> Secciones)
{
    /// <summary>La comisión de todas las metas cumplidas (no el valor de las prendas).</summary>
    public decimal Comision => Secciones.Sum(s => s.Comision);
}

/// <summary>
/// Las prendas que vendió de una sección frente a sus metas, que son tramos por día: cada prenda se paga al valor de la
/// meta en la que cae, desde las prendas de esa meta hasta antes de la siguiente (con 1 → $500 y 20 → $2.000, un día de
/// 25 prendas gana 19 × $500 + 6 × $2.000 = $21.500). Con varios días se revisa día por día: 15 prendas un día y 10
/// otro no llegan a la de 20.
/// </summary>
/// <param name="Metas">Cada meta de la sección, de menos a más prendas, con las prendas que se pagaron a su valor.</param>
public record AvanceMetaDto(SeccionPrenda Seccion, IReadOnlyList<MetaCumplidaDto> Metas)
{
    public decimal Comision => Metas.Sum(m => m.Comision);

    /// <param name="metas">Las de la sección, de menos a más prendas.</param>
    /// <param name="prendasPorDia">Las prendas que vendió de la sección cada día.</param>
    public static AvanceMetaDto Calcular(SeccionPrenda seccion, IReadOnlyList<MetaVentaDto> metas, IReadOnlyList<decimal> prendasPorDia) =>
        new(seccion, metas.Select((meta, i) =>
        {
            int? siguiente = i + 1 < metas.Count ? metas[i + 1].Prendas : null;
            return new MetaCumplidaDto(meta.Prendas, meta.Valor, prendasPorDia.Sum(p => PrendasDelTramo(p, meta.Prendas, siguiente)));
        }).ToList());

    /// <summary>De las prendas de un día, las que caen desde la prenda <paramref name="desde"/> hasta antes de la siguiente meta.</summary>
    private static decimal PrendasDelTramo(decimal prendasDia, int desde, int? siguiente)
    {
        var hasta = siguiente is { } s ? Math.Min(prendasDia, s - 1) : prendasDia;
        return Math.Max(hasta - desde + 1, 0);
    }
}

/// <param name="Valor">Lo que gana por cada prenda de su tramo.</param>
/// <param name="PrendasPagadas">Las prendas que se le pagaron a este valor (sumando todos los días).</param>
public record MetaCumplidaDto(int Prendas, decimal Valor, decimal PrendasPagadas)
{
    public bool Cumplida => PrendasPagadas > 0;
    public decimal Comision => PrendasPagadas * Valor;
}

/// <summary>Una meta de una sección: desde cuántas prendas en un día y cuánto gana por cada prenda de su tramo.</summary>
public class MetaVentaDto
{
    [Required(ErrorMessage = "Falta la sección."), EnumDataType(typeof(SeccionPrenda), ErrorMessage = "Falta la sección.")]
    public SeccionPrenda? Seccion { get; set; }

    [Range(1, 99999, ErrorMessage = "Escribe cuántas prendas (de 1 a 99999).")]
    public int Prendas { get; set; }

    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe cuánto gana.")]
    public decimal Valor { get; set; }
}

public record VentaDiaDto(DateOnly Dia, decimal Total);

/// <param name="Nombre">Con su color y talla, si tiene.</param>
public record MasVendidaDto(string Nombre, decimal Unidades);

/// <summary>
/// La caja del Punto de venta en un periodo: la base con que empezó y lo vendido por forma de pago, sin lo devuelto. El
/// total es lo vendido: efectivo, transferencias y tarjeta, sin contar la base ni restar los retiros.
/// </summary>
public record CuentasCajaDto(int CantidadVentas, decimal Base, decimal Efectivo, decimal Transferencias, decimal Tarjetas)
{
    public decimal Total => Efectivo + Transferencias + Tarjetas;

    /// <summary>La plata que alguien sacó en el periodo, en orden (también lo anulado, que no resta).</summary>
    public IReadOnlyList<RetiroCajaDto> Retiros { get; init; } = [];

    public decimal RetiradoEfectivo => Retirado(FormaPago.Efectivo);
    public decimal RetiradoTransferencia => Retirado(FormaPago.Transferencia);

    /// <summary>El efectivo que debe haber: la base y lo vendido en efectivo, menos lo retirado en efectivo.</summary>
    public decimal EfectivoEnCaja => Base + Efectivo - RetiradoEfectivo;

    /// <summary>Lo que queda en la cuenta de lo vendido por transferencia.</summary>
    public decimal TransferenciasQueQuedan => Transferencias - RetiradoTransferencia;

    private decimal Retirado(FormaPago forma) => Retiros.Where(r => r.Anulacion is null && r.FormaPago == forma).Sum(r => r.Valor);
}

/// <summary>Plata que se sacó de la caja: cuándo, quién se la llevó y para qué.</summary>
/// <param name="FormaPago">Si salió del efectivo o por transferencia.</param>
/// <param name="Anulacion">Si estaba mal escrito y se anuló; null si vale.</param>
public record RetiroCajaDto(int Id, DateTime Fecha, string Persona, string? Motivo, decimal Valor, FormaPago FormaPago, AnulacionRetiroDto? Anulacion);

/// <summary>Quién anuló un retiro, cuándo y por qué.</summary>
public record AnulacionRetiroDto(DateTime Fecha, string Persona, string? Motivo);

/// <summary>Sacar plata de la caja abierta: del efectivo o por transferencia.</summary>
public class RetirarCajaDto
{
    [Range(typeof(decimal), "1", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Escribe cuánto se retira.")]
    public decimal Valor { get; set; }

    [AllowedValues(FormaPago.Efectivo, FormaPago.Transferencia, ErrorMessage = "Elige si sale en efectivo o por transferencia.")]
    public FormaPago FormaPago { get; set; } = FormaPago.Efectivo;

    /// <summary>Por transferencia: de qué cuenta sale.</summary>
    public int? CuentaId { get; set; }

    /// <summary>Quién se lleva la plata: el equipo es de todos, así que no se toma de la sesión.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Elige quién retira la plata.")]
    public int PersonaId { get; set; }

    [Required(ErrorMessage = "Escribe para qué se retira."), StringLength(250, ErrorMessage = "El motivo admite hasta 250 caracteres.")]
    public string Motivo { get; set; } = string.Empty;
}

/// <summary>La base de la caja abierta: el efectivo con que se abre y quién tiene la caja.</summary>
public class BaseCajaDto
{
    [Range(typeof(decimal), "0", "9999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "La base no puede ser negativa.")]
    public decimal Valor { get; set; }

    /// <summary>Quién tiene la caja: el equipo es de todos, así que no se toma de la sesión.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Elige quién tiene la caja.")]
    public int EncargadoId { get; set; }
}

/// <summary>La caja abierta: desde el último cierre de hoy (o el comienzo del día) y lo que lleva vendido.</summary>
/// <param name="EncargadoId">Quién tiene la caja; null si aún no se ha guardado la base.</param>
/// <param name="Personas">Quiénes pueden tenerla.</param>
/// <param name="Pendiente">Turno de un día anterior que nadie cerró; null si no hay.</param>
public record CajaAbiertaDto(DateTime Desde, CuentasCajaDto Cuentas, int? EncargadoId, IReadOnlyList<OpcionVendedorDto> Personas,
    TurnoPendienteDto? Pendiente);

/// <summary>Un turno de un día anterior que quedó sin cerrar.</summary>
/// <param name="EncargadoId">Quién tenía la caja; null si ese día nadie guardó la base.</param>
public record TurnoPendienteDto(DateOnly Dia, CuentasCajaDto Cuentas, int? EncargadoId);

public class CerrarPendienteDto
{
    public DateOnly Dia { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Elige quién tenía la caja.")]
    public int EncargadoId { get; set; }
}

/// <summary>Un cierre guardado: lo que se vendió en su periodo y quién tenía la caja.</summary>
public record CierreCajaDto(int Id, DateTime Desde, DateTime FechaCierre, string Encargado, CuentasCajaDto Cuentas);

public record CierreRegistradoDto(int Id);

/// <summary>Un turno de la caja: lo que va del cierre anterior (o el comienzo del día) a este cierre, y quién tenía la caja.</summary>
public record TurnoCajaDto(int Id, DateTime Desde, DateTime Hasta, string Encargado);

/// <summary>Lo que contó el cierre y se eliminó después, por forma de pago (el cierre guardado no cambia).</summary>
public record EliminadoCierreDto(FormaPago FormaPago, decimal Valor);

/// <summary>Tiquete del cierre, para la impresora POS.</summary>
/// <param name="VentasEliminadas">Cuántas ventas son (una pagada con varias formas cuenta una vez).</param>
public record TiqueteCierreDto(string Empresa, CierreCajaDto Cierre, IReadOnlyList<EliminadoCierreDto> Eliminado, int VentasEliminadas)
{
    public decimal TotalCorregido => Cierre.Cuentas.Total - Eliminado.Sum(e => e.Valor);
}

/// <summary>Una prenda vendida en el día: en qué tiquete, a qué hora, quién la vendió y lo que quedó (sin lo devuelto).</summary>
/// <param name="Prenda">Con su color y talla, si tiene.</param>
/// <param name="Descuento">Su parte del descuento de la venta.</param>
public record PrendaVendidaDto(int VentaId, DateTime Fecha, string Prenda, decimal Cantidad, decimal Precio, string Vendedor, decimal Descuento)
{
    /// <summary>Con qué se pagó su tiquete (varias, si pagó una parte con cada una).</summary>
    public IReadOnlyList<FormaPago> Formas { get; init; } = [];

    /// <summary>Lo que de verdad se cobró por ella.</summary>
    public decimal Valor => Cantidad * Precio - Descuento;
}

/// <summary>Una vez que se vendió la prenda buscada: qué día, en qué tiquete, cuántas quedaron vendidas y quién la vendió.</summary>
public record SalidaPrendaDto(int VentaId, DateTime Fecha, string? Color, string? Talla, decimal Cantidad, string Vendedor);

/// <summary>Una referencia (el nombre de la prenda, con todos sus colores y tallas) y cada vez que se vendió, la más reciente primero.</summary>
/// <param name="Unidades">Cuántas se vendieron entre todas sus ventas.</param>
public record ReferenciaVendidaDto(string Nombre, decimal Unidades, IReadOnlyList<SalidaPrendaDto> Salidas);

/// <summary>Las referencias vendidas de lo buscado, de a una página, la más vendida primero.</summary>
/// <param name="PorFechas">Se buscó solo entre unas fechas, no en todas.</param>
public record SalidasPrendaDto(string Texto, PaginaResultado<ReferenciaVendidaDto> Referencias, bool PorFechas);

/// <summary>Una venta de ese día que se eliminó: ya no suma, pero queda en el historial con quién la quitó y cuándo.</summary>
/// <param name="Prendas">Cada prenda con cuántas eran.</param>
/// <param name="Valor">Lo que salió de la caja al eliminarla.</param>
/// <param name="Formas">Con qué se había pagado (varias, si pagó una parte con cada una).</param>
/// <param name="Motivo">La observación de quien la eliminó.</param>
public record VentaEliminadaDto(int VentaId, DateTime Fecha, IReadOnlyList<string> Prendas, decimal Cantidad, decimal Valor, IReadOnlyList<FormaPago> Formas,
    string Vendedor, string Elimino, DateTime FechaEliminada, string? Motivo);

/// <summary>Las prendas vendidas en un día y las ventas que se eliminaron de ese día.</summary>
public record PrendasDiaDto(string Empresa, DateOnly Dia, IReadOnlyList<PrendaVendidaDto> Prendas, IReadOnlyList<VentaEliminadaDto> Eliminadas)
{
    public decimal TotalPrendas => Prendas.Sum(p => p.Cantidad);
}
