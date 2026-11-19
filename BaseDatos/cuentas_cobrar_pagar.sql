/* =============================================================================
   Alimia · Cuentas por cobrar y por pagar (Caja)
   - Por cobrar: cada venta a crédito no anulada debe su total menos lo abonado. El abono lo anota quien tiene Caja
     y la plata entra a una caja (movimiento «Abono»). Anular la venta saca los abonos de su caja (reverso).
   - Por pagar: cada pedido recibido desde ahora (PorPagar = 1) debe su valor menos lo pagado. El pago sale de una
     caja (movimiento «PagoPedido»). Los pedidos recibidos antes de este script se toman como pagados.
   Va después de caja.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO
-- MovimientosCaja tiene índices filtrados: escribir en ella lo necesita.
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------- Pedidos: deuda con el proveedor */
IF COL_LENGTH('dbo.Pedidos', 'PorPagar') IS NULL
    ALTER TABLE dbo.Pedidos ADD PorPagar BIT NOT NULL CONSTRAINT DF_Pedidos_PorPagar DEFAULT 0;   -- recibido y aún se le debe
GO

/* ---------------------------------------------------------------- Movimientos de caja: abonos y pagos */
IF COL_LENGTH('dbo.MovimientosCaja', 'PedidoId') IS NULL
BEGIN
    ALTER TABLE dbo.MovimientosCaja ADD PedidoId INT NULL
        CONSTRAINT FK_MovimientosCaja_Pedidos FOREIGN KEY REFERENCES dbo.Pedidos(Id);
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_MovimientosCaja_PedidoId')
    CREATE INDEX IX_MovimientosCaja_PedidoId ON dbo.MovimientosCaja (PedidoId) WHERE PedidoId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_MovimientosCaja_Motivo' AND definition LIKE '%PagoPedido%')
BEGIN
    IF OBJECT_ID('dbo.CK_MovimientosCaja_Motivo') IS NOT NULL
        ALTER TABLE dbo.MovimientosCaja DROP CONSTRAINT CK_MovimientosCaja_Motivo;
    ALTER TABLE dbo.MovimientosCaja ADD CONSTRAINT CK_MovimientosCaja_Motivo CHECK (Motivo IN
        ('Apertura', 'Manual', 'Venta', 'Planilla', 'Transferencia', 'Cuadre', 'Reverso', 'Abono', 'PagoPedido'));
END
GO
