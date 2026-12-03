/* =============================================================================
   Alimia · Datos de ejemplo: Meta de vendedores (Punto de venta)
   Para validar Meta de vendedores con números conocidos:
   - Metas (son por día), en la sección que aún no tenga:
     Venta local: 10 prendas → $500, 20 → $1.000, 30 → $2.000. Venta promoción: 15 → $300, 30 → $500, 45 → $800.
   - Ventas de hasta 3 vendedores de la empresa en 4 días: hoy y los 3 anteriores, con las prendas fijas de @Plan
     (una venta por cada 3 prendas), con la primera prenda con precio de cada sección. Llevan la observación
     «EJ- meta de ejemplo».
     Solo son ventas: no bajan las existencias ni entran a la caja.
   Escoger la empresa en @EmpresaId. BORRARLO ANTES DE ENTREGAR AL CLIENTE (al final está cómo).
   Va después de secciones_prendas.sql. Se puede volver a ejecutar: borra las ventas de ejemplo de antes y las vuelve a
   crear contando desde hoy (las metas solo van en la sección que no tiene).
   ============================================================================= */
USE Alimia;
GO

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @EmpresaId INT = 1003;
EXEC sp_set_session_context N'EmpresaId', @EmpresaId;

DECLARE @Marca NVARCHAR(30) = N'EJ- meta de ejemplo';
DECLARE @PrendasPorVenta INT = 3;

-- Prendas que vende cada vendedor (por orden) cada día (0 = hoy, 1 = ayer…) en Venta local y en Venta promoción.
DECLARE @Plan TABLE (Orden INT, DiasAtras INT, Local INT, Promocion INT);
INSERT INTO @Plan VALUES
    (1, 0, 32, 47), (1, 1, 21, 30), (1, 2, 12, 16), (1, 3,  5,  8),
    (2, 0, 18, 31), (2, 1,  9, 14), (2, 2, 25, 46), (2, 3, 30, 15),
    (3, 0,  4,  6), (3, 1, 10, 15), (3, 2,  0,  0), (3, 3,  7, 29);

-- Hasta 3 vendedores: personas registradas que no entran a Alimia (las cuentas con que se registran las ventas no).
DECLARE @Vendedores TABLE (Orden INT PRIMARY KEY, UsuarioId INT);
INSERT INTO @Vendedores
SELECT TOP 3 ROW_NUMBER() OVER (ORDER BY u.Id), u.Id
FROM Usuarios u JOIN Roles r ON r.Id = u.RolId
WHERE u.Activo = 1 AND u.Ingreso = 'Ninguno' AND r.NivelAcceso = 10
ORDER BY u.Id;
IF NOT EXISTS (SELECT 1 FROM @Vendedores)
    THROW 50002, 'La empresa no tiene vendedores («No entra», perfil Consulta).', 1;

-- La prenda de cada sección: la primera activa con precio.
DECLARE @Prendas TABLE (Seccion NVARCHAR(12) PRIMARY KEY, ProductoId INT, Precio DECIMAL(12,2), Costo DECIMAL(14,4));
INSERT INTO @Prendas
SELECT s.Seccion, p.Id, p.PrecioVenta, p.PrecioCompra
FROM (VALUES (N'Ventas'), (N'Promociones')) s(Seccion)
CROSS APPLY (SELECT TOP 1 Id, PrecioVenta, PrecioCompra FROM Productos
             WHERE Activo = 1 AND PrecioVenta > 0 AND Seccion = s.Seccion ORDER BY Id) p;
IF (SELECT COUNT(*) FROM @Prendas) < 2
    THROW 50001, 'La empresa necesita prendas con precio en Venta local y en Venta promoción: revisa @EmpresaId.', 1;

BEGIN TRANSACTION;

INSERT INTO MetasVenta (Seccion, Prendas, Valor)
SELECT m.Seccion, m.Prendas, m.Valor
FROM (VALUES (N'Ventas', 10, 500), (N'Ventas', 20, 1000), (N'Ventas', 30, 2000),
             (N'Promociones', 15, 300), (N'Promociones', 30, 500), (N'Promociones', 45, 800)) m(Seccion, Prendas, Valor)
WHERE NOT EXISTS (SELECT 1 FROM MetasVenta x WHERE x.Seccion = m.Seccion);

-- Las de antes se borran para que queden solo las de estos 4 días.
DELETE l FROM VentasProductos l JOIN Ventas v ON v.Id = l.VentaId WHERE v.Observacion = @Marca;
DELETE FROM Ventas WHERE Observacion = @Marca;

-- Cada fila del plan y sección, partida en ventas de hasta 3 prendas, a las 10:00 de su día (hoy, sin pasar de ahora).
DECLARE @Pendientes TABLE (Fila INT IDENTITY PRIMARY KEY, UsuarioId INT, Fecha DATETIME2, Seccion NVARCHAR(12), Faltan INT);
INSERT INTO @Pendientes (UsuarioId, Fecha, Seccion, Faltan)
SELECT v.UsuarioId,
       (SELECT MIN(f) FROM (VALUES (DATEADD(HOUR, 10, CAST(DATEADD(DAY, -p.DiasAtras, CAST(GETDATE() AS DATE)) AS DATETIME2))),
                                   (SYSDATETIME())) x(f)),
       s.Seccion, CASE s.Seccion WHEN N'Ventas' THEN p.Local ELSE p.Promocion END
FROM @Plan p JOIN @Vendedores v ON v.Orden = p.Orden
CROSS JOIN (VALUES (N'Ventas'), (N'Promociones')) s(Seccion);

DECLARE @Fila INT = (SELECT MIN(Fila) FROM @Pendientes WHERE Faltan > 0), @Cantidad INT, @Venta INT;
WHILE @Fila IS NOT NULL
BEGIN
    SET @Cantidad = (SELECT CASE WHEN Faltan < @PrendasPorVenta THEN Faltan ELSE @PrendasPorVenta END FROM @Pendientes WHERE Fila = @Fila);
    INSERT INTO Ventas (FormaPago, Total, Descuento, SaldoCambio, Observacion, FechaVenta, UsuarioVendedorId, Anulada)
    SELECT 'Efectivo', @Cantidad * r.Precio, 0, 0, @Marca, p.Fecha, p.UsuarioId, 0
    FROM @Pendientes p JOIN @Prendas r ON r.Seccion = p.Seccion WHERE p.Fila = @Fila;
    SET @Venta = SCOPE_IDENTITY();
    INSERT INTO VentasProductos (VentaId, ProductoId, Cantidad, PrecioUnitario, CostoUnitario, CantidadDevuelta, Seccion)
    SELECT @Venta, r.ProductoId, @Cantidad, r.Precio, r.Costo, 0, p.Seccion
    FROM @Pendientes p JOIN @Prendas r ON r.Seccion = p.Seccion WHERE p.Fila = @Fila;
    UPDATE @Pendientes SET Faltan = Faltan - @Cantidad WHERE Fila = @Fila;
    SET @Fila = (SELECT MIN(Fila) FROM @Pendientes WHERE Faltan > 0);
END

COMMIT;

-- Lo que quedó, para comparar con la tabla: prendas de cada día y la prenda (con su precio) de cada sección.
SELECT u.Nombres, Dia = CAST(DATEADD(DAY, -p.DiasAtras, CAST(GETDATE() AS DATE)) AS DATE), p.Local, p.Promocion
FROM @Plan p JOIN @Vendedores v ON v.Orden = p.Orden JOIN Usuarios u ON u.Id = v.UsuarioId
ORDER BY v.Orden, p.DiasAtras;
SELECT r.Seccion, x.Nombre, r.Precio FROM @Prendas r JOIN Productos x ON x.Id = r.ProductoId;
PRINT 'Ventas de ejemplo de las metas creadas.';
GO

/* ---------------------------------------------------------------- Para borrar estos datos de ejemplo
EXEC sp_set_session_context N'EmpresaId', 1003;   -- la misma empresa de arriba
DELETE l FROM VentasProductos l JOIN Ventas v ON v.Id = l.VentaId WHERE v.Observacion = N'EJ- meta de ejemplo';
DELETE FROM Ventas WHERE Observacion = N'EJ- meta de ejemplo';
-- Las metas se quedan: se cambian o se quitan en Punto de venta › Meta de vendedores.
*/
