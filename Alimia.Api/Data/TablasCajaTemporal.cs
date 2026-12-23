using Microsoft.Data.SqlClient;

namespace Alimia.Api.Data;

/// <summary>
/// TEMPORAL (dic-2026): crea CierresCaja y BasesCaja (BaseDatos/cierres_caja.sql), Empresas.PermiteEliminarVentas
/// (BaseDatos/eliminar_ventas.sql) y las vistas del Punto de venta de cada empresa (BaseDatos/vistas_punto_venta.sql), Ventas.ClaveCobro
/// (BaseDatos/clave_cobro.sql), Empresas.MembresiaHasta (BaseDatos/membresia_empresas.sql), MovimientosCaja.FormaPago (BaseDatos/pagos_venta.sql) y
/// el motivo Retiro y MovimientoAnuladoId de MovimientosCaja (BaseDatos/retiros_caja.sql) al arrancar, porque tras la restauración del hosting no hay cómo ejecutar los scripts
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

IF COL_LENGTH('dbo.Ventas', 'ClaveCobro') IS NULL
    ALTER TABLE dbo.Ventas ADD ClaveCobro UNIQUEIDENTIFIER NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Ventas_Empresa_ClaveCobro' AND object_id = OBJECT_ID('dbo.Ventas'))
    EXEC (N'CREATE UNIQUE INDEX UQ_Ventas_Empresa_ClaveCobro ON dbo.Ventas (EmpresaId, ClaveCobro) WHERE ClaveCobro IS NOT NULL;');

IF COL_LENGTH('dbo.Empresas', 'MembresiaHasta') IS NULL
BEGIN
    ALTER TABLE dbo.Empresas ADD MembresiaHasta DATE NULL;
    EXEC (N'
        DECLARE @Hoy DATE = SYSDATETIME();
        UPDATE e SET MembresiaHasta = DATEADD(MONTH, m.Meses + CASE WHEN DATEADD(MONTH, m.Meses, r.Dia) > @Hoy THEN 0 ELSE 1 END, r.Dia)
        FROM dbo.Empresas e
        CROSS APPLY (SELECT CAST(e.FechaCreacion AS DATE) AS Dia) r
        CROSS APPLY (SELECT DATEDIFF(MONTH, r.Dia, @Hoy) AS Meses) m;');
END;

IF COL_LENGTH('dbo.MovimientosCaja', 'FormaPago') IS NULL
    ALTER TABLE dbo.MovimientosCaja ADD FormaPago VARCHAR(15) NULL
        CONSTRAINT CK_MovimientosCaja_FormaPago CHECK (FormaPago IN ('Efectivo', 'Transferencia', 'Tarjeta', 'Credito'));

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_MovimientosCaja_Motivo' AND definition LIKE '%Retiro%')
BEGIN
    IF OBJECT_ID('dbo.CK_MovimientosCaja_Motivo') IS NOT NULL
        ALTER TABLE dbo.MovimientosCaja DROP CONSTRAINT CK_MovimientosCaja_Motivo;
    ALTER TABLE dbo.MovimientosCaja ADD CONSTRAINT CK_MovimientosCaja_Motivo CHECK (Motivo IN
        ('Apertura', 'Manual', 'Venta', 'Planilla', 'Transferencia', 'Cuadre', 'Reverso', 'Abono', 'PagoPedido', 'Vale', 'Comision', 'Devolucion', 'Retiro'));
END;

IF COL_LENGTH('dbo.MovimientosCaja', 'MovimientoAnuladoId') IS NULL
    ALTER TABLE dbo.MovimientosCaja ADD MovimientoAnuladoId INT NULL;
IF OBJECT_ID('dbo.FK_MovimientosCaja_MovimientosAnulado') IS NULL
    EXEC (N'ALTER TABLE dbo.MovimientosCaja ADD CONSTRAINT FK_MovimientosCaja_MovimientosAnulado
        FOREIGN KEY (EmpresaId, MovimientoAnuladoId) REFERENCES dbo.MovimientosCaja (EmpresaId, Id);');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_MovimientosCaja_Empresa_MovimientoAnuladoId' AND object_id = OBJECT_ID('dbo.MovimientosCaja'))
    EXEC (N'CREATE UNIQUE INDEX UQ_MovimientosCaja_Empresa_MovimientoAnuladoId ON dbo.MovimientosCaja (EmpresaId, MovimientoAnuladoId)
        WHERE MovimientoAnuladoId IS NOT NULL;');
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
