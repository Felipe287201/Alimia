/* =============================================================================
   Alimia · Datos de ejemplo: Resumen del Punto de venta (gráficas)
   Para ver con datos las gráficas del Resumen (ventas de los últimos días, quién vende más y lo más vendido):
   - 4 vendedores ficticios (cédulas 10000002xx, «No entra», perfil Consulta): no pueden iniciar sesión.
   - 8 prendas de ejemplo con precio, en Venta local y Venta promoción, con sus unidades de entrada.
     Llevan la descripción «EJ- resumen de ejemplo».
   - Ventas de los últimos 30 días (hoy incluido, sin pasar de ahora): unos vendedores y unas prendas venden más que
     otros, para que las gráficas muestren quién va ganando. Llevan la observación «EJ- resumen de ejemplo».
     Solo son ventas: no bajan las existencias ni entran a la caja.
   Escoger la empresa en @EmpresaId. BORRARLO ANTES DE ENTREGAR AL CLIENTE (al final está cómo).
   Va después de secciones_prendas.sql. Se puede volver a ejecutar: las personas y prendas que ya están se dejan, y las
   ventas de ejemplo se borran y se vuelven a crear contando desde hoy.
   ============================================================================= */
USE Alimia;
GO

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @EmpresaId INT = 2;
EXEC sp_set_session_context N'EmpresaId', @EmpresaId;

DECLARE @Marca NVARCHAR(30) = N'EJ- resumen de ejemplo';
DECLARE @Dias INT = 30;

-- Vendedores y cuántas ventas hace cada uno en un día (unos venden más que otros).
DECLARE @Vendedores TABLE (Cedula VARCHAR(20), Nombres NVARCHAR(80), Apellidos NVARCHAR(80), VentasDia INT);
INSERT INTO @Vendedores VALUES
    ('1000000201', N'Laura',   N'Gómez',    6),
    ('1000000202', N'Daniel',  N'Ríos',     4),
    ('1000000203', N'Camila',  N'Herrera',  3),
    ('1000000204', N'Mateo',   N'Salazar',  2);

-- Prendas y su peso: la de peso 5 sale 5 veces más que la de peso 1.
DECLARE @Prendas TABLE (Fila INT, Nombre NVARCHAR(150), Talla NVARCHAR(20), Color NVARCHAR(30), Categoria NVARCHAR(60),
                        Seccion NVARCHAR(12), Costo DECIMAL(12,2), Precio DECIMAL(12,2), Unidades DECIMAL(12,2), Peso INT);
INSERT INTO @Prendas VALUES
    (1, N'Camiseta básica',  N'M',  N'Negro',  N'Camisas',  N'Ventas',      18000,  35000, 60, 5),
    (2, N'Camiseta básica',  N'S',  N'Blanco', N'Camisas',  N'Ventas',      18000,  35000, 40, 3),
    (3, N'Camisa de lino',   N'L',  NULL,      N'Camisas',  N'Ventas',      45000,  89000, 20, 2),
    (4, N'Jean clásico',     N'32', NULL,      N'pantalón', N'Ventas',      55000, 110000, 25, 4),
    (5, N'Jogger',           N'M',  N'Gris',   N'pantalón', N'Promociones', 30000,  59000, 30, 3),
    (6, N'Saco de lana',     N'M',  NULL,      N'sacos',    N'Ventas',      60000, 120000, 12, 1),
    (7, N'Buso con capota',  N'L',  N'Negro',  N'sacos',    N'Promociones', 40000,  75000, 18, 2),
    (8, N'Medias tobilleras',NULL,  NULL,      N'Camisas',  N'Promociones',  3000,   8000, 80, 4);

IF EXISTS (SELECT 1 FROM @Prendas p WHERE NOT EXISTS (SELECT 1 FROM Categorias c WHERE c.Nombre = p.Categoria))
    THROW 50001, 'Faltan categorías de las prendas de ejemplo en la empresa: revisa @EmpresaId o la columna Categoria.', 1;
DECLARE @Usuario INT = (SELECT TOP 1 u.Id FROM Usuarios u JOIN Roles r ON r.Id = u.RolId WHERE u.Ingreso = 'Cedula'
                        ORDER BY r.NivelAcceso DESC, u.Id);
IF @Usuario IS NULL THROW 50002, 'La empresa no tiene usuarios: revisa @EmpresaId.', 1;
DECLARE @Rol INT = (SELECT Id FROM Roles WHERE NivelAcceso = 10);
DECLARE @Unidad INT = (SELECT Id FROM UnidadesMedida WHERE Nombre = N'Unidad');

BEGIN TRANSACTION;

-- Vendedores que no entran a Alimia (sin clave válida).
INSERT INTO Usuarios (Cedula, Nombres, Apellidos, RolId, ClaveHash, FechaIngreso, Ingreso, DebeCambiarClave)
SELECT v.Cedula, v.Nombres, v.Apellidos, @Rol, N'!sin-acceso', CAST(GETDATE() AS DATE), 'Ninguno', 0
FROM @Vendedores v
WHERE NOT EXISTS (SELECT 1 FROM Usuarios u WHERE u.Cedula = v.Cedula);

-- Prendas de ejemplo, con códigos EAN-13 internos (prefijo 20) seguidos al mayor de la empresa, como Ean13.Siguiente.
DECLARE @Mayor BIGINT = COALESCE((SELECT MAX(CAST(SUBSTRING(CodigoBarras, 3, 10) AS BIGINT)) FROM Productos
                                  WHERE CodigoBarras LIKE '20%' AND LEN(CodigoBarras) = 13), 0);
DECLARE @Nuevas TABLE (Id INT, Cantidad DECIMAL(12,2), Costo DECIMAL(12,2));

WITH Faltan AS (
    SELECT p.*, Orden = ROW_NUMBER() OVER (ORDER BY p.Fila)
    FROM @Prendas p
    WHERE NOT EXISTS (SELECT 1 FROM Productos x WHERE x.Descripcion = @Marca AND x.Nombre = p.Nombre
                      AND ISNULL(x.Talla, N'') = ISNULL(p.Talla, N'') AND ISNULL(x.Color, N'') = ISNULL(p.Color, N''))),
Doces AS (
    SELECT f.*, Doce = '20' + RIGHT(REPLICATE('0', 10) + CAST(@Mayor + f.Orden AS VARCHAR(10)), 10) FROM Faltan f),
-- Dígito de control: pesos 1 y 3 alternados desde la izquierda; completa la suma a la decena.
Control AS (
    SELECT d.Orden, Digito = (10 - SUM(CAST(SUBSTRING(d.Doce, n.i, 1) AS INT) * CASE WHEN n.i % 2 = 1 THEN 1 ELSE 3 END) % 10) % 10
    FROM Doces d CROSS JOIN (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12)) n(i)
    GROUP BY d.Orden)
INSERT INTO Productos (Codigo, CodigoBarras, Nombre, Descripcion, CategoriaId, UnidadMedidaId, PrecioCompra, PrecioVenta,
                       StockActual, StockMinimo, Talla, Color, Seccion, Activo, FechaCreacion)
OUTPUT inserted.Id, inserted.StockActual, inserted.PrecioCompra INTO @Nuevas
SELECT d.Doce + CAST(k.Digito AS VARCHAR(1)), d.Doce + CAST(k.Digito AS VARCHAR(1)), d.Nombre, @Marca, c.Id, @Unidad,
       d.Costo, d.Precio, d.Unidades, 0, d.Talla, d.Color, d.Seccion, 1, SYSDATETIME()
FROM Doces d JOIN Control k ON k.Orden = d.Orden JOIN Categorias c ON c.Nombre = d.Categoria;

-- Lo que llegó de cada prenda nueva, como existencia inicial.
INSERT INTO MovimientosInventario (ProductoId, Tipo, Cantidad, FechaMovimiento, UsuarioRegistroId, Motivo, CostoUnitario)
SELECT Id, 'Entrada', Cantidad, SYSDATETIME(), @Usuario, 'Inicial', Costo FROM @Nuevas WHERE Cantidad > 0;

-- Las ventas de antes se borran para que queden solo las de estos días.
DELETE l FROM VentasProductos l JOIN Ventas v ON v.Id = l.VentaId WHERE v.Observacion = @Marca;
DELETE FROM Ventas WHERE Observacion = @Marca;

-- Cada venta: un vendedor, un día (0 = hoy), una hora entre las 9 y las 19 (hoy, sin pasar de ahora), una prenda
-- escogida según su peso y de 1 a 3 unidades. Los números salen de un MD5: se reparten parejo y salen iguales cada vez.
DECLARE @Ventas TABLE (Fila INT PRIMARY KEY, UsuarioId INT, Fecha DATETIME2, ProductoId INT, Cantidad INT, Precio DECIMAL(12,2),
                       Costo DECIMAL(14,4), Seccion NVARCHAR(12), FormaPago VARCHAR(20));
WITH Numeros AS (SELECT TOP (@Dias * 10) n = ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 FROM sys.all_objects),
Pesos AS (
    SELECT x.Id, x.PrecioVenta, x.PrecioCompra, x.Seccion,
           Desde = SUM(p.Peso) OVER (ORDER BY p.Fila) - p.Peso, Hasta = SUM(p.Peso) OVER (ORDER BY p.Fila),
           Total = SUM(p.Peso) OVER ()
    FROM @Prendas p JOIN Productos x ON x.Descripcion = @Marca AND x.Nombre = p.Nombre
         AND ISNULL(x.Talla, N'') = ISNULL(p.Talla, N'') AND ISNULL(x.Color, N'') = ISNULL(p.Color, N'')),
Base AS (
    SELECT u.Id AS UsuarioId, d.n AS DiasAtras, k.n AS Numero,
           Semilla = CAST(SUBSTRING(HASHBYTES('MD5', CONCAT(u.Id, '-', d.n, '-', k.n)), 1, 6) AS BIGINT)
    FROM @Vendedores v JOIN Usuarios u ON u.Cedula = v.Cedula
    JOIN Numeros d ON d.n < @Dias
    -- Un día sí y otro no, cada vendedor hace una venta de más (para que la gráfica de días no sea plana).
    JOIN Numeros k ON k.n < v.VentasDia + (d.n % 2))
INSERT INTO @Ventas
SELECT ROW_NUMBER() OVER (ORDER BY b.DiasAtras DESC, b.UsuarioId, b.Numero), b.UsuarioId,
       (SELECT MIN(f) FROM (VALUES (DATEADD(MINUTE, 540 + b.Semilla % 600, CAST(DATEADD(DAY, -b.DiasAtras, CAST(GETDATE() AS DATE)) AS DATETIME2))),
                                   (SYSDATETIME())) h(f)),
       p.Id, 1 + b.Semilla % 3, p.PrecioVenta, p.PrecioCompra, p.Seccion,
       CASE b.Semilla % 4 WHEN 0 THEN 'Transferencia' WHEN 1 THEN 'Tarjeta' ELSE 'Efectivo' END
FROM Base b
JOIN Pesos p ON (b.Semilla / 7) % p.Total >= p.Desde AND (b.Semilla / 7) % p.Total < p.Hasta;

-- Se guardan de una con MERGE para saber el Id de cada venta y ponerle su prenda.
DECLARE @Ids TABLE (Fila INT, VentaId INT);
MERGE Ventas AS destino
USING @Ventas AS origen ON 1 = 0
WHEN NOT MATCHED THEN
    INSERT (FormaPago, Total, Descuento, SaldoCambio, Observacion, FechaVenta, UsuarioVendedorId, Anulada)
    VALUES (origen.FormaPago, origen.Cantidad * origen.Precio, 0, 0, @Marca, origen.Fecha, origen.UsuarioId, 0)
OUTPUT origen.Fila, inserted.Id INTO @Ids;

INSERT INTO VentasProductos (VentaId, ProductoId, Cantidad, PrecioUnitario, CostoUnitario, CantidadDevuelta, Seccion)
SELECT i.VentaId, v.ProductoId, v.Cantidad, v.Precio, v.Costo, 0, v.Seccion
FROM @Ventas v JOIN @Ids i ON i.Fila = v.Fila;

COMMIT;

-- Lo que quedó, para comparar con las gráficas: lo de hoy por vendedor y por prenda.
SELECT u.Nombres, u.Apellidos, Ventas = COUNT(*), Total = SUM(v.Total)
FROM Ventas v JOIN Usuarios u ON u.Id = v.UsuarioVendedorId
WHERE v.Observacion = @Marca AND v.FechaVenta >= CAST(GETDATE() AS DATE)
GROUP BY u.Nombres, u.Apellidos ORDER BY Total DESC;
SELECT p.Nombre, p.Talla, p.Color, Unidades = SUM(l.Cantidad)
FROM VentasProductos l JOIN Ventas v ON v.Id = l.VentaId JOIN Productos p ON p.Id = l.ProductoId
WHERE v.Observacion = @Marca AND v.FechaVenta >= CAST(GETDATE() AS DATE)
GROUP BY p.Nombre, p.Talla, p.Color ORDER BY Unidades DESC;
PRINT 'Datos de ejemplo del Resumen creados.';
GO

/* ---------------------------------------------------------------- Para borrar estos datos de ejemplo
EXEC sp_set_session_context N'EmpresaId', 2;   -- la misma empresa de arriba
DELETE l FROM VentasProductos l JOIN Ventas v ON v.Id = l.VentaId WHERE v.Observacion = N'EJ- resumen de ejemplo';
DELETE FROM Ventas WHERE Observacion = N'EJ- resumen de ejemplo';
DELETE m FROM MovimientosInventario m JOIN Productos p ON p.Id = m.ProductoId WHERE p.Descripcion = N'EJ- resumen de ejemplo';
DELETE FROM Productos WHERE Descripcion = N'EJ- resumen de ejemplo';
DELETE FROM Usuarios WHERE Cedula IN ('1000000201', '1000000202', '1000000203', '1000000204') AND Ingreso = 'Ninguno';
*/
