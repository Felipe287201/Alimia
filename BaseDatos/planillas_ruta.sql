/* =============================================================================
   Alimia · Planilla de ruta (Ventas)
   - El vendedor que sale a ruta abre su planilla del día con una lista de precios (sin lista: precio base).
   - «Ayer» es lo que le quedó en el vehículo al cerrar su planilla anterior. En el día registra hasta 3 cargues:
     cada uno saca producto terminado de la planta (salida «Cargue»).
   - Al cerrar anota devoluciones (vuelven a la planta: entrada «Devolucion»), cambios (producto que se cambió al
     cliente: se pierde) y lo que queda en el vehículo (será el «Ayer» de mañana).
     Vendido = ayer + cargues − devoluciones − cambios − queda, al precio de la lista al cerrar.
   - El administrador ve todas, puede abrirlas a nombre de un vendedor y reabrir una cerrada (si no hay una posterior).
   Va después de ventas.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

/* ---------------------------------------------------------------- Planillas */
IF OBJECT_ID('dbo.PlanillasRuta') IS NULL
BEGIN
    CREATE TABLE dbo.PlanillasRuta (
        Id                  INT IDENTITY(1,1) NOT NULL,
        Fecha               DATE              NOT NULL,
        UsuarioVendedorId   INT               NOT NULL,
        ListaPrecioId       INT               NULL,       -- vacío: precio base
        CarguesRegistrados  TINYINT           NOT NULL CONSTRAINT DF_PlanillasRuta_CarguesRegistrados DEFAULT 0,
        Cerrada             BIT               NOT NULL CONSTRAINT DF_PlanillasRuta_Cerrada DEFAULT 0,
        Total               DECIMAL(14,2)     NOT NULL CONSTRAINT DF_PlanillasRuta_Total DEFAULT 0,   -- lo vendido, al cerrar
        FechaCreacion       DATETIME2         NOT NULL CONSTRAINT DF_PlanillasRuta_FechaCreacion DEFAULT SYSDATETIME(),
        UsuarioRegistroId   INT               NOT NULL,
        FechaCierre         DATETIME2         NULL,
        UsuarioCierreId     INT               NULL,
        CONSTRAINT PK_PlanillasRuta                   PRIMARY KEY (Id),
        CONSTRAINT FK_PlanillasRuta_UsuariosVendedor  FOREIGN KEY (UsuarioVendedorId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT FK_PlanillasRuta_ListasPrecios     FOREIGN KEY (ListaPrecioId)     REFERENCES dbo.ListasPrecios(Id),
        CONSTRAINT FK_PlanillasRuta_UsuariosRegistro  FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT FK_PlanillasRuta_UsuariosCierre    FOREIGN KEY (UsuarioCierreId)   REFERENCES dbo.Usuarios(Id),
        CONSTRAINT UQ_PlanillasRuta_Vendedor_Fecha    UNIQUE (UsuarioVendedorId, Fecha),
        CONSTRAINT CK_PlanillasRuta_Cargues           CHECK (CarguesRegistrados BETWEEN 0 AND 3),
        CONSTRAINT CK_PlanillasRuta_Total             CHECK (Total >= 0)
    );
END
GO

IF OBJECT_ID('dbo.PlanillasRutaReferencias') IS NULL
BEGIN
    CREATE TABLE dbo.PlanillasRutaReferencias (
        PlanillaRutaId  INT            NOT NULL,
        ReferenciaId    INT            NOT NULL,
        Ayer            DECIMAL(12,2)  NOT NULL CONSTRAINT DF_PlanillasRutaReferencias_Ayer DEFAULT 0,
        Cargue1         DECIMAL(12,2)  NOT NULL CONSTRAINT DF_PlanillasRutaReferencias_Cargue1 DEFAULT 0,
        Cargue2         DECIMAL(12,2)  NOT NULL CONSTRAINT DF_PlanillasRutaReferencias_Cargue2 DEFAULT 0,
        Cargue3         DECIMAL(12,2)  NOT NULL CONSTRAINT DF_PlanillasRutaReferencias_Cargue3 DEFAULT 0,
        Devoluciones    DECIMAL(12,2)  NOT NULL CONSTRAINT DF_PlanillasRutaReferencias_Devoluciones DEFAULT 0,
        Cambios         DECIMAL(12,2)  NOT NULL CONSTRAINT DF_PlanillasRutaReferencias_Cambios DEFAULT 0,
        Queda           DECIMAL(12,2)  NOT NULL CONSTRAINT DF_PlanillasRutaReferencias_Queda DEFAULT 0,
        PrecioUnitario  DECIMAL(12,2)  NOT NULL CONSTRAINT DF_PlanillasRutaReferencias_Precio DEFAULT 0,  -- al cerrar
        CostoUnitario   DECIMAL(14,4)  NOT NULL,   -- promedio de lo que llevó (ayer y cargues)
        CONSTRAINT PK_PlanillasRutaReferencias              PRIMARY KEY (PlanillaRutaId, ReferenciaId),
        CONSTRAINT FK_PlanillasRutaReferencias_PlanillasRuta FOREIGN KEY (PlanillaRutaId) REFERENCES dbo.PlanillasRuta(Id),
        CONSTRAINT FK_PlanillasRutaReferencias_Referencias   FOREIGN KEY (ReferenciaId)   REFERENCES dbo.Referencias(Id),
        CONSTRAINT CK_PlanillasRutaReferencias_Cantidades    CHECK (Ayer >= 0 AND Cargue1 >= 0 AND Cargue2 >= 0 AND Cargue3 >= 0
                                                                   AND Devoluciones >= 0 AND Cambios >= 0 AND Queda >= 0),
        CONSTRAINT CK_PlanillasRutaReferencias_Vendido       CHECK (Ayer + Cargue1 + Cargue2 + Cargue3 - Devoluciones - Cambios - Queda >= 0),
        CONSTRAINT CK_PlanillasRutaReferencias_Precio        CHECK (PrecioUnitario >= 0),
        CONSTRAINT CK_PlanillasRutaReferencias_Costo         CHECK (CostoUnitario >= 0)
    );
END
GO

/* ---------------------------------------------------------------- Producto terminado: cargues y devoluciones */
IF COL_LENGTH('dbo.MovimientosReferencias', 'PlanillaRutaId') IS NULL
    ALTER TABLE dbo.MovimientosReferencias ADD PlanillaRutaId INT NULL
        CONSTRAINT FK_MovimientosReferencias_PlanillasRuta FOREIGN KEY REFERENCES dbo.PlanillasRuta(Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_MovimientosReferencias_Motivo' AND definition LIKE '%Cargue%')
BEGIN
    IF OBJECT_ID('dbo.CK_MovimientosReferencias_Motivo') IS NOT NULL
        ALTER TABLE dbo.MovimientosReferencias DROP CONSTRAINT CK_MovimientosReferencias_Motivo;
    ALTER TABLE dbo.MovimientosReferencias ADD CONSTRAINT CK_MovimientosReferencias_Motivo CHECK (
        (Tipo = 'Entrada' AND Motivo IN ('Produccion', 'Ajuste', 'Anulacion', 'Devolucion'))
        OR (Tipo = 'Salida' AND Motivo IN ('Ajuste', 'Venta', 'Cargue')));
END
GO
