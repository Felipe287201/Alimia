/* =============================================================================
   Alimia · Vender insumos (Ventas › Nueva venta)
   - Un insumo con precio de venta (Inventario › editar) se puede vender, desde la planta, junto con las referencias.
     Va a su precio (las listas de precios no le aplican) y sale del inventario de insumos (salida «Venta»).
   - Anular la venta lo devuelve (entrada «Anulacion», al costo con que salió).
   Va después de ventas.sql y produccion.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO
-- Ventas tiene índices filtrados: escribir en ella lo necesita.
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------- Precio de venta del insumo */
IF COL_LENGTH('dbo.Productos', 'PrecioVenta') IS NULL
    ALTER TABLE dbo.Productos ADD PrecioVenta DECIMAL(12,2) NULL;     -- vacío: no se vende
GO
IF OBJECT_ID('dbo.CK_Productos_PrecioVenta') IS NULL
    ALTER TABLE dbo.Productos ADD CONSTRAINT CK_Productos_PrecioVenta CHECK (PrecioVenta IS NULL OR PrecioVenta > 0);
GO

/* ---------------------------------------------------------------- Insumos vendidos */
IF OBJECT_ID('dbo.VentasProductos') IS NULL
BEGIN
    CREATE TABLE dbo.VentasProductos (
        VentaId         INT            NOT NULL,
        ProductoId      INT            NOT NULL,
        Cantidad        DECIMAL(12,2)  NOT NULL,
        PrecioUnitario  DECIMAL(12,2)  NOT NULL,   -- el precio de venta del insumo ese día
        CostoUnitario   DECIMAL(14,4)  NOT NULL,   -- su costo promedio al venderlo (para la ganancia)
        CONSTRAINT PK_VentasProductos             PRIMARY KEY (VentaId, ProductoId),
        CONSTRAINT FK_VentasProductos_Ventas      FOREIGN KEY (VentaId)    REFERENCES dbo.Ventas(Id),
        CONSTRAINT FK_VentasProductos_Productos   FOREIGN KEY (ProductoId) REFERENCES dbo.Productos(Id),
        CONSTRAINT CK_VentasProductos_Cantidad    CHECK (Cantidad > 0),
        CONSTRAINT CK_VentasProductos_Precio      CHECK (PrecioUnitario >= 0),
        CONSTRAINT CK_VentasProductos_Costo       CHECK (CostoUnitario >= 0)
    );
END
GO

/* ---------------------------------------------------------------- Movimientos de insumos por venta */
IF COL_LENGTH('dbo.MovimientosInventario', 'VentaId') IS NULL
    ALTER TABLE dbo.MovimientosInventario ADD VentaId INT NULL
        CONSTRAINT FK_MovimientosInventario_Ventas FOREIGN KEY REFERENCES dbo.Ventas(Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_MovimientosInventario_Motivo' AND definition LIKE '%Anulacion%')
BEGIN
    IF OBJECT_ID('dbo.CK_MovimientosInventario_Motivo') IS NOT NULL
        ALTER TABLE dbo.MovimientosInventario DROP CONSTRAINT CK_MovimientosInventario_Motivo;
    ALTER TABLE dbo.MovimientosInventario ADD CONSTRAINT CK_MovimientosInventario_Motivo CHECK (
        (Tipo = 'Entrada' AND Motivo IN ('Inicial', 'Compra', 'Devolucion', 'Ajuste', 'Anulacion'))
        OR (Tipo = 'Salida' AND Motivo IN ('Uso', 'Produccion', 'Perdida', 'Vencido', 'Ajuste', 'Venta')));
END
GO
