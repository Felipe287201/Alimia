/* =============================================================================
   Alimia · Un cobro del Punto de venta se guarda una sola vez
   - Ventas.ClaveCobro: identificador que la pantalla le pone a cada cobro. Si se cae la red y se vuelve a cobrar, llega
     el mismo y Alimia devuelve la venta que ya quedó, en vez de crear otra. NULL en las ventas de antes y en las que no
     son del Punto de venta.
   Va después de vistas_punto_venta.sql y ANTES de publicar la versión que la usa. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH('dbo.Ventas', 'ClaveCobro') IS NULL
    ALTER TABLE dbo.Ventas ADD ClaveCobro UNIQUEIDENTIFIER NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Ventas_Empresa_ClaveCobro' AND object_id = OBJECT_ID('dbo.Ventas'))
    CREATE UNIQUE INDEX UQ_Ventas_Empresa_ClaveCobro ON dbo.Ventas (EmpresaId, ClaveCobro) WHERE ClaveCobro IS NOT NULL;
GO
