using Alimia.Api.Models;

namespace Alimia.Api.Servicios.Empresas;

/// <summary>Cómo se llama cada tipo de sistema en pantalla y en la auditoría.</summary>
public static class ReglasEmpresa
{
    public static string Nombre(TipoSistema tipo) => tipo switch
    {
        TipoSistema.Pos => "Sistema POS",
        _ => "Sistema completo"
    };
}
