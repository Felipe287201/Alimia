namespace Alimia.Api.Models;

public class Proveedor : IDeEmpresa
{
    public int EmpresaId { get; set; }
    public int Id { get; set; }
    public string Nit { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? NombreContacto { get; set; }
    public string? Telefono { get; set; }
    public string? CorreoElectronico { get; set; }
    public string? Direccion { get; set; }
    public bool Activo { get; set; } = true;

    public List<ProductoProveedor> ProductosProveedores { get; set; } = new();
}
