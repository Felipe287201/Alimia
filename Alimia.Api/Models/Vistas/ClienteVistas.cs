namespace Alimia.Api.Models.Vistas;

/// <summary>Página de Clientes: los clientes y las listas de precios.</summary>
public record ClientesVista(FilasClientesVista Clientes, FilasListasVista Listas);

/// <summary>Crear y cambiar clientes y listas es del administrador; los demás solo los ven.</summary>
public record FilasClientesVista(IReadOnlyList<ClienteDto> Clientes, bool PuedeEditar);

public record FilasListasVista(IReadOnlyList<ListaPrecioDto> Listas, bool PuedeEditar);

/// <summary>Campos del cliente (vacíos para crear) y las listas para elegir.</summary>
public record FormularioClienteVista(ClienteDto? Cliente, IReadOnlyList<ListaPrecioDto> Listas);
