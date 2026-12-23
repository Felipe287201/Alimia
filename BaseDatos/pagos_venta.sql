/* =============================================================================
   Alimia · Una venta pagada con varias formas de pago
   - MovimientosCaja.FormaPago: con qué se pagó esa parte de la venta (o por dónde se devolvió). Una venta pagada parte en
     efectivo y parte por transferencia deja un movimiento por cada una. NULL en los movimientos de antes (vale la forma
     de pago de la venta) y en los que no son de ventas.
   Va después de membresia_empresas.sql y ANTES de publicar la versión que la usa. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO

IF COL_LENGTH('dbo.MovimientosCaja', 'FormaPago') IS NULL
    ALTER TABLE dbo.MovimientosCaja ADD FormaPago VARCHAR(15) NULL
        CONSTRAINT CK_MovimientosCaja_FormaPago CHECK (FormaPago IN ('Efectivo', 'Transferencia', 'Tarjeta', 'Credito'));
GO
