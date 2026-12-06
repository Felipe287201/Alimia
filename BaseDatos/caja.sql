/* =============================================================================
   Alimia · Caja (cajas, movimientos, categorías y cuadre)
   - Opción «Caja» del menú (se da por perfil en Accesos por perfil): cada persona ve las cajas a su cargo y anota
     sus movimientos; el administrador ve todas y crea las cajas y las categorías.
   - Caja: efectivo (la plata que tiene alguien) o cuenta (Nequi, banco…), con un responsable. Una caja de efectivo
     es la principal: ahí entra el efectivo de quien no tenga caja propia. El saldo es la suma de sus movimientos.
   - Movimientos: ingresos y egresos. Los escribe la persona (con una categoría), o los crea el sistema:
     venta de contado (efectivo → caja del vendedor; transferencia o tarjeta → la cuenta que elige), planilla de ruta
     cerrada (efectivo del vendedor), anular la venta o reabrir la planilla (reverso), transferencias entre cajas y
     el cuadre (faltante o sobrante).
   - Categorías: en qué se gasta o de dónde entra (Luz, Arriendo…), con su área y si es costo, gasto o ingreso.
   - Cuadre: el responsable cuenta la plata; la diferencia con el saldo queda como movimiento «Cuadre».
   Va después de planillas_ruta.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO
-- Los índices filtrados (una sola principal, una caja de efectivo por persona) lo necesitan.
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------- Opción del menú
   En una base nueva RolesModulos la crea accesos_perfiles.sql (ya con «caja»). */
IF OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints
                   WHERE name = 'CK_RolesModulos_Modulo' AND definition LIKE '%caja%')
    ALTER TABLE dbo.RolesModulos DROP CONSTRAINT CK_RolesModulos_Modulo;
GO
IF OBJECT_ID('dbo.RolesModulos') IS NOT NULL AND OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NULL
    ALTER TABLE dbo.RolesModulos ADD CONSTRAINT CK_RolesModulos_Modulo
        CHECK (Modulo IN ('productos', 'registro', 'produccion', 'ventas', 'clientes', 'caja', 'asistencia'));
GO

-- Primera vez: la usan los que venden (anotan sus gastos). Luego se cambia en Accesos por perfil.
IF OBJECT_ID('dbo.RolesModulos') IS NOT NULL
    IF NOT EXISTS (SELECT 1 FROM dbo.RolesModulos WHERE Modulo = 'caja')
        INSERT INTO dbo.RolesModulos (RolId, Modulo)
        SELECT RolId, 'caja' FROM dbo.RolesModulos WHERE Modulo = 'ventas';
GO

/* ---------------------------------------------------------------- Cajas */
IF OBJECT_ID('dbo.Cajas') IS NULL
BEGIN
    CREATE TABLE dbo.Cajas (
        Id                    INT IDENTITY(1,1) NOT NULL,
        Nombre                NVARCHAR(80)      NOT NULL,
        Tipo                  VARCHAR(10)       NOT NULL,   -- Efectivo o Cuenta
        UsuarioResponsableId  INT               NULL,       -- vacío: solo la maneja el administrador
        Principal             BIT               NOT NULL CONSTRAINT DF_Cajas_Principal DEFAULT 0,
        Activo                BIT               NOT NULL CONSTRAINT DF_Cajas_Activo DEFAULT 1,
        FechaCreacion         DATETIME2         NOT NULL CONSTRAINT DF_Cajas_FechaCreacion DEFAULT SYSDATETIME(),
        FechaModificacion     DATETIME2         NULL,
        CONSTRAINT PK_Cajas                       PRIMARY KEY (Id),
        CONSTRAINT FK_Cajas_UsuariosResponsable   FOREIGN KEY (UsuarioResponsableId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT UQ_Cajas_Nombre                UNIQUE (Nombre),
        CONSTRAINT CK_Cajas_Tipo                  CHECK (Tipo IN ('Efectivo', 'Cuenta')),
        CONSTRAINT CK_Cajas_PrincipalEfectivo     CHECK (Principal = 0 OR Tipo = 'Efectivo')
    );
    -- Una sola principal y una sola caja de efectivo por persona (a donde entra lo que vende en efectivo).
    CREATE UNIQUE INDEX UQ_Cajas_Principal ON dbo.Cajas (Principal) WHERE Principal = 1 AND Activo = 1;
    CREATE UNIQUE INDEX UQ_Cajas_EfectivoResponsable ON dbo.Cajas (UsuarioResponsableId)
        WHERE Tipo = 'Efectivo' AND Activo = 1 AND UsuarioResponsableId IS NOT NULL;
END
GO

-- Siempre hay una principal: ahí entra el efectivo de quien no tiene caja (el nombre se puede cambiar).
IF NOT EXISTS (SELECT 1 FROM dbo.Cajas WHERE Principal = 1 AND Activo = 1)
    INSERT INTO dbo.Cajas (Nombre, Tipo, Principal) VALUES (N'Caja principal', 'Efectivo', 1);
GO

/* ---------------------------------------------------------------- Categorías */
IF OBJECT_ID('dbo.CategoriasCaja') IS NULL
BEGIN
    CREATE TABLE dbo.CategoriasCaja (
        Id                 INT IDENTITY(1,1) NOT NULL,
        Nombre             NVARCHAR(80)      NOT NULL,
        Area               VARCHAR(20)       NOT NULL,
        Clasificacion      VARCHAR(10)       NOT NULL,   -- Costo y Gasto son egresos; Ingreso, lo que entra
        Activo             BIT               NOT NULL CONSTRAINT DF_CategoriasCaja_Activo DEFAULT 1,
        FechaCreacion      DATETIME2         NOT NULL CONSTRAINT DF_CategoriasCaja_FechaCreacion DEFAULT SYSDATETIME(),
        FechaModificacion  DATETIME2         NULL,
        CONSTRAINT PK_CategoriasCaja                PRIMARY KEY (Id),
        CONSTRAINT UQ_CategoriasCaja_Nombre         UNIQUE (Nombre),
        CONSTRAINT CK_CategoriasCaja_Area           CHECK (Area IN ('Produccion', 'Distribucion', 'Administracion', 'Ventas')),
        CONSTRAINT CK_CategoriasCaja_Clasificacion  CHECK (Clasificacion IN ('Costo', 'Gasto', 'Ingreso'))
    );
END
GO

/* ---------------------------------------------------------------- Cuadres */
IF OBJECT_ID('dbo.CuadresCaja') IS NULL
BEGIN
    CREATE TABLE dbo.CuadresCaja (
        Id                 INT IDENTITY(1,1) NOT NULL,
        CajaId             INT               NOT NULL,
        SaldoSistema       DECIMAL(14,2)     NOT NULL,   -- lo que decía el sistema al contar
        SaldoContado       DECIMAL(14,2)     NOT NULL,   -- lo que había de verdad
        Observacion        NVARCHAR(250)     NULL,
        FechaCuadre        DATETIME2         NOT NULL CONSTRAINT DF_CuadresCaja_FechaCuadre DEFAULT SYSDATETIME(),
        UsuarioRegistroId  INT               NOT NULL,
        CONSTRAINT PK_CuadresCaja                   PRIMARY KEY (Id),
        CONSTRAINT FK_CuadresCaja_Cajas             FOREIGN KEY (CajaId)            REFERENCES dbo.Cajas(Id),
        CONSTRAINT FK_CuadresCaja_UsuariosRegistro  FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_CuadresCaja_SaldoContado      CHECK (SaldoContado >= 0)
    );
    CREATE INDEX IX_CuadresCaja_CajaId_FechaCuadre ON dbo.CuadresCaja (CajaId, FechaCuadre);
END
GO

/* ---------------------------------------------------------------- Movimientos */
IF OBJECT_ID('dbo.MovimientosCaja') IS NULL
BEGIN
    CREATE TABLE dbo.MovimientosCaja (
        Id                  INT IDENTITY(1,1) NOT NULL,
        CajaId              INT               NOT NULL,
        Tipo                VARCHAR(10)       NOT NULL,   -- Ingreso o Egreso
        Motivo              VARCHAR(15)       NOT NULL,
        Valor               DECIMAL(14,2)     NOT NULL,
        Fecha               DATE              NOT NULL,   -- el día al que pertenece
        CategoriaCajaId     INT               NULL,       -- los que escribe la persona
        Descripcion         NVARCHAR(250)     NULL,
        VentaId             INT               NULL,
        PlanillaRutaId      INT               NULL,
        CajaRelacionadaId   INT               NULL,       -- transferencia: la otra caja
        CuadreCajaId        INT               NULL,
        FechaRegistro       DATETIME2         NOT NULL CONSTRAINT DF_MovimientosCaja_FechaRegistro DEFAULT SYSDATETIME(),
        UsuarioRegistroId   INT               NOT NULL,
        CONSTRAINT PK_MovimientosCaja                    PRIMARY KEY (Id),
        CONSTRAINT FK_MovimientosCaja_Cajas              FOREIGN KEY (CajaId)            REFERENCES dbo.Cajas(Id),
        CONSTRAINT FK_MovimientosCaja_CategoriasCaja     FOREIGN KEY (CategoriaCajaId)   REFERENCES dbo.CategoriasCaja(Id),
        CONSTRAINT FK_MovimientosCaja_Ventas             FOREIGN KEY (VentaId)           REFERENCES dbo.Ventas(Id),
        CONSTRAINT FK_MovimientosCaja_PlanillasRuta      FOREIGN KEY (PlanillaRutaId)    REFERENCES dbo.PlanillasRuta(Id),
        CONSTRAINT FK_MovimientosCaja_CajasRelacionada   FOREIGN KEY (CajaRelacionadaId) REFERENCES dbo.Cajas(Id),
        CONSTRAINT FK_MovimientosCaja_CuadresCaja        FOREIGN KEY (CuadreCajaId)      REFERENCES dbo.CuadresCaja(Id),
        CONSTRAINT FK_MovimientosCaja_UsuariosRegistro   FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_MovimientosCaja_Tipo               CHECK (Tipo IN ('Ingreso', 'Egreso')),
        CONSTRAINT CK_MovimientosCaja_Motivo             CHECK (Motivo IN ('Apertura', 'Manual', 'Venta', 'Planilla', 'Transferencia', 'Cuadre', 'Reverso')),
        CONSTRAINT CK_MovimientosCaja_Valor              CHECK (Valor > 0),
        CONSTRAINT CK_MovimientosCaja_ManualConCategoria CHECK (Motivo <> 'Manual' OR CategoriaCajaId IS NOT NULL)
    );
    CREATE INDEX IX_MovimientosCaja_CajaId_Fecha ON dbo.MovimientosCaja (CajaId, Fecha);
    CREATE INDEX IX_MovimientosCaja_VentaId ON dbo.MovimientosCaja (VentaId) WHERE VentaId IS NOT NULL;
    CREATE INDEX IX_MovimientosCaja_PlanillaRutaId ON dbo.MovimientosCaja (PlanillaRutaId) WHERE PlanillaRutaId IS NOT NULL;
END
GO
