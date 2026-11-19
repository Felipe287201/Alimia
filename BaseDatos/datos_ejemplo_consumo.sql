/* =============================================================================
   Alimia · Datos de ejemplo para la gráfica de Consumo
   Crea ~4 años de salidas diarias para 4 insumos. Son solo historial: NO cambian
   las existencias actuales. El Queso campesino consume 50 % más en la última semana
   para que la gráfica muestre el aviso «Alto».
   Solo se ejecuta si aún no hay salidas registradas (no duplica datos).
   ============================================================================= */
USE Alimia;
GO

IF EXISTS (SELECT 1 FROM MovimientosInventario WHERE Tipo = 'Salida')
BEGIN
    PRINT 'Ya hay salidas registradas: no se cargan datos de ejemplo.';
    RETURN;
END

DECLARE @Usuario INT = (SELECT TOP 1 u.Id FROM Usuarios u JOIN Roles r ON r.Id = u.RolId
                        WHERE u.Activo = 1 ORDER BY r.NivelAcceso DESC, u.Id);
DECLARE @Hoy DATE = CAST(GETDATE() AS DATE);
DECLARE @Dias INT = 4 * 365;

;WITH Dias AS (
    SELECT TOP (@Dias) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS Hace
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
),
Insumos AS (
    -- Consumo diario promedio de cada insumo
    SELECT p.Id, v.Base, v.Nombre, p.PrecioCompra
    FROM (VALUES (N'Queso campesino', 1.20), (N'Pollo', 2.00), (N'Harina de maíz', 1.50), (N'Aceite vegetal', 0.60)) v(Nombre, Base)
    JOIN Productos p ON p.Nombre = v.Nombre AND p.Activo = 1
)
INSERT INTO MovimientosInventario (ProductoId, Tipo, Motivo, Cantidad, CostoUnitario, FechaMovimiento, PedidoId, UsuarioRegistroId)
SELECT i.Id,
       'Salida',
       'Uso',
       -- base · variación diaria (±25 %) · crecimiento suave del negocio en el tiempo · pico reciente del queso
       CAST(ROUND(i.Base
                  * (0.75 + (ABS(CHECKSUM(NEWID())) % 500) / 1000.0)
                  * (1 + (@Dias - d.Hace) / CAST(@Dias AS FLOAT) * 0.25)
                  * CASE WHEN i.Nombre = N'Queso campesino' AND d.Hace < 7 THEN 1.5 ELSE 1 END, 2) AS DECIMAL(12, 2)),
       i.PrecioCompra,
       DATEADD(MINUTE, (ABS(CHECKSUM(NEWID())) % 600) + 480, CAST(DATEADD(DAY, -d.Hace, @Hoy) AS DATETIME2)),
       NULL,
       @Usuario
FROM Dias d CROSS JOIN Insumos i;

PRINT CONCAT('Salidas de ejemplo creadas: ', @@ROWCOUNT);
GO

/* Para borrar estos datos de ejemplo (todas las salidas sin pedido asociado):
DELETE FROM MovimientosInventario WHERE Tipo = 'Salida' AND PedidoId IS NULL;
*/
