namespace Alimia.Api.Models.Vistas;

/// <summary>Formulario de referencia: nueva o edición, con los insumos que se pueden poner en la receta.</summary>
public class ReferenciaFormularioVista
{
    public int? Id { get; init; }
    public bool EsNueva => Id is null;
    public ReferenciaGuardarDto Datos { get; init; } = new();
    public required IReadOnlyList<InsumoRecetaDto> Insumos { get; init; }

    public string Titulo => EsNueva ? "Nueva referencia" : "Editar referencia";
}

/// <summary>Una fila de la receta (la plantilla vacía va en blanco, sin cantidad 0).</summary>
public record FilaRecetaVista(int Indice, LineaRecetaDto Linea, IReadOnlyList<InsumoRecetaDto> Insumos, bool EnBlanco = false);
