/* =============================================================================
   Alimia · Clientes y listas de precios
   - Opción «Clientes» del menú (se da por perfil en Accesos por perfil). Crear y cambiar es del administrador.
   - Lista de precios: un descuento (%) sobre el precio base de cada referencia y, si hace falta, un precio especial
     para algunas referencias (reemplaza al del descuento). Ej.: restaurantes 20 %, distribuidores 10 %.
   - Cada cliente usa una lista; sin lista paga el precio base.
   Va después de produccion.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO
-- El índice único con filtro (NIT o cédula) lo exige; sqlcmd lo trae apagado.
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------- Opción del menú
   En una base nueva RolesModulos la crea accesos_perfiles.sql (ya con «clientes»). */
IF OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints
                   WHERE name = 'CK_RolesModulos_Modulo' AND definition LIKE '%clientes%')
    ALTER TABLE dbo.RolesModulos DROP CONSTRAINT CK_RolesModulos_Modulo;
GO
IF OBJECT_ID('dbo.RolesModulos') IS NOT NULL AND OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NULL
    ALTER TABLE dbo.RolesModulos ADD CONSTRAINT CK_RolesModulos_Modulo
        CHECK (Modulo IN ('productos', 'registro', 'produccion', 'clientes', 'asistencia'));
GO

/* ---------------------------------------------------------------- Listas de precios */
IF OBJECT_ID('dbo.ListasPrecios') IS NULL
BEGIN
    CREATE TABLE dbo.ListasPrecios (
        Id                 INT IDENTITY(1,1) NOT NULL,
        Nombre             NVARCHAR(80)      NOT NULL,
        Descuento          DECIMAL(5,2)      NOT NULL CONSTRAINT DF_ListasPrecios_Descuento DEFAULT 0,  -- % sobre el precio base
        Activo             BIT               NOT NULL CONSTRAINT DF_ListasPrecios_Activo DEFAULT 1,
        FechaCreacion      DATETIME2         NOT NULL CONSTRAINT DF_ListasPrecios_FechaCreacion DEFAULT SYSDATETIME(),
        FechaModificacion  DATETIME2         NULL,
        CONSTRAINT PK_ListasPrecios            PRIMARY KEY (Id),
        CONSTRAINT UQ_ListasPrecios_Nombre     UNIQUE (Nombre),
        CONSTRAINT CK_ListasPrecios_Descuento  CHECK (Descuento >= 0 AND Descuento < 100)
    );
END
GO

-- Precio especial de una referencia en una lista (en lugar del precio base menos el descuento).
IF OBJECT_ID('dbo.ListasPreciosReferencias') IS NULL
BEGIN
    CREATE TABLE dbo.ListasPreciosReferencias (
        ListaPrecioId  INT            NOT NULL,
        ReferenciaId   INT            NOT NULL,
        Precio         DECIMAL(12,2)  NOT NULL,
        CONSTRAINT PK_ListasPreciosReferencias              PRIMARY KEY (ListaPrecioId, ReferenciaId),
        CONSTRAINT FK_ListasPreciosReferencias_Listas       FOREIGN KEY (ListaPrecioId) REFERENCES dbo.ListasPrecios(Id),
        CONSTRAINT FK_ListasPreciosReferencias_Referencias  FOREIGN KEY (ReferenciaId)  REFERENCES dbo.Referencias(Id),
        CONSTRAINT CK_ListasPreciosReferencias_Precio       CHECK (Precio > 0)
    );
END
GO

/* ---------------------------------------------------------------- Clientes */
IF OBJECT_ID('dbo.Clientes') IS NULL
BEGIN
    CREATE TABLE dbo.Clientes (
        Id                 INT IDENTITY(1,1) NOT NULL,
        Nombre             NVARCHAR(120)     NOT NULL,
        Documento          NVARCHAR(20)      NULL,       -- NIT o cédula, si lo tiene
        NombreContacto     NVARCHAR(100)     NULL,
        Telefono           NVARCHAR(20)      NULL,
        Direccion          NVARCHAR(150)     NULL,
        ListaPrecioId      INT               NULL,       -- vacío: paga el precio base
        Activo             BIT               NOT NULL CONSTRAINT DF_Clientes_Activo DEFAULT 1,
        FechaCreacion      DATETIME2         NOT NULL CONSTRAINT DF_Clientes_FechaCreacion DEFAULT SYSDATETIME(),
        FechaModificacion  DATETIME2         NULL,
        CONSTRAINT PK_Clientes                PRIMARY KEY (Id),
        CONSTRAINT FK_Clientes_ListasPrecios  FOREIGN KEY (ListaPrecioId) REFERENCES dbo.ListasPrecios(Id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Clientes_Documento')
    CREATE UNIQUE INDEX UQ_Clientes_Documento ON dbo.Clientes (Documento) WHERE Documento IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_ListaPrecioId')
    CREATE INDEX IX_Clientes_ListaPrecioId ON dbo.Clientes (ListaPrecioId);
GO
