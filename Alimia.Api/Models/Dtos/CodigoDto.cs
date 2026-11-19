using System.ComponentModel.DataAnnotations;

namespace Alimia.Api.Models.Dtos;

/// <summary>Código de 6 dígitos de la app autenticadora; lo usan el ingreso y la reconfirmación.</summary>
public class CodigoDto
{
    [Required(ErrorMessage = "Escribe el código de 6 dígitos."), StringLength(10)]
    public string Codigo { get; set; } = string.Empty;
}
