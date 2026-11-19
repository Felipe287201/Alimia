using System.Collections.Concurrent;

namespace Alimia.Api.Seguridad;

/// <summary>
/// Límite de fallos por dirección IP y modo defensivo global.
/// Vive en memoria: si se reinicia el servidor, los contadores vuelven a cero.
/// </summary>
public class ProteccionIntentos
{
    public static readonly TimeSpan VentanaIp = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan BloqueoIp = TimeSpan.FromMinutes(15);
    public const int FallosPorIpNormal = 20;
    public const int FallosPorIpDefensivo = 5;

    public static readonly TimeSpan VentanaGlobal = TimeSpan.FromMinutes(5);
    public const int FallosGlobalesParaDefensivo = 100;
    public static readonly TimeSpan DuracionDefensivo = TimeSpan.FromMinutes(30);

    private readonly ConcurrentDictionary<string, RegistroIp> _ips = new();
    private readonly ConcurrentDictionary<string, Queue<DateTime>> _cupos = new();
    private readonly Queue<DateTime> _fallosGlobales = new();
    private readonly object _candadoGlobal = new();
    private DateTime _defensivoHasta = DateTime.MinValue;

    public bool ModoDefensivo => DateTime.UtcNow < _defensivoHasta;

    public bool IpBloqueada(string ip) =>
        _ips.TryGetValue(ip, out var registro) && registro.BloqueadaHasta > DateTime.UtcNow;

    /// <summary>Registra un fallo. Indica si la IP acaba de quedar bloqueada y si se acaba de activar el modo defensivo.</summary>
    public (bool IpRecienBloqueada, bool DefensivoRecienActivado) RegistrarFallo(string ip)
    {
        var ahora = DateTime.UtcNow;
        var defensivoActivado = RegistrarFalloGlobal(ahora);
        var limite = ModoDefensivo ? FallosPorIpDefensivo : FallosPorIpNormal;

        var registro = _ips.GetOrAdd(ip, _ => new RegistroIp());
        lock (registro)
        {
            Recortar(registro.Fallos, ahora - VentanaIp);
            registro.Fallos.Enqueue(ahora);
            if (registro.BloqueadaHasta <= ahora && registro.Fallos.Count >= limite)
            {
                registro.BloqueadaHasta = ahora + BloqueoIp;
                registro.Fallos.Clear();
                return (true, defensivoActivado);
            }
        }
        LimpiarSiCrece(ahora);
        return (false, defensivoActivado);
    }

    /// <summary>Cupo simple para acciones que no deben abusarse (por ejemplo, pedir correos de recuperación).</summary>
    public bool ConsumirCupo(string clave, int maximo, TimeSpan ventana)
    {
        var ahora = DateTime.UtcNow;
        var cola = _cupos.GetOrAdd(clave, _ => new Queue<DateTime>());
        lock (cola)
        {
            Recortar(cola, ahora - ventana);
            if (cola.Count >= maximo) return false;
            cola.Enqueue(ahora);
            return true;
        }
    }

    private bool RegistrarFalloGlobal(DateTime ahora)
    {
        lock (_candadoGlobal)
        {
            Recortar(_fallosGlobales, ahora - VentanaGlobal);
            _fallosGlobales.Enqueue(ahora);
            if (!ModoDefensivo && _fallosGlobales.Count >= FallosGlobalesParaDefensivo)
            {
                _defensivoHasta = ahora + DuracionDefensivo;
                return true;
            }
            return false;
        }
    }

    private void LimpiarSiCrece(DateTime ahora)
    {
        if (_ips.Count < 5000) return;
        foreach (var (ip, registro) in _ips)
        {
            lock (registro)
            {
                Recortar(registro.Fallos, ahora - VentanaIp);
                if (registro.Fallos.Count == 0 && registro.BloqueadaHasta <= ahora) _ips.TryRemove(ip, out _);
            }
        }
    }

    private static void Recortar(Queue<DateTime> cola, DateTime desde)
    {
        while (cola.Count > 0 && cola.Peek() < desde) cola.Dequeue();
    }

    private sealed class RegistroIp
    {
        public Queue<DateTime> Fallos { get; } = new();
        public DateTime BloqueadaHasta { get; set; } = DateTime.MinValue;
    }
}
