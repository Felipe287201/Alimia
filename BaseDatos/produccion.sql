/* =============================================================================
   Alimia · Producción
   - Opción «Producción» del menú (se da por perfil en Accesos por perfil).
   - Plan del día: cuánto producir de cada referencia frente a la capacidad del día.
   - Al registrar lo producido se descuentan los insumos de la receta (salida «Produccion») y se suma producto
     terminado a la referencia, a su costo (lo que costaron esos insumos ÷ lo producido).
   - El producto terminado tiene existencias, costo promedio y su propio historial (producción y conteos).
   Va después de referencias_recetas.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

/* ---------------------------------------------------------------- Opción del menú
   En una base nueva RolesModulos la crea accesos_perfiles.sql (ya con «produccion»). */
IF OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints
                   WHERE name = 'CK_RolesModulos_Modulo' AND definition LIKE '%produccion%')
    ALTER TABLE dbo.RolesModulos DROP CONSTRAINT CK_RolesModulos_Modulo;
GO
IF OBJECT_ID('dbo.RolesModulos') IS NOT NULL AND OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NULL
    ALTER TABLE dbo.RolesModulos ADD CONSTRAINT CK_RolesModulos_Modulo
        CHECK (Modulo IN ('productos', 'registro', 'produccion', 'asistencia'));
GO

-- Primera vez: la producción la registran los empleados (como Registro). Si ningún perfil la tiene aún, se les da a
-- los que están por debajo de Administrador; luego se cambia en Administración › Usuarios › Accesos por perfil.
IF OBJECT_ID('dbo.RolesModulos') IS NOT NULL
    IF NOT EXISTS (SELECT 1 FROM dbo.RolesModulos WHERE Modulo = 'produccion')
        INSERT INTO dbo.RolesModulos (RolId, Modulo)
        SELECT r.Id, 'produccion' FROM dbo.Roles r WHERE r.NivelAcceso < 50;
GO

/* ---------------------------------------------------------------- Producto terminado en cada referencia */
IF COL_LENGTH('dbo.Referencias', 'StockActual') IS NULL
    ALTER TABLE dbo.Referencias ADD
        StockActual   DECIMAL(12,2) NOT NULL CONSTRAINT DF_Referencias_StockActual DEFAULT 0,     -- unidades listas para vender
        CostoPromedio DECIMAL(12,2) NOT NULL CONSTRAINT DF_Referencias_CostoPromedio DEFAULT 0;   -- costo de una unidad en bodega
GO
IF OBJECT_ID('dbo.CK_Referencias_StockActual') IS NULL
    ALTER TABLE dbo.Referencias ADD CONSTRAINT CK_Referencias_StockActual CHECK (StockActual >= 0);
GO

/* ---------------------------------------------------------------- Plan de producción del día */
IF OBJECT_ID('dbo.PlanesProduccion') IS NULL
BEGIN
    CREATE TABLE dbo.PlanesProduccion (
        Id                 INT IDENTITY(1,1) NOT NULL,
        Fecha              DATE              NOT NULL,
        Capacidad          DECIMAL(12,2)     NOT NULL,   -- unidades que se pueden producir ese día
        UsuarioRegistroId  INT               NOT NULL,
        FechaCreacion      DATETIME2         NOT NULL CONSTRAINT DF_PlanesProduccion_FechaCreacion DEFAULT SYSDATETIME(),
        FechaModificacion  DATETIME2         NULL,
        CONSTRAINT PK_PlanesProduccion            PRIMARY KEY (Id),
        CONSTRAINT UQ_PlanesProduccion_Fecha      UNIQUE (Fecha),
        CONSTRAINT CK_PlanesProduccion_Capacidad  CHECK (Capacidad > 0),
        CONSTRAINT FK_PlanesProduccion_Usuarios   FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id)
    );
END
GO

IF OBJECT_ID('dbo.PlanesProduccionReferencias') IS NULL
BEGIN
    CREATE TABLE dbo.PlanesProduccionReferencias (
        PlanProduccionId     INT            NOT NULL,
        ReferenciaId         INT            NOT NULL,
        CantidadPlaneada     DECIMAL(12,2)  NOT NULL,
        CantidadProducida    DECIMAL(12,2)  NULL,       -- vacío hasta que se registra lo que salió
        CostoUnitario        DECIMAL(14,4)  NULL,       -- lo que costaron los insumos ÷ lo producido
        FechaProduccion      DATETIME2      NULL,
        UsuarioProduccionId  INT            NULL,
        CONSTRAINT PK_PlanesProduccionReferencias                PRIMARY KEY (PlanProduccionId, ReferenciaId),
        CONSTRAINT FK_PlanesProduccionReferencias_Planes         FOREIGN KEY (PlanProduccionId)    REFERENCES dbo.PlanesProduccion(Id),
        CONSTRAINT FK_PlanesProduccionReferencias_Referencias    FOREIGN KEY (ReferenciaId)        REFERENCES dbo.Referencias(Id),
        CONSTRAINT FK_PlanesProduccionReferencias_Usuarios       FOREIGN KEY (UsuarioProduccionId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_PlanesProduccionReferencias_Planeada       CHECK (CantidadPlaneada >= 0),
        CONSTRAINT CK_PlanesProduccionReferencias_Producida      CHECK (CantidadProducida > 0)
    );
END
GO

/* ---------------------------------------------------------------- Salida de insumos por producción */
IF COL_LENGTH('dbo.MovimientosInventario', 'PlanProduccionId') IS NULL
    ALTER TABLE dbo.MovimientosInventario ADD PlanProduccionId INT NULL;   -- la producción que gastó el insumo
GO
IF OBJECT_ID('dbo.FK_MovimientosInventario_PlanesProduccion') IS NULL
    ALTER TABLE dbo.MovimientosInventario ADD CONSTRAINT FK_MovimientosInventario_PlanesProduccion
        FOREIGN KEY (PlanProduccionId) REFERENCES dbo.PlanesProduccion(Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_MovimientosInventario_Motivo' AND definition LIKE '%Produccion%')
BEGIN
    IF OBJECT_ID('dbo.CK_MovimientosInventario_Motivo') IS NOT NULL
        ALTER TABLE dbo.MovimientosInventario DROP CONSTRAINT CK_MovimientosInventario_Motivo;
    ALTER TABLE dbo.MovimientosInventario ADD CONSTRAINT CK_MovimientosInventario_Motivo CHECK (
        (Tipo = 'Entrada' AND Motivo IN ('Inicial', 'Compra', 'Devolucion', 'Ajuste'))
        OR (Tipo = 'Salida' AND Motivo IN ('Uso', 'Produccion', 'Perdida', 'Vencido', 'Ajuste')));
END
GO

/* ---------------------------------------------------------------- Historial del producto terminado */
IF OBJECT_ID('dbo.MovimientosReferencias') IS NULL
BEGIN
    CREATE TABLE dbo.MovimientosReferencias (
        Id                 INT IDENTITY(1,1) NOT NULL,
        ReferenciaId       INT               NOT NULL,
        Tipo               VARCHAR(10)       NOT NULL,
        Motivo             VARCHAR(20)       NOT NULL,
        Cantidad           DECIMAL(12,2)     NOT NULL,
        CostoUnitario      DECIMAL(14,4)     NOT NULL,
        FechaMovimiento    DATETIME2         NOT NULL CONSTRAINT DF_MovimientosReferencias_Fecha DEFAULT SYSDATETIME(),
        PlanProduccionId   INT               NULL,
        UsuarioRegistroId  INT               NOT NULL,
        CONSTRAINT PK_MovimientosReferencias                  PRIMARY KEY (Id),
        CONSTRAINT FK_MovimientosReferencias_Referencias      FOREIGN KEY (ReferenciaId)      REFERENCES dbo.Referencias(Id),
        CONSTRAINT FK_MovimientosReferencias_PlanesProduccion FOREIGN KEY (PlanProduccionId)  REFERENCES dbo.PlanesProduccion(Id),
        CONSTRAINT FK_MovimientosReferencias_Usuarios         FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_MovimientosReferencias_Cantidad         CHECK (Cantidad > 0),
        CONSTRAINT CK_MovimientosReferencias_CostoUnitario    CHECK (CostoUnitario >= 0),
        CONSTRAINT CK_MovimientosReferencias_Motivo           CHECK (
            (Tipo = 'Entrada' AND Motivo IN ('Produccion', 'Ajuste')) OR (Tipo = 'Salida' AND Motivo IN ('Ajuste')))
    );
    CREATE INDEX IX_MovimientosReferencias_ReferenciaId_Fecha ON dbo.MovimientosReferencias(ReferenciaId, FechaMovimiento);
END
GO
