/* =============================================================================
   Alimia · Costos del inventario
   - Unidades de uso y de compra más comunes (g, lb, bulto, caja…).
   - Cada movimiento guarda su motivo (compra, uso, pérdida, conteo…) y su costo por unidad,
     así se puede valorizar el inventario y calcular costos más adelante.
   Ejecutar sobre la base Alimia. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

/* ---------------------------------------------------------------- Unidades de uso y de compra más comunes */
INSERT INTO dbo.UnidadesMedida (Abreviatura, Nombre)
SELECT v.Abreviatura, v.Nombre
FROM (VALUES ('g', N'Gramo'), ('lb', N'Libra'), ('mL', N'Mililitro'), ('bulto', N'Bulto'), ('caja', N'Caja'),
             ('paca', N'Paca'), ('bandeja', N'Bandeja'), ('bloque', N'Bloque'), ('docena', N'Docena')) v(Abreviatura, Nombre)
WHERE NOT EXISTS (SELECT 1 FROM dbo.UnidadesMedida u WHERE u.Abreviatura = v.Abreviatura OR u.Nombre = v.Nombre);
GO

/* ---------------------------------------------------------------- Motivo y costo de cada movimiento */
IF COL_LENGTH('dbo.MovimientosInventario', 'Motivo') IS NULL
    ALTER TABLE dbo.MovimientosInventario ADD
        Motivo        VARCHAR(20)   NULL,
        CostoUnitario DECIMAL(14,4) NULL;   -- costo por unidad de uso al momento del movimiento
GO

-- Movimientos anteriores a este script: las entradas fueron compras y las salidas, uso; con el costo de hoy.
UPDATE m
SET Motivo = CASE m.Tipo WHEN 'Entrada' THEN 'Compra' ELSE 'Uso' END
FROM dbo.MovimientosInventario m
WHERE m.Motivo IS NULL;

UPDATE m
SET CostoUnitario = p.PrecioCompra
FROM dbo.MovimientosInventario m
INNER JOIN dbo.Productos p ON p.Id = m.ProductoId
WHERE m.CostoUnitario IS NULL;
GO

IF COLUMNPROPERTY(OBJECT_ID('dbo.MovimientosInventario'), 'Motivo', 'AllowsNull') = 1
    ALTER TABLE dbo.MovimientosInventario ALTER COLUMN Motivo VARCHAR(20) NOT NULL;
IF COLUMNPROPERTY(OBJECT_ID('dbo.MovimientosInventario'), 'CostoUnitario', 'AllowsNull') = 1
    ALTER TABLE dbo.MovimientosInventario ALTER COLUMN CostoUnitario DECIMAL(14,4) NOT NULL;
GO

IF OBJECT_ID('dbo.CK_MovimientosInventario_Motivo') IS NULL
    ALTER TABLE dbo.MovimientosInventario ADD CONSTRAINT CK_MovimientosInventario_Motivo CHECK (
        (Tipo = 'Entrada' AND Motivo IN ('Inicial', 'Compra', 'Devolucion', 'Ajuste'))
        OR (Tipo = 'Salida' AND Motivo IN ('Uso', 'Perdida', 'Vencido', 'Ajuste')));
GO

IF OBJECT_ID('dbo.CK_MovimientosInventario_CostoUnitario') IS NULL
    ALTER TABLE dbo.MovimientosInventario ADD CONSTRAINT CK_MovimientosInventario_CostoUnitario CHECK (CostoUnitario >= 0);
GO

/* ---------------------------------------------------------------- Valor del pedido
   Lo escribe quien pide; al llegar, con él se actualiza el costo del insumo. Vacío en los pedidos anteriores.
   El precio por unidad y la presentación del pedido están en proveedores_precios.sql. */
IF COL_LENGTH('dbo.Pedidos', 'ValorTotal') IS NULL
    ALTER TABLE dbo.Pedidos ADD ValorTotal DECIMAL(12,2) NULL;
GO

IF OBJECT_ID('dbo.CK_Pedidos_ValorTotal') IS NULL
    ALTER TABLE dbo.Pedidos ADD CONSTRAINT CK_Pedidos_ValorTotal CHECK (ValorTotal >= 0);
GO

/* ---------------------------------------------------------------- Procedimiento de llegada de pedidos
   Igual que el de alimia_modelo.sql, ahora con el motivo y el costo del movimiento (el costo de hoy del insumo). */
CREATE OR ALTER PROCEDURE dbo.usp_ConfirmarLlegadaPedido
    @PedidoId           INT,
    @UsuarioRegistroId  INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @ProductoId INT, @Cantidad DECIMAL(12,2);

        SELECT @ProductoId = ProductoId, @Cantidad = Cantidad
        FROM Pedidos
        WHERE Id = @PedidoId AND Estado = 'Pendiente';

        IF @ProductoId IS NULL
            THROW 50001, 'El pedido no existe o ya fue procesado.', 1;

        UPDATE Pedidos
        SET Estado = 'Recibido', FechaRecepcion = SYSDATETIME()
        WHERE Id = @PedidoId;

        UPDATE Productos
        SET StockActual = StockActual + @Cantidad,
            FechaModificacion = SYSDATETIME()
        WHERE Id = @ProductoId;

        INSERT INTO MovimientosInventario (ProductoId, Tipo, Motivo, Cantidad, CostoUnitario, PedidoId, UsuarioRegistroId)
        SELECT @ProductoId, 'Entrada', 'Compra', @Cantidad, PrecioCompra, @PedidoId, @UsuarioRegistroId
        FROM Productos
        WHERE Id = @ProductoId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO
