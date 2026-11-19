/* =============================================================================
   Alimia · Devoluciones de ventas (Punto de venta)
   - VentasProductos.CantidadDevuelta: cuántas de esa línea devolvió el cliente. Ventas.Total queda en lo vigente
     (lo vendido menos lo devuelto), así todo lo que suma ventas ya no cuenta lo devuelto.
   - Ventas.CambioDeVentaId / SaldoCambio: la venta nueva de un cambio dice de qué tiquete vino y cuánto valía lo
     devuelto (se descontó de lo que pagó el cliente).
   - MovimientosCaja.Motivo «Devolucion»: la plata que se le devolvió al cliente (o que se le abonó en el cambio).
   Va después de ingreso_cedula.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH('dbo.VentasProductos', 'CantidadDevuelta') IS NULL
    ALTER TABLE dbo.VentasProductos ADD CantidadDevuelta DECIMAL(12,2) NOT NULL
        CONSTRAINT DF_VentasProductos_CantidadDevuelta DEFAULT 0;
GO
IF OBJECT_ID('dbo.CK_VentasProductos_CantidadDevuelta') IS NULL
    ALTER TABLE dbo.VentasProductos ADD CONSTRAINT CK_VentasProductos_CantidadDevuelta
        CHECK (CantidadDevuelta >= 0 AND CantidadDevuelta <= Cantidad);
GO

IF COL_LENGTH('dbo.Ventas', 'CambioDeVentaId') IS NULL
    ALTER TABLE dbo.Ventas ADD CambioDeVentaId INT NULL;
GO
IF COL_LENGTH('dbo.Ventas', 'SaldoCambio') IS NULL
    ALTER TABLE dbo.Ventas ADD SaldoCambio DECIMAL(14,2) NOT NULL CONSTRAINT DF_Ventas_SaldoCambio DEFAULT 0;
GO
IF OBJECT_ID('dbo.FK_Ventas_CambioDeVenta') IS NULL
    ALTER TABLE dbo.Ventas ADD CONSTRAINT FK_Ventas_CambioDeVenta
        FOREIGN KEY (EmpresaId, CambioDeVentaId) REFERENCES dbo.Ventas (EmpresaId, Id);
GO
IF OBJECT_ID('dbo.CK_Ventas_SaldoCambio') IS NULL
    ALTER TABLE dbo.Ventas ADD CONSTRAINT CK_Ventas_SaldoCambio
        CHECK (SaldoCambio >= 0 AND (SaldoCambio = 0 OR CambioDeVentaId IS NOT NULL));
GO

/* ---------------------------------------------------------------- Motivo de caja */
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_MovimientosCaja_Motivo' AND definition LIKE '%Devolucion%')
BEGIN
    IF OBJECT_ID('dbo.CK_MovimientosCaja_Motivo') IS NOT NULL
        ALTER TABLE dbo.MovimientosCaja DROP CONSTRAINT CK_MovimientosCaja_Motivo;
    ALTER TABLE dbo.MovimientosCaja ADD CONSTRAINT CK_MovimientosCaja_Motivo CHECK (Motivo IN
        ('Apertura', 'Manual', 'Venta', 'Planilla', 'Transferencia', 'Cuadre', 'Reverso', 'Abono', 'PagoPedido', 'Vale', 'Comision',
         'Devolucion'));
END
GO
