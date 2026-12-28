/* =============================================================================
   Alimia · Retiros de la caja del Punto de venta
   - MovimientosCaja.Motivo acepta 'Retiro': la plata que alguien saca de la caja en el día (FormaPago: Efectivo o
     Transferencia; vacía es efectivo). Descripcion lleva para qué fue y UsuarioVendedorId quién la retiró.
   - MovimientosCaja.MovimientoAnuladoId: en el reverso de un retiro mal escrito, cuál anula (a lo sumo uno por retiro).
     Descripcion lleva por qué y UsuarioRegistroId quién lo anuló.
   Va después de pagos_venta.sql y ANTES de publicar la versión que la usa. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_MovimientosCaja_Motivo' AND definition LIKE '%Retiro%')
BEGIN
    IF OBJECT_ID('dbo.CK_MovimientosCaja_Motivo') IS NOT NULL
        ALTER TABLE dbo.MovimientosCaja DROP CONSTRAINT CK_MovimientosCaja_Motivo;
    ALTER TABLE dbo.MovimientosCaja ADD CONSTRAINT CK_MovimientosCaja_Motivo CHECK (Motivo IN
        ('Apertura', 'Manual', 'Venta', 'Planilla', 'Transferencia', 'Cuadre', 'Reverso', 'Abono', 'PagoPedido', 'Vale', 'Comision', 'Devolucion', 'Retiro'));
END
GO

IF COL_LENGTH('dbo.MovimientosCaja', 'MovimientoAnuladoId') IS NULL
    ALTER TABLE dbo.MovimientosCaja ADD MovimientoAnuladoId INT NULL;
GO
IF OBJECT_ID('dbo.FK_MovimientosCaja_MovimientosAnulado') IS NULL
    ALTER TABLE dbo.MovimientosCaja ADD CONSTRAINT FK_MovimientosCaja_MovimientosAnulado
        FOREIGN KEY (EmpresaId, MovimientoAnuladoId) REFERENCES dbo.MovimientosCaja (EmpresaId, Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_MovimientosCaja_Empresa_MovimientoAnuladoId' AND object_id = OBJECT_ID('dbo.MovimientosCaja'))
    CREATE UNIQUE INDEX UQ_MovimientosCaja_Empresa_MovimientoAnuladoId ON dbo.MovimientosCaja (EmpresaId, MovimientoAnuladoId)
        WHERE MovimientoAnuladoId IS NOT NULL;
GO
