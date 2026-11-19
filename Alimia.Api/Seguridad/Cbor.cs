using System.Buffers.Binary;
using System.Text;

namespace Alimia.Api.Seguridad;

/// <summary>
/// Lector CBOR mínimo (RFC 8949): lo justo para leer el attestationObject y las claves COSE de WebAuthn.
/// Enteros, bytes, texto, arreglos, mapas y simples (true/false/null).
/// </summary>
public sealed class LectorCbor
{
    private const int ProfundidadMaxima = 16;
    private readonly byte[] _datos;

    public LectorCbor(byte[] datos, int posicion = 0)
    {
        _datos = datos;
        Posicion = posicion;
    }

    public int Posicion { get; private set; }

    public object? Leer() => Leer(0);

    private object? Leer(int profundidad)
    {
        if (profundidad > ProfundidadMaxima) throw new FormatException("CBOR demasiado anidado.");

        var inicial = LeerByte();
        var tipoMayor = inicial >> 5;
        var adicional = inicial & 0x1F;

        if (tipoMayor == 7)
        {
            return adicional switch
            {
                20 => false,
                21 => true,
                22 => null,
                _ => throw new FormatException("Valor CBOR simple no soportado.")
            };
        }

        var argumento = LeerArgumento(adicional);
        switch (tipoMayor)
        {
            case 0:
                return checked((long)argumento);
            case 1:
                return -1 - checked((long)argumento);
            case 2:
                return LeerBytes(Longitud(argumento));
            case 3:
                return Encoding.UTF8.GetString(LeerBytes(Longitud(argumento)));
            case 4:
            {
                var cantidad = Longitud(argumento);
                var lista = new List<object?>(Math.Min(cantidad, 64));
                for (var i = 0; i < cantidad; i++) lista.Add(Leer(profundidad + 1));
                return lista;
            }
            case 5:
            {
                var cantidad = Longitud(argumento);
                var mapa = new Dictionary<object, object?>();
                for (var i = 0; i < cantidad; i++)
                {
                    var clave = Leer(profundidad + 1) ?? throw new FormatException("Clave CBOR nula.");
                    mapa[clave] = Leer(profundidad + 1);
                }
                return mapa;
            }
            default:
                throw new FormatException("Tipo CBOR no soportado.");
        }
    }

    private ulong LeerArgumento(int adicional) => adicional switch
    {
        < 24 => (ulong)adicional,
        24 => LeerByte(),
        25 => BinaryPrimitives.ReadUInt16BigEndian(LeerBytes(2)),
        26 => BinaryPrimitives.ReadUInt32BigEndian(LeerBytes(4)),
        27 => BinaryPrimitives.ReadUInt64BigEndian(LeerBytes(8)),
        _ => throw new FormatException("Longitud CBOR indefinida no soportada.")
    };

    private int Longitud(ulong argumento)
    {
        if (argumento > (ulong)(_datos.Length - Posicion)) throw new FormatException("Longitud CBOR fuera de rango.");
        return (int)argumento;
    }

    private byte LeerByte()
    {
        if (Posicion >= _datos.Length) throw new FormatException("CBOR incompleto.");
        return _datos[Posicion++];
    }

    private byte[] LeerBytes(int cantidad)
    {
        if (Posicion + cantidad > _datos.Length) throw new FormatException("CBOR incompleto.");
        var resultado = _datos.AsSpan(Posicion, cantidad).ToArray();
        Posicion += cantidad;
        return resultado;
    }
}
