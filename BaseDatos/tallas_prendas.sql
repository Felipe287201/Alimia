/* =============================================================================
   Alimia · Tallas de las prendas (Punto de venta)
   - Productos.Talla: la talla de la prenda (S, M, 32…), escrita libre; vacía en los insumos y en las prendas sin talla.
     Cada talla sigue siendo una prenda distinta, con su propio código y etiqueta.
   Va después de devoluciones_venta.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH('dbo.Productos', 'Talla') IS NULL
    ALTER TABLE dbo.Productos ADD Talla NVARCHAR(20) NULL;
GO
