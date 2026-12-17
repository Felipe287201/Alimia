using Microsoft.Data.SqlClient;

namespace Alimia.Api.Data;

/// <summary>
/// TEMPORAL (dic-2026): crea CierresCaja y BasesCaja (BaseDatos/cierres_caja.sql), Empresas.PermiteEliminarVentas
/// (BaseDatos/eliminar_ventas.sql) y las vistas del Punto de venta de cada empresa (BaseDatos/vistas_punto_venta.sql) al arrancar, porque tras la restauración del hosting no hay cómo ejecutar los scripts
/// desde fuera. Si ya existen no hace nada. Quitar esta clase y
/// su llamada en Program.cs en cuanto las tablas estén en producción.
/// </summary>
public static class TablasCajaTemporal
{
    private const string Script = """
IF OBJECT_ID('dbo.CierresCaja') IS NULL
BEGIN
    CREATE TABLE dbo.CierresCaja (
        Id                 INT IDENTITY(1,1) NOT NULL,
        EmpresaId          INT               NOT NULL CONSTRAINT DF_CierresCaja_EmpresaId DEFAULT CAST(SESSION_CONTEXT(N'EmpresaId') AS INT),
        Desde              DATETIME2         NOT NULL,
        FechaCierre        DATETIME2         NOT NULL,
        CantidadVentas     INT               NOT NULL,
        Efectivo           DECIMAL(14,2)     NOT NULL,
        Transferencias     DECIMAL(14,2)     NOT NULL,
        Tarjetas           DECIMAL(14,2)     NOT NULL,
        UsuarioRegistroId  INT               NOT NULL,
        Base               DECIMAL(14,2)     NOT NULL CONSTRAINT DF_CierresCaja_Base DEFAULT 0,
        CONSTRAINT PK_CierresCaja PRIMARY KEY (Id),
        CONSTRAINT FK_CierresCaja_Empresas FOREIGN KEY (EmpresaId) REFERENCES dbo.Empresas (Id),
        CONSTRAINT FK_CierresCaja_UsuariosRegistro FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios (Id),
        CONSTRAINT UQ_CierresCaja_Empresa_Id UNIQUE (EmpresaId, Id)
    );
    CREATE INDEX IX_CierresCaja_Empresa_FechaCierre ON dbo.CierresCaja (EmpresaId, FechaCierre);
END;

IF OBJECT_ID('dbo.BasesCaja') IS NULL
BEGIN
    CREATE TABLE dbo.BasesCaja (
        Id                 INT IDENTITY(1,1) NOT NULL,
        EmpresaId          INT               NOT NULL CONSTRAINT DF_BasesCaja_EmpresaId DEFAULT CAST(SESSION_CONTEXT(N'EmpresaId') AS INT),
        FechaRegistro      DATETIME2         NOT NULL,
        Valor              DECIMAL(14,2)     NOT NULL,
        UsuarioRegistroId  INT               NOT NULL,
        CONSTRAINT PK_BasesCaja PRIMARY KEY (Id),
        CONSTRAINT FK_BasesCaja_Empresas FOREIGN KEY (EmpresaId) REFERENCES dbo.Empresas (Id),
        CONSTRAINT FK_BasesCaja_UsuariosRegistro FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios (Id),
        CONSTRAINT UQ_BasesCaja_Empresa_Id UNIQUE (EmpresaId, Id),
        CONSTRAINT CK_BasesCaja_Valor CHECK (Valor >= 0)
    );
    CREATE INDEX IX_BasesCaja_Empresa_FechaRegistro ON dbo.BasesCaja (EmpresaId, FechaRegistro);
END;

IF COL_LENGTH('dbo.BasesCaja', 'UsuarioCajaId') IS NULL
    ALTER TABLE dbo.BasesCaja ADD UsuarioCajaId INT NULL CONSTRAINT FK_BasesCaja_UsuariosCaja REFERENCES dbo.Usuarios (Id);

IF COL_LENGTH('dbo.CierresCaja', 'UsuarioCajaId') IS NULL
    ALTER TABLE dbo.CierresCaja ADD UsuarioCajaId INT NULL CONSTRAINT FK_CierresCaja_UsuariosCaja REFERENCES dbo.Usuarios (Id);

IF COL_LENGTH('dbo.Empresas', 'PermiteEliminarVentas') IS NULL
    ALTER TABLE dbo.Empresas ADD PermiteEliminarVentas BIT NOT NULL CONSTRAINT DF_Empresas_PermiteEliminarVentas DEFAULT 0;

INSERT INTO dbo.EmpresasModulos (EmpresaId, Modulo)
SELECT m.EmpresaId, v.Modulo
FROM dbo.EmpresasModulos m
CROSS JOIN (VALUES ('puntoventa/vender'), ('puntoventa/entrada'), ('puntoventa/consultar'), ('puntoventa/caja'),
                   ('puntoventa/ventas-dia'), ('puntoventa/inventario'), ('puntoventa/resumen'), ('puntoventa/metas'),
                   ('puntoventa/ventas-vendedor')) AS v (Modulo)
WHERE m.Modulo = 'puntoventa'
  AND NOT EXISTS (SELECT 1 FROM dbo.EmpresasModulos x WHERE x.EmpresaId = m.EmpresaId AND x.Modulo LIKE 'puntoventa/%');

""";

    public static async Task CrearAsync(string? cadenaConexion, ILogger registro)
    {
        try
        {
            await using var conexion = new SqlConnection(cadenaConexion);
            await conexion.OpenAsync();
            await using var comando = new SqlCommand(Script, conexion);
            await comando.ExecuteNonQueryAsync();
        }
        catch (SqlException error)
        {
            registro.LogError(error, "No se pudieron crear las tablas de cierre de caja.");
        }
    }
}
