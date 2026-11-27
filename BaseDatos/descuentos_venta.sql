/* =============================================================================
   Alimia · Descuento al vender (Punto de venta)
   - Ventas.Descuento: lo que se le rebajó al cliente sobre el valor de lo que se llevó. Ventas.Total ya lo trae
     descontado (lo que cuenta como vendido); al devolver, cada prenda vale lo que de verdad pagó (con su parte del
     descuento).
   Va después de tallas_prendas.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH('dbo.Ventas', 'Descuento') IS NULL
    ALTER TABLE dbo.Ventas ADD Descuento DECIMAL(14,2) NOT NULL CONSTRAINT DF_Ventas_Descuento DEFAULT 0;
GO
IF OBJECT_ID('dbo.CK_Ventas_Descuento') IS NULL
    ALTER TABLE dbo.Ventas ADD CONSTRAINT CK_Ventas_Descuento CHECK (Descuento >= 0);
GO
