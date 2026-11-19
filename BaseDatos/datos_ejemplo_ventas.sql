/* =============================================================================
   Alimia · Datos de ejemplo: producción, ventas y planilla de ruta (basado en la planilla de contabilidad)
   Para ver Producción y Ventas con números, con las referencias «EJ-» de la fábrica de arepas:
   - Hace 3 y 2 días: plan de producción y lo producido (gasta los insumos de la receta, como en la app).
   - Ayer y antier: tres ventas (restaurante con su 20 %, distribuidora a crédito con su precio especial y una sin cliente).
   - Ayer: la planilla de ruta cerrada de un vendedor de ejemplo, con lo que le quedó para hoy.
   Todo usa referencias «EJ-». BORRARLO ANTES DE ENTREGAR AL CLIENTE (al final está cómo).
   Va después de planillas_ruta.sql, datos_ejemplo_referencias.sql, datos_ejemplo_clientes.sql y
   datos_ejemplo_asistencia.sql (el vendedor es una de sus personas ficticias).
   Se puede volver a ejecutar: si ya hay producción de ejemplo no hace nada.
   ============================================================================= */
USE Alimia;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM MovimientosReferencias m JOIN Referencias r ON r.Id = m.ReferenciaId
           WHERE r.Codigo LIKE 'EJ-%' AND m.Motivo = 'Produccion')
BEGIN
    PRINT 'Ya hay producción de ejemplo: no se agrega nada.';
    RETURN;
END

DECLARE @Hoy DATE = CAST(GETDATE() AS DATE);
DECLARE @Dia1 DATE = DATEADD(DAY, -3, @Hoy), @Dia2 DATE = DATEADD(DAY, -2, @Hoy), @Ayer DATE = DATEADD(DAY, -1, @Hoy);
DECLARE @Admin INT = (SELECT TOP 1 u.Id FROM Usuarios u JOIN Roles r ON r.Id = u.RolId ORDER BY r.NivelAcceso DESC, u.Id);
-- Vendedor de ejemplo: una persona ficticia de datos_ejemplo_asistencia.sql (si no está, el administrador).
DECLARE @Vendedor INT = COALESCE((SELECT Id FROM Usuarios WHERE Cedula = '1000000104'), @Admin);

IF (SELECT COUNT(*) FROM Referencias WHERE Codigo LIKE 'EJ-%') < 5
    THROW 50001, 'Faltan las referencias de ejemplo: ejecuta antes datos_ejemplo_referencias.sql.', 1;
IF EXISTS (SELECT 1 FROM PlanesProduccion WHERE Fecha IN (@Dia1, @Dia2))
    THROW 50002, 'Ya hay un plan de producción hace 2 o 3 días: este ejemplo no lo pisa.', 1;
IF (SELECT COUNT(*) FROM Clientes WHERE Documento IN ('EJ-900200001', 'EJ-1010000001')) < 2
    THROW 50006, 'Faltan los clientes de ejemplo: ejecuta antes datos_ejemplo_clientes.sql.', 1;
IF EXISTS (SELECT 1 FROM PlanillasRuta WHERE UsuarioVendedorId = @Vendedor)
    THROW 50003, 'El vendedor de ejemplo ya tiene planillas de ruta.', 1;

BEGIN TRANSACTION;

/* ---------------------------------------------------------------- Producción: plan y lo producido */
DECLARE @Producido TABLE (Codigo VARCHAR(30), Fecha DATE, Cantidad DECIMAL(12,2));
INSERT INTO @Producido VALUES
    ('EJ-ANT5', @Dia1, 200), ('EJ-X10', @Dia1, 50),
    ('EJ-RQ5', @Dia2, 100), ('EJ-QMB', @Dia2, 100), ('EJ-OBLEA', @Dia2, 100);

INSERT INTO PlanesProduccion (Fecha, Capacidad, UsuarioRegistroId, FechaCreacion)
SELECT d.Fecha, 600, @Admin, CAST(d.Fecha AS DATETIME2) FROM (SELECT DISTINCT Fecha FROM @Producido) d;

-- Lo que gasta cada referencia según su receta (lote que rinde «Rendimiento»), redondeado como en la app.
DECLARE @Gasto TABLE (PlanId INT, ReferenciaId INT, ProductoId INT, Cantidad DECIMAL(12,2), Costo DECIMAL(12,2), Fecha DATE);
INSERT INTO @Gasto
SELECT pl.Id, r.Id, i.Id, ROUND(l.Cantidad * pr.Cantidad / r.Rendimiento, 2), i.PrecioCompra, pr.Fecha
FROM @Producido pr
JOIN Referencias r ON r.Codigo = pr.Codigo
JOIN PlanesProduccion pl ON pl.Fecha = pr.Fecha
JOIN RecetasInsumos l ON l.ReferenciaId = r.Id
JOIN Productos i ON i.Id = l.ProductoId
WHERE ROUND(l.Cantidad * pr.Cantidad / r.Rendimiento, 2) > 0;

IF EXISTS (SELECT 1 FROM @Gasto g JOIN Productos i ON i.Id = g.ProductoId
           GROUP BY i.Id, i.StockActual HAVING SUM(g.Cantidad) > i.StockActual)
    THROW 50004, 'No alcanzan los insumos de ejemplo para producir: revisa sus existencias.', 1;

INSERT INTO MovimientosInventario (ProductoId, Tipo, Motivo, Cantidad, CostoUnitario, FechaMovimiento, PlanProduccionId, UsuarioRegistroId)
SELECT ProductoId, 'Salida', 'Produccion', Cantidad, Costo, CAST(Fecha AS DATETIME2), PlanId, @Admin FROM @Gasto;

UPDATE i SET StockActual = i.StockActual - g.Total, FechaModificacion = SYSDATETIME()
FROM Productos i JOIN (SELECT ProductoId, SUM(Cantidad) AS Total FROM @Gasto GROUP BY ProductoId) g ON g.ProductoId = i.Id;

-- Costo de cada unidad: lo que costaron sus insumos ÷ lo producido.
DECLARE @Costo TABLE (PlanId INT, ReferenciaId INT, Cantidad DECIMAL(12,2), CostoUnitario DECIMAL(14,4), Fecha DATE);
INSERT INTO @Costo
SELECT pl.Id, r.Id, pr.Cantidad, (SELECT SUM(g.Cantidad * g.Costo) FROM @Gasto g WHERE g.ReferenciaId = r.Id) / pr.Cantidad, pr.Fecha
FROM @Producido pr JOIN Referencias r ON r.Codigo = pr.Codigo JOIN PlanesProduccion pl ON pl.Fecha = pr.Fecha;

INSERT INTO PlanesProduccionReferencias (PlanProduccionId, ReferenciaId, CantidadPlaneada, CantidadProducida, CostoUnitario, FechaProduccion, UsuarioProduccionId)
SELECT PlanId, ReferenciaId, Cantidad, Cantidad, CostoUnitario, CAST(Fecha AS DATETIME2), @Admin FROM @Costo;

INSERT INTO MovimientosReferencias (ReferenciaId, Tipo, Motivo, Cantidad, CostoUnitario, FechaMovimiento, PlanProduccionId, UsuarioRegistroId)
SELECT ReferenciaId, 'Entrada', 'Produccion', Cantidad, CostoUnitario, CAST(Fecha AS DATETIME2), PlanId, @Admin FROM @Costo;

UPDATE r SET CostoPromedio = ROUND((r.StockActual * r.CostoPromedio + c.Cantidad * c.CostoUnitario) / (r.StockActual + c.Cantidad), 2),
             StockActual = r.StockActual + c.Cantidad
FROM Referencias r JOIN @Costo c ON c.ReferenciaId = r.Id;

/* ---------------------------------------------------------------- Ventas a clientes (precio de su lista) */
-- El cliente va por su NIT de ejemplo (EJ-Restaurante La Esquina y EJ-Distribuidora Andrés).
DECLARE @Ventas TABLE (Numero INT, Documento VARCHAR(20), FormaPago VARCHAR(15), Fecha DATETIME2);
INSERT INTO @Ventas VALUES
    (1, NULL,            'Transferencia', DATEADD(HOUR, 10, CAST(@Dia2 AS DATETIME2))),
    (2, 'EJ-900200001',  'Efectivo',      DATEADD(HOUR, 9,  CAST(@Ayer AS DATETIME2))),
    (3, 'EJ-1010000001', 'Credito',       DATEADD(HOUR, 11, CAST(@Ayer AS DATETIME2)));
DECLARE @Lineas TABLE (Numero INT, Codigo VARCHAR(30), Cantidad DECIMAL(12,2));
INSERT INTO @Lineas VALUES (1, 'EJ-QMB', 10), (2, 'EJ-ANT5', 20), (2, 'EJ-RQ5', 10), (3, 'EJ-RQ5', 20), (3, 'EJ-X10', 10);

DECLARE @VentaId TABLE (Numero INT, Id INT);
MERGE Ventas AS destino
USING (SELECT v.Numero, c.Id AS ClienteId, v.FormaPago, v.Fecha FROM @Ventas v LEFT JOIN Clientes c ON c.Documento = v.Documento) AS origen
ON 1 = 0
WHEN NOT MATCHED THEN INSERT (ClienteId, FormaPago, Total, Observacion, FechaVenta, UsuarioVendedorId)
    VALUES (origen.ClienteId, origen.FormaPago, 0, N'EJ-Venta de ejemplo', origen.Fecha, @Vendedor)
OUTPUT origen.Numero, inserted.Id INTO @VentaId;

-- Precio: el especial de la lista del cliente o el precio base menos su descuento, al peso; sin cliente, precio base.
INSERT INTO VentasReferencias (VentaId, ReferenciaId, Cantidad, PrecioUnitario, CostoUnitario)
SELECT vi.Id, r.Id, l.Cantidad,
       COALESCE(pe.Precio, ROUND(r.PrecioVenta * (1 - COALESCE(lp.Descuento, 0) / 100), 0)), r.CostoPromedio
FROM @Lineas l
JOIN @VentaId vi ON vi.Numero = l.Numero
JOIN Ventas v ON v.Id = vi.Id
JOIN Referencias r ON r.Codigo = l.Codigo
LEFT JOIN Clientes c ON c.Id = v.ClienteId
LEFT JOIN ListasPrecios lp ON lp.Id = c.ListaPrecioId AND lp.Activo = 1
LEFT JOIN ListasPreciosReferencias pe ON pe.ListaPrecioId = lp.Id AND pe.ReferenciaId = r.Id;

UPDATE v SET Total = (SELECT SUM(l.Cantidad * l.PrecioUnitario) FROM VentasReferencias l WHERE l.VentaId = v.Id)
FROM Ventas v JOIN @VentaId vi ON vi.Id = v.Id;

INSERT INTO MovimientosReferencias (ReferenciaId, Tipo, Motivo, Cantidad, CostoUnitario, FechaMovimiento, VentaId, UsuarioRegistroId)
SELECT l.ReferenciaId, 'Salida', 'Venta', l.Cantidad, l.CostoUnitario, v.FechaVenta, v.Id, @Vendedor
FROM VentasReferencias l JOIN Ventas v ON v.Id = l.VentaId JOIN @VentaId vi ON vi.Id = v.Id;

UPDATE r SET StockActual = r.StockActual - s.Total
FROM Referencias r
JOIN (SELECT l.ReferenciaId, SUM(l.Cantidad) AS Total FROM VentasReferencias l JOIN @VentaId vi ON vi.Id = l.VentaId GROUP BY l.ReferenciaId) s
  ON s.ReferenciaId = r.Id;

/* ---------------------------------------------------------------- Planilla de ruta de ayer (cerrada, a precio base) */
DECLARE @PlanillaId INT;
INSERT INTO PlanillasRuta (Fecha, UsuarioVendedorId, ListaPrecioId, CarguesRegistrados, Cerrada, FechaCreacion, UsuarioRegistroId, FechaCierre, UsuarioCierreId)
VALUES (@Ayer, @Vendedor, NULL, 2, 1, DATEADD(HOUR, 6, CAST(@Ayer AS DATETIME2)), @Vendedor,
        DATEADD(HOUR, 17, CAST(@Ayer AS DATETIME2)), @Vendedor);
SET @PlanillaId = SCOPE_IDENTITY();

DECLARE @Ruta TABLE (Codigo VARCHAR(30), Cargue1 DECIMAL(12,2), Cargue2 DECIMAL(12,2), Devoluciones DECIMAL(12,2),
                     Cambios DECIMAL(12,2), Queda DECIMAL(12,2));
INSERT INTO @Ruta VALUES
    ('EJ-ANT5', 60, 30, 5, 0, 10),
    ('EJ-OBLEA', 40, 0, 0, 2, 0),
    ('EJ-QMB', 30, 0, 0, 0, 5);

IF EXISTS (SELECT 1 FROM @Ruta x JOIN Referencias r ON r.Codigo = x.Codigo WHERE x.Cargue1 + x.Cargue2 > r.StockActual)
    THROW 50005, 'No alcanza el producto terminado de ejemplo para el cargue.', 1;

INSERT INTO PlanillasRutaReferencias (PlanillaRutaId, ReferenciaId, Cargue1, Cargue2, Devoluciones, Cambios, Queda, PrecioUnitario, CostoUnitario)
SELECT @PlanillaId, r.Id, x.Cargue1, x.Cargue2, x.Devoluciones, x.Cambios, x.Queda, r.PrecioVenta, r.CostoPromedio
FROM @Ruta x JOIN Referencias r ON r.Codigo = x.Codigo;

-- Cada cargue saca producto terminado; las devoluciones vuelven al cerrar.
INSERT INTO MovimientosReferencias (ReferenciaId, Tipo, Motivo, Cantidad, CostoUnitario, FechaMovimiento, PlanillaRutaId, UsuarioRegistroId)
SELECT l.ReferenciaId, 'Salida', 'Cargue', c.Cantidad, l.CostoUnitario, DATEADD(HOUR, c.Hora, CAST(@Ayer AS DATETIME2)), @PlanillaId, @Vendedor
FROM PlanillasRutaReferencias l
CROSS APPLY (VALUES (l.Cargue1, 6), (l.Cargue2, 12)) c(Cantidad, Hora)
WHERE l.PlanillaRutaId = @PlanillaId AND c.Cantidad > 0
UNION ALL
SELECT l.ReferenciaId, 'Entrada', 'Devolucion', l.Devoluciones, l.CostoUnitario, DATEADD(HOUR, 17, CAST(@Ayer AS DATETIME2)), @PlanillaId, @Vendedor
FROM PlanillasRutaReferencias l
WHERE l.PlanillaRutaId = @PlanillaId AND l.Devoluciones > 0;

UPDATE r SET StockActual = r.StockActual - l.Cargue1 - l.Cargue2 + l.Devoluciones
FROM Referencias r JOIN PlanillasRutaReferencias l ON l.ReferenciaId = r.Id AND l.PlanillaRutaId = @PlanillaId;

UPDATE PlanillasRuta
SET Total = (SELECT SUM((l.Ayer + l.Cargue1 + l.Cargue2 + l.Cargue3 - l.Devoluciones - l.Cambios - l.Queda) * l.PrecioUnitario)
             FROM PlanillasRutaReferencias l WHERE l.PlanillaRutaId = @PlanillaId)
WHERE Id = @PlanillaId;

COMMIT;

-- Resumen: producto terminado que queda de cada referencia de ejemplo.
SELECT r.Nombre AS Referencia, r.StockActual AS Hay, r.CostoPromedio AS [Costo por unidad]
FROM Referencias r WHERE r.Codigo LIKE 'EJ-%' ORDER BY r.Nombre;
GO

/* ---------------------------------------------------------------- Para borrar estos datos de ejemplo
-- Va antes de borrar los de datos_ejemplo_clientes.sql y datos_ejemplo_referencias.sql. Borra todo lo de las
-- referencias «EJ-»: producción, ventas y planillas de ruta (también lo que se haya registrado en la app con ellas,
-- y la plata que eso movió en Caja).
SET QUOTED_IDENTIFIER ON;   -- Caja tiene índices filtrados (SSMS ya lo trae así; sqlcmd no)
DELETE m FROM MovimientosReferencias m JOIN Referencias r ON r.Id = m.ReferenciaId WHERE r.Codigo LIKE 'EJ-%';
DELETE l FROM VentasReferencias l JOIN Referencias r ON r.Id = l.ReferenciaId WHERE r.Codigo LIKE 'EJ-%';
DELETE c FROM MovimientosCaja c JOIN Ventas v ON v.Id = c.VentaId
WHERE NOT EXISTS (SELECT 1 FROM VentasReferencias l WHERE l.VentaId = v.Id)
  AND NOT EXISTS (SELECT 1 FROM MovimientosReferencias m WHERE m.VentaId = v.Id);
DELETE v FROM Ventas v
WHERE NOT EXISTS (SELECT 1 FROM VentasReferencias l WHERE l.VentaId = v.Id)
  AND NOT EXISTS (SELECT 1 FROM MovimientosReferencias m WHERE m.VentaId = v.Id);
DELETE l FROM PlanillasRutaReferencias l JOIN Referencias r ON r.Id = l.ReferenciaId WHERE r.Codigo LIKE 'EJ-%';
DELETE c FROM MovimientosCaja c JOIN PlanillasRuta p ON p.Id = c.PlanillaRutaId
WHERE NOT EXISTS (SELECT 1 FROM PlanillasRutaReferencias l WHERE l.PlanillaRutaId = p.Id)
  AND NOT EXISTS (SELECT 1 FROM MovimientosReferencias m WHERE m.PlanillaRutaId = p.Id);
DELETE p FROM PlanillasRuta p
WHERE NOT EXISTS (SELECT 1 FROM PlanillasRutaReferencias l WHERE l.PlanillaRutaId = p.Id)
  AND NOT EXISTS (SELECT 1 FROM MovimientosReferencias m WHERE m.PlanillaRutaId = p.Id);
DELETE mi FROM MovimientosInventario mi JOIN Productos i ON i.Id = mi.ProductoId
WHERE i.Codigo LIKE 'EJ-%' AND mi.PlanProduccionId IS NOT NULL;
DELETE l FROM PlanesProduccionReferencias l JOIN Referencias r ON r.Id = l.ReferenciaId WHERE r.Codigo LIKE 'EJ-%';
DELETE p FROM PlanesProduccion p
WHERE NOT EXISTS (SELECT 1 FROM PlanesProduccionReferencias l WHERE l.PlanProduccionId = p.Id)
  AND NOT EXISTS (SELECT 1 FROM MovimientosInventario m WHERE m.PlanProduccionId = p.Id)
  AND NOT EXISTS (SELECT 1 FROM MovimientosReferencias m WHERE m.PlanProduccionId = p.Id);
*/
