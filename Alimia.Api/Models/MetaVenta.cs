namespace Alimia.Api.Models;

/// <summary>
/// Una meta de una sección (Punto de venta › Meta de vendedores): desde cuántas prendas en un día y cuánto gana por
/// cada prenda desde ahí hasta la siguiente meta. Cada sección puede tener varias (1, 20, 30…). Las configura el
/// administrador una vez; una sección sin metas no da comisión.
/// </summary>
public class MetaVenta : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public SeccionPrenda Seccion { get; set; }
    public int Prendas { get; set; }
    public decimal Valor { get; set; }
}
