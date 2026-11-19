namespace Alimia.Api.Models;

/// <summary>A quién se le vende. Paga según su lista de precios; sin lista, el precio base de cada referencia.</summary>
public class Cliente : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    /// <summary>NIT o cédula, si lo tiene; no se repite.</summary>
    public string? Documento { get; set; }
    public string? NombreContacto { get; set; }
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    public int? ListaPrecioId { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }

    public ListaPrecio? ListaPrecio { get; set; }
}

/// <summary>
/// Cuánto paga un grupo de clientes (restaurantes, distribuidores…): un descuento sobre el precio base de cada
/// referencia y, para algunas, un precio especial que lo reemplaza.
/// </summary>
public class ListaPrecio : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Porcentaje (0 a menos de 100) que se descuenta del precio base.</summary>
    public decimal Descuento { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }

    public List<PrecioEspecial> Especiales { get; set; } = new();
    public List<Cliente> Clientes { get; set; } = new();
}

/// <summary>Precio fijo de una referencia en una lista, en lugar del precio base menos el descuento.</summary>
public class PrecioEspecial : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int ListaPrecioId { get; set; }
    public int ReferenciaId { get; set; }
    public decimal Precio { get; set; }

    public ListaPrecio? ListaPrecio { get; set; }
    public Referencia? Referencia { get; set; }
}
