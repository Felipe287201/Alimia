namespace Alimia.Api.Models;

/// <summary>
/// Una meta de una sección (Punto de venta › Meta de vendedores): cuántas prendas debe vender cada vendedor en un día y
/// cuánto gana al llegar. Cada sección puede tener varias (10, 20, 30…) y se suman las que alcanza. Las configura el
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
