/* =============================================================================
   Alimia · Proveedores y precios de cada insumo
   - Cada proveedor de un insumo dice cómo lo vende (bulto, bloque, kg…), cuánto trae en la unidad de medida
     del insumo y a qué precio. Con eso se pide en su presentación y el total se calcula solo.
   - El pedido guarda lo pactado (presentación, cantidad, precio por unidad y total) aunque luego cambie la lista.
   - Cada movimiento de compra guarda a qué proveedor se le compró.
   - La unidad de compra pasa del insumo (costos_inventario.sql de antes) a cada proveedor.
   Va después de costos_inventario.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

/* ---------------------------------------------------------------- Presentación y precio de cada proveedor */
IF COL_LENGTH('dbo.ProductosProveedores', 'UnidadCompraId') IS NULL
    ALTER TABLE dbo.ProductosProveedores ADD
        UnidadCompraId     INT           NULL,   -- cómo lo vende: bulto, bloque, kg…
        FactorCompra       DECIMAL(12,4) NULL,   -- cuántas unidades de medida del insumo trae
        PrecioCompra       DECIMAL(12,2) NULL,   -- precio de una unidad de compra
        FechaActualizacion DATETIME2     NULL;   -- última vez que cambió el precio
GO

-- Lo que ya había: se vende en la misma unidad de medida del insumo, al costo de hoy.
UPDATE pp
SET UnidadCompraId = p.UnidadMedidaId, FactorCompra = 1, PrecioCompra = p.PrecioCompra, FechaActualizacion = SYSDATETIME()
FROM dbo.ProductosProveedores pp
INNER JOIN dbo.Productos p ON p.Id = pp.ProductoId
WHERE pp.UnidadCompraId IS NULL;
GO

-- Si el insumo ya tenía unidad de compra (versión anterior de costos_inventario.sql), sus proveedores la heredan.
IF COL_LENGTH('dbo.Productos', 'UnidadCompraId') IS NOT NULL
    EXEC('UPDATE pp
          SET UnidadCompraId = p.UnidadCompraId, FactorCompra = p.FactorCompra,
              PrecioCompra = ROUND(p.PrecioCompra * p.FactorCompra, 2)
          FROM dbo.ProductosProveedores pp
          INNER JOIN dbo.Productos p ON p.Id = pp.ProductoId
          WHERE p.UnidadCompraId IS NOT NULL AND pp.UnidadCompraId = p.UnidadMedidaId;');
GO

IF COLUMNPROPERTY(OBJECT_ID('dbo.ProductosProveedores'), 'UnidadCompraId', 'AllowsNull') = 1
BEGIN
    ALTER TABLE dbo.ProductosProveedores ALTER COLUMN UnidadCompraId     INT           NOT NULL;
    ALTER TABLE dbo.ProductosProveedores ALTER COLUMN FactorCompra       DECIMAL(12,4) NOT NULL;
    ALTER TABLE dbo.ProductosProveedores ALTER COLUMN PrecioCompra       DECIMAL(12,2) NOT NULL;
    ALTER TABLE dbo.ProductosProveedores ALTER COLUMN FechaActualizacion DATETIME2     NOT NULL;
END
GO

IF OBJECT_ID('dbo.FK_ProductosProveedores_UnidadesMedida') IS NULL
    ALTER TABLE dbo.ProductosProveedores ADD CONSTRAINT FK_ProductosProveedores_UnidadesMedida
        FOREIGN KEY (UnidadCompraId) REFERENCES dbo.UnidadesMedida(Id);
IF OBJECT_ID('dbo.CK_ProductosProveedores_FactorCompra') IS NULL
    ALTER TABLE dbo.ProductosProveedores ADD CONSTRAINT CK_ProductosProveedores_FactorCompra CHECK (FactorCompra > 0);
IF OBJECT_ID('dbo.CK_ProductosProveedores_PrecioCompra') IS NULL
    ALTER TABLE dbo.ProductosProveedores ADD CONSTRAINT CK_ProductosProveedores_PrecioCompra CHECK (PrecioCompra >= 0);
IF OBJECT_ID('dbo.DF_ProductosProveedores_FechaActualizacion') IS NULL
    ALTER TABLE dbo.ProductosProveedores ADD CONSTRAINT DF_ProductosProveedores_FechaActualizacion
        DEFAULT SYSDATETIME() FOR FechaActualizacion;
GO

/* ---------------------------------------------------------------- La unidad de compra sale del insumo */
IF OBJECT_ID('dbo.CK_Productos_UnidadCompra') IS NOT NULL
    ALTER TABLE dbo.Productos DROP CONSTRAINT CK_Productos_UnidadCompra;
IF OBJECT_ID('dbo.FK_Productos_UnidadesCompra') IS NOT NULL
    ALTER TABLE dbo.Productos DROP CONSTRAINT FK_Productos_UnidadesCompra;
IF COL_LENGTH('dbo.Productos', 'UnidadCompraId') IS NOT NULL
    ALTER TABLE dbo.Productos DROP COLUMN UnidadCompraId, FactorCompra;
GO

/* ---------------------------------------------------------------- Lo pactado en cada pedido
   Cantidad (de Pedidos) sigue en la unidad de medida del insumo: es la que suma a las existencias.
   Vacíos en los pedidos anteriores a este script. */
IF COL_LENGTH('dbo.Pedidos', 'UnidadCompraId') IS NULL
    ALTER TABLE dbo.Pedidos ADD
        UnidadCompraId INT           NULL,   -- presentación en que se pidió
        FactorCompra   DECIMAL(12,4) NULL,   -- cuánto trae cada una, en la unidad de medida
        CantidadCompra DECIMAL(12,2) NULL,   -- cuántas se pidieron (3 bultos)
        PrecioUnitario DECIMAL(12,2) NULL;   -- precio de cada una
GO

IF OBJECT_ID('dbo.FK_Pedidos_UnidadesMedida') IS NULL
    ALTER TABLE dbo.Pedidos ADD CONSTRAINT FK_Pedidos_UnidadesMedida FOREIGN KEY (UnidadCompraId) REFERENCES dbo.UnidadesMedida(Id);
IF OBJECT_ID('dbo.CK_Pedidos_Presentacion') IS NULL
    ALTER TABLE dbo.Pedidos ADD CONSTRAINT CK_Pedidos_Presentacion CHECK (
        (UnidadCompraId IS NULL AND FactorCompra IS NULL AND CantidadCompra IS NULL AND PrecioUnitario IS NULL)
        OR (UnidadCompraId IS NOT NULL AND FactorCompra > 0 AND CantidadCompra > 0 AND PrecioUnitario >= 0));
GO

/* ---------------------------------------------------------------- A quién se le compró */
IF COL_LENGTH('dbo.MovimientosInventario', 'ProveedorId') IS NULL
    ALTER TABLE dbo.MovimientosInventario ADD ProveedorId INT NULL;   -- solo en compras con proveedor
GO

IF OBJECT_ID('dbo.FK_MovimientosInventario_Proveedores') IS NULL
    ALTER TABLE dbo.MovimientosInventario ADD CONSTRAINT FK_MovimientosInventario_Proveedores
        FOREIGN KEY (ProveedorId) REFERENCES dbo.Proveedores(Id);
GO

-- Las compras que vinieron de un pedido ya saben su proveedor.
UPDATE m
SET ProveedorId = pe.ProveedorId
FROM dbo.MovimientosInventario m
INNER JOIN dbo.Pedidos pe ON pe.Id = m.PedidoId
WHERE m.ProveedorId IS NULL;
GO
