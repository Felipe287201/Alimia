/* =============================================================================
   Alimia · Comisión del vendedor (Ventas › Quincena)
   - Cada vendedor tiene su forma de pago (la pone el administrador): un fijo por día trabajado o por quincena, y un
     porcentaje sobre «todo lo vendido» (ventas y planillas cerradas, sin anuladas) o sobre «lo cobrado» (contado,
     planillas y abonos a sus ventas a crédito).
   - Vales: adelantos al vendedor. Salen de una caja (movimiento «Vale» con el vendedor) y se descuentan de su quincena.
   - Liquidar: el administrador paga la quincena desde una caja (movimiento «Comision»). Queda guardado cómo se
     calculó; esa quincena ya no recibe vales.
   Va después de cuentas_cobrar_pagar.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO
-- MovimientosCaja tiene índices filtrados: escribir en ella lo necesita.
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------- Forma de pago de cada vendedor */
IF OBJECT_ID('dbo.ComisionesVendedores') IS NULL
BEGIN
    CREATE TABLE dbo.ComisionesVendedores (
        UsuarioVendedorId  INT            NOT NULL,
        TipoFijo           VARCHAR(10)    NOT NULL,   -- Dia: por cada día que vendió; Quincena: uno por quincena
        ValorFijo          DECIMAL(14,2)  NOT NULL,
        Porcentaje         DECIMAL(5,2)   NOT NULL,
        BasePorcentaje     VARCHAR(10)    NOT NULL,   -- Vendido o Cobrado
        FechaModificacion  DATETIME2      NOT NULL CONSTRAINT DF_ComisionesVendedores_FechaModificacion DEFAULT SYSDATETIME(),
        CONSTRAINT PK_ComisionesVendedores           PRIMARY KEY (UsuarioVendedorId),
        CONSTRAINT FK_ComisionesVendedores_Usuarios  FOREIGN KEY (UsuarioVendedorId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_ComisionesVendedores_TipoFijo  CHECK (TipoFijo IN ('Dia', 'Quincena')),
        CONSTRAINT CK_ComisionesVendedores_Fijo      CHECK (ValorFijo >= 0),
        CONSTRAINT CK_ComisionesVendedores_Porcentaje CHECK (Porcentaje BETWEEN 0 AND 100),
        CONSTRAINT CK_ComisionesVendedores_Base      CHECK (BasePorcentaje IN ('Vendido', 'Cobrado'))
    );
END
GO

/* ---------------------------------------------------------------- Quincenas pagadas */
IF OBJECT_ID('dbo.LiquidacionesComision') IS NULL
BEGIN
    CREATE TABLE dbo.LiquidacionesComision (
        Id                 INT IDENTITY(1,1) NOT NULL,
        UsuarioVendedorId  INT               NOT NULL,
        Desde              DATE              NOT NULL,
        Hasta              DATE              NOT NULL,
        DiasTrabajados     INT               NOT NULL,
        Venta              DECIMAL(14,2)     NOT NULL,   -- la base del porcentaje
        Fijo               DECIMAL(14,2)     NOT NULL,
        Porcentaje         DECIMAL(5,2)      NOT NULL,
        ValorPorcentaje    DECIMAL(14,2)     NOT NULL,
        Vales              DECIMAL(14,2)     NOT NULL,
        Total              DECIMAL(14,2)     NOT NULL,   -- fijo + porcentaje − vales (negativo: el vendedor debe)
        CajaId             INT               NULL,       -- de dónde salió (vacío si no hubo qué pagar)
        FechaRegistro      DATETIME2         NOT NULL CONSTRAINT DF_LiquidacionesComision_FechaRegistro DEFAULT SYSDATETIME(),
        UsuarioRegistroId  INT               NOT NULL,
        CONSTRAINT PK_LiquidacionesComision                  PRIMARY KEY (Id),
        CONSTRAINT FK_LiquidacionesComision_UsuariosVendedor FOREIGN KEY (UsuarioVendedorId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT FK_LiquidacionesComision_Cajas            FOREIGN KEY (CajaId)            REFERENCES dbo.Cajas(Id),
        CONSTRAINT FK_LiquidacionesComision_UsuariosRegistro FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT UQ_LiquidacionesComision_Vendedor_Desde   UNIQUE (UsuarioVendedorId, Desde)
    );
END
GO

/* ---------------------------------------------------------------- Movimientos de caja: vales y pago de comisión */
IF COL_LENGTH('dbo.MovimientosCaja', 'UsuarioVendedorId') IS NULL
    ALTER TABLE dbo.MovimientosCaja ADD UsuarioVendedorId INT NULL      -- vale: a quién se le dio
        CONSTRAINT FK_MovimientosCaja_UsuariosVendedor FOREIGN KEY REFERENCES dbo.Usuarios(Id);
GO
IF COL_LENGTH('dbo.MovimientosCaja', 'LiquidacionComisionId') IS NULL
    ALTER TABLE dbo.MovimientosCaja ADD LiquidacionComisionId INT NULL
        CONSTRAINT FK_MovimientosCaja_LiquidacionesComision FOREIGN KEY REFERENCES dbo.LiquidacionesComision(Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_MovimientosCaja_UsuarioVendedorId')
    CREATE INDEX IX_MovimientosCaja_UsuarioVendedorId ON dbo.MovimientosCaja (UsuarioVendedorId, Fecha) WHERE UsuarioVendedorId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_MovimientosCaja_Motivo' AND definition LIKE '%Comision%')
BEGIN
    IF OBJECT_ID('dbo.CK_MovimientosCaja_Motivo') IS NOT NULL
        ALTER TABLE dbo.MovimientosCaja DROP CONSTRAINT CK_MovimientosCaja_Motivo;
    ALTER TABLE dbo.MovimientosCaja ADD CONSTRAINT CK_MovimientosCaja_Motivo CHECK (Motivo IN
        ('Apertura', 'Manual', 'Venta', 'Planilla', 'Transferencia', 'Cuadre', 'Reverso', 'Abono', 'PagoPedido', 'Vale', 'Comision'));
END
GO
IF OBJECT_ID('dbo.CK_MovimientosCaja_ValeConVendedor') IS NULL
    ALTER TABLE dbo.MovimientosCaja ADD CONSTRAINT CK_MovimientosCaja_ValeConVendedor
        CHECK (Motivo <> 'Vale' OR UsuarioVendedorId IS NOT NULL);
GO
