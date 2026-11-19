/* =============================================================================
   Alimia · Cierre de la planilla de ruta con el dinero (Ventas › Planilla de ruta)
   - Ventas a clientes desde la ruta: una venta (Ventas) puede salir de lo que lleva el vendedor en su planilla
     abierta (Ventas.PlanillaRutaId) en vez de la planta. Va al precio del cliente; al cerrar, esas unidades se
     guardan en PlanillasRutaReferencias.VendidoClientes y no se cobran otra vez en la planilla.
   - Domicilios (cantidad × valor de cada uno) y descuentos (con su motivo) ajustan el total de la planilla.
   - Al cerrar, el dinero se reparte: transferencias a las cuentas, gastos de la ruta (movimientos «Manual» con
     categoría y la planilla) y el resto en efectivo a la caja del vendedor. Reabrir los reversa.
     Total = vendido (sin lo de clientes) × precio + domicilios − descuentos.
   Va después de planillas_ruta.sql y comisiones.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO
-- MovimientosCaja y Ventas tienen índices filtrados: escribir en ellas lo necesita.
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------- Planilla: domicilios y descuentos */
IF COL_LENGTH('dbo.PlanillasRuta', 'CantidadDomicilios') IS NULL
    ALTER TABLE dbo.PlanillasRuta ADD CantidadDomicilios INT NOT NULL
        CONSTRAINT DF_PlanillasRuta_CantidadDomicilios DEFAULT 0;
GO
IF COL_LENGTH('dbo.PlanillasRuta', 'ValorDomicilio') IS NULL
    ALTER TABLE dbo.PlanillasRuta ADD ValorDomicilio DECIMAL(12,2) NOT NULL
        CONSTRAINT DF_PlanillasRuta_ValorDomicilio DEFAULT 0;
GO
IF COL_LENGTH('dbo.PlanillasRuta', 'Descuentos') IS NULL
    ALTER TABLE dbo.PlanillasRuta ADD Descuentos DECIMAL(14,2) NOT NULL
        CONSTRAINT DF_PlanillasRuta_Descuentos DEFAULT 0;
GO
IF COL_LENGTH('dbo.PlanillasRuta', 'MotivoDescuentos') IS NULL
    ALTER TABLE dbo.PlanillasRuta ADD MotivoDescuentos NVARCHAR(150) NULL;
GO
IF OBJECT_ID('dbo.CK_PlanillasRuta_Domicilios') IS NULL
    ALTER TABLE dbo.PlanillasRuta ADD CONSTRAINT CK_PlanillasRuta_Domicilios
        CHECK (CantidadDomicilios >= 0 AND ValorDomicilio >= 0);
GO
IF OBJECT_ID('dbo.CK_PlanillasRuta_Descuentos') IS NULL
    ALTER TABLE dbo.PlanillasRuta ADD CONSTRAINT CK_PlanillasRuta_Descuentos
        CHECK (Descuentos >= 0 AND (Descuentos = 0 OR MotivoDescuentos IS NOT NULL));
GO

/* ---------------------------------------------------------------- Lo vendido a clientes desde la ruta */
IF COL_LENGTH('dbo.PlanillasRutaReferencias', 'VendidoClientes') IS NULL
    ALTER TABLE dbo.PlanillasRutaReferencias ADD VendidoClientes DECIMAL(12,2) NOT NULL
        CONSTRAINT DF_PlanillasRutaReferencias_VendidoClientes DEFAULT 0;
GO
IF OBJECT_ID('dbo.CK_PlanillasRutaReferencias_VendidoClientes') IS NULL
    ALTER TABLE dbo.PlanillasRutaReferencias ADD CONSTRAINT CK_PlanillasRutaReferencias_VendidoClientes
        CHECK (VendidoClientes >= 0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_PlanillasRutaReferencias_Vendido' AND definition LIKE '%VendidoClientes%')
BEGIN
    IF OBJECT_ID('dbo.CK_PlanillasRutaReferencias_Vendido') IS NOT NULL
        ALTER TABLE dbo.PlanillasRutaReferencias DROP CONSTRAINT CK_PlanillasRutaReferencias_Vendido;
    ALTER TABLE dbo.PlanillasRutaReferencias ADD CONSTRAINT CK_PlanillasRutaReferencias_Vendido
        CHECK (Ayer + Cargue1 + Cargue2 + Cargue3 - Devoluciones - Cambios - Queda - VendidoClientes >= 0);
END
GO

/* ---------------------------------------------------------------- Venta que sale de la planilla */
IF COL_LENGTH('dbo.Ventas', 'PlanillaRutaId') IS NULL
    ALTER TABLE dbo.Ventas ADD PlanillaRutaId INT NULL      -- vacío: sale de la planta
        CONSTRAINT FK_Ventas_PlanillasRuta FOREIGN KEY REFERENCES dbo.PlanillasRuta(Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ventas_PlanillaRutaId')
    CREATE INDEX IX_Ventas_PlanillaRutaId ON dbo.Ventas (PlanillaRutaId) WHERE PlanillaRutaId IS NOT NULL;
GO
