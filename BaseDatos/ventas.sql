/* =============================================================================
   Alimia · Ventas a clientes
   - Opción «Ventas» del menú (se da por perfil en Accesos por perfil): el vendedor registra sus ventas.
   - Cada venta: cliente (o ninguno: precio base), referencias y cantidades. El precio lo pone el sistema según la
     lista de precios del cliente y queda guardado tal cual se cobró, con el costo de ese momento.
   - Se paga de contado (efectivo, transferencia, tarjeta) o a crédito (solo con cliente: queda debiendo).
   - Vender saca producto terminado (salida «Venta»); anular una venta (el administrador) lo devuelve (entrada «Anulacion»).
   Va después de clientes.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

/* ---------------------------------------------------------------- Opción del menú
   En una base nueva RolesModulos la crea accesos_perfiles.sql (ya con «ventas»). */
IF OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints
                   WHERE name = 'CK_RolesModulos_Modulo' AND definition LIKE '%ventas%')
    ALTER TABLE dbo.RolesModulos DROP CONSTRAINT CK_RolesModulos_Modulo;
GO
IF OBJECT_ID('dbo.RolesModulos') IS NOT NULL AND OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NULL
    ALTER TABLE dbo.RolesModulos ADD CONSTRAINT CK_RolesModulos_Modulo
        CHECK (Modulo IN ('productos', 'registro', 'produccion', 'ventas', 'clientes', 'asistencia'));
GO

-- Primera vez: venden los empleados. Si ningún perfil la tiene aún, se les da a los que están por debajo de
-- Administrador; luego se cambia en Administración › Usuarios › Accesos por perfil.
IF OBJECT_ID('dbo.RolesModulos') IS NOT NULL
    IF NOT EXISTS (SELECT 1 FROM dbo.RolesModulos WHERE Modulo = 'ventas')
        INSERT INTO dbo.RolesModulos (RolId, Modulo)
        SELECT r.Id, 'ventas' FROM dbo.Roles r WHERE r.NivelAcceso < 50;
GO

/* ---------------------------------------------------------------- Ventas */
IF OBJECT_ID('dbo.Ventas') IS NULL
BEGIN
    CREATE TABLE dbo.Ventas (
        Id                  INT IDENTITY(1,1) NOT NULL,
        ClienteId           INT               NULL,       -- vacío: venta sin cliente, a precio base
        FormaPago           VARCHAR(15)       NOT NULL,
        Total               DECIMAL(14,2)     NOT NULL,
        Observacion         NVARCHAR(250)     NULL,
        FechaVenta          DATETIME2         NOT NULL CONSTRAINT DF_Ventas_FechaVenta DEFAULT SYSDATETIME(),
        UsuarioVendedorId   INT               NOT NULL,
        Anulada             BIT               NOT NULL CONSTRAINT DF_Ventas_Anulada DEFAULT 0,
        FechaAnulacion      DATETIME2         NULL,
        UsuarioAnulacionId  INT               NULL,
        MotivoAnulacion     NVARCHAR(250)     NULL,
        CONSTRAINT PK_Ventas                    PRIMARY KEY (Id),
        CONSTRAINT FK_Ventas_Clientes           FOREIGN KEY (ClienteId)          REFERENCES dbo.Clientes(Id),
        CONSTRAINT FK_Ventas_UsuariosVendedor   FOREIGN KEY (UsuarioVendedorId)  REFERENCES dbo.Usuarios(Id),
        CONSTRAINT FK_Ventas_UsuariosAnulacion  FOREIGN KEY (UsuarioAnulacionId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_Ventas_FormaPago          CHECK (FormaPago IN ('Efectivo', 'Transferencia', 'Tarjeta', 'Credito')),
        CONSTRAINT CK_Ventas_CreditoConCliente  CHECK (FormaPago <> 'Credito' OR ClienteId IS NOT NULL),
        CONSTRAINT CK_Ventas_Total              CHECK (Total >= 0)
    );
    CREATE INDEX IX_Ventas_FechaVenta ON dbo.Ventas (FechaVenta);
    CREATE INDEX IX_Ventas_UsuarioVendedorId_FechaVenta ON dbo.Ventas (UsuarioVendedorId, FechaVenta);
END
GO

IF OBJECT_ID('dbo.VentasReferencias') IS NULL
BEGIN
    CREATE TABLE dbo.VentasReferencias (
        VentaId         INT            NOT NULL,
        ReferenciaId    INT            NOT NULL,
        Cantidad        DECIMAL(12,2)  NOT NULL,
        PrecioUnitario  DECIMAL(12,2)  NOT NULL,   -- lo que se cobró por unidad (según la lista del cliente)
        CostoUnitario   DECIMAL(14,4)  NOT NULL,   -- lo que costaba cada unidad al venderla (para la ganancia)
        CONSTRAINT PK_VentasReferencias              PRIMARY KEY (VentaId, ReferenciaId),
        CONSTRAINT FK_VentasReferencias_Ventas       FOREIGN KEY (VentaId)      REFERENCES dbo.Ventas(Id),
        CONSTRAINT FK_VentasReferencias_Referencias  FOREIGN KEY (ReferenciaId) REFERENCES dbo.Referencias(Id),
        CONSTRAINT CK_VentasReferencias_Cantidad     CHECK (Cantidad > 0),
        CONSTRAINT CK_VentasReferencias_Precio       CHECK (PrecioUnitario >= 0),
        CONSTRAINT CK_VentasReferencias_Costo        CHECK (CostoUnitario >= 0)
    );
END
GO

/* ---------------------------------------------------------------- Producto terminado: salida por venta */
IF COL_LENGTH('dbo.MovimientosReferencias', 'VentaId') IS NULL
    ALTER TABLE dbo.MovimientosReferencias ADD VentaId INT NULL
        CONSTRAINT FK_MovimientosReferencias_Ventas FOREIGN KEY REFERENCES dbo.Ventas(Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_MovimientosReferencias_Motivo' AND definition LIKE '%Venta%')
BEGIN
    IF OBJECT_ID('dbo.CK_MovimientosReferencias_Motivo') IS NOT NULL
        ALTER TABLE dbo.MovimientosReferencias DROP CONSTRAINT CK_MovimientosReferencias_Motivo;
    ALTER TABLE dbo.MovimientosReferencias ADD CONSTRAINT CK_MovimientosReferencias_Motivo CHECK (
        (Tipo = 'Entrada' AND Motivo IN ('Produccion', 'Ajuste', 'Anulacion')) OR (Tipo = 'Salida' AND Motivo IN ('Ajuste', 'Venta')));
END
GO
