using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Alimia.Api.Seguridad;

/// <summary>
/// Empresa con la que trabaja esta petición: la de la sesión, o la que fija el ingreso (antes de que exista sesión)
/// o la tablet de asistencia. Vacía = solo lo global (el Desarrollador antes de entrar a una empresa).
/// </summary>
public class ContextoEmpresa
{
    private readonly IHttpContextAccessor _http;
    private bool _fijada;
    private int? _empresaId;

    public ContextoEmpresa(IHttpContextAccessor http)
    {
        _http = http;
    }

    /// <summary>La empresa de la sesión no ha renovado su membresía (lo dice Sesiones al validarla). Al Desarrollador nunca se le vence.</summary>
    public bool MembresiaVencida { get; set; }

    public int? EmpresaId => _fijada ? _empresaId : _http.HttpContext?.User.EmpresaId();

    /// <summary>Trabaja con esta empresa durante el resto de la petición.</summary>
    public void Usar(int? empresaId)
    {
        _fijada = true;
        _empresaId = empresaId;
    }
}

/// <summary>
/// Le dice a SQL Server, en cada conexión, de qué empresa es la petición (SESSION_CONTEXT 'EmpresaId'): la
/// Seguridad por filas (PoliticaEmpresas) oculta y bloquea las filas de las demás aunque una consulta olvide filtrar.
/// </summary>
public class EmpresaEnConexion : DbCommandInterceptor, IDbConnectionInterceptor
{
    private const string Instruccion = "EXEC sp_set_session_context @key = N'EmpresaId', @value = @EmpresaId;";

    private readonly ContextoEmpresa _empresa;
    // La conexión se abre y se cierra en cada consulta (y al abrirla SQL Server olvida el valor): se vuelve a decir.
    private bool _aplicada;
    private int? _aplicadaA;

    public EmpresaEnConexion(ContextoEmpresa empresa)
    {
        _empresa = empresa;
    }

    public void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData) => _aplicada = false;

    public Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        _aplicada = false;
        return Task.CompletedTask;
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Aplicar(command);
        return result;
    }

    public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Aplicar(command);
        return result;
    }

    public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        Aplicar(command);
        return result;
    }

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        await AplicarAsync(command, cancellationToken);
        return result;
    }

    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        await AplicarAsync(command, cancellationToken);
        return result;
    }

    public override async ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        await AplicarAsync(command, cancellationToken);
        return result;
    }

    private void Aplicar(DbCommand consulta)
    {
        using var comando = Preparar(consulta);
        comando?.ExecuteNonQuery();
    }

    private async Task AplicarAsync(DbCommand consulta, CancellationToken cancelacion)
    {
        await using var comando = Preparar(consulta);
        if (comando is not null) await comando.ExecuteNonQueryAsync(cancelacion);
    }

    /// <summary>El comando que fija la empresa, o null si la conexión ya la tiene.</summary>
    private DbCommand? Preparar(DbCommand consulta)
    {
        var empresa = _empresa.EmpresaId;
        if (_aplicada && _aplicadaA == empresa) return null;

        var comando = consulta.Connection!.CreateCommand();
        comando.Transaction = consulta.Transaction;
        comando.CommandText = Instruccion;
        var valor = comando.CreateParameter();
        valor.ParameterName = "@EmpresaId";
        valor.DbType = DbType.Int32;
        valor.Value = (object?)empresa ?? DBNull.Value;
        comando.Parameters.Add(valor);

        _aplicada = true;
        _aplicadaA = empresa;
        return comando;
    }
}
