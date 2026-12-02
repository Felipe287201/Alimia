/* =============================================================================
   Alimia · Datos de ejemplo: colores de las blusas (Punto de venta › Consultar)
   Para ver en Consultar el círculo de cada color con cuántas hay:
   - Pone Blanco, Negro, Rosado y Vino en la lista de colores de la tienda, si faltan (se quedan al borrar el ejemplo:
     se eliminan en Entrada › Colores).
   - Cada blusa activa de la empresa sin color toma el primer color de su lista (con las unidades que ya tiene).
   - Los demás colores se crean como prendas nuevas (mismo nombre, talla, categoría y precios, con su propio código de
     barras y sus unidades de ejemplo). Llevan la descripción «EJ- color de ejemplo».
   Escoger la empresa en @EmpresaId. BORRARLO ANTES DE ENTREGAR AL CLIENTE (al final está cómo).
   Va después de colores_prendas.sql. Se puede volver a ejecutar: si ya hay colores de ejemplo no hace nada.
   ============================================================================= */
USE Alimia;
GO

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @EmpresaId INT = 1003;
EXEC sp_set_session_context N'EmpresaId', @EmpresaId;

DECLARE @Marca NVARCHAR(30) = N'EJ- color de ejemplo';

IF EXISTS (SELECT 1 FROM Productos WHERE Descripcion = @Marca)
BEGIN
    PRINT 'Ya hay colores de ejemplo: no se agrega nada.';
    RETURN;
END

-- Colores de ejemplo por blusa: el primero queda en la que ya existe; los demás son prendas nuevas con esas unidades.
DECLARE @Colores TABLE (Nombre NVARCHAR(150), Orden INT, Color NVARCHAR(30), Cantidad DECIMAL(12,2));
INSERT INTO @Colores VALUES
    (N'blusa alicia', 1, N'Blanco', NULL), (N'blusa alicia', 2, N'Negro', 4), (N'blusa alicia', 3, N'Rosado', 7),
    (N'blusa encaje', 1, N'Negro', NULL), (N'blusa encaje', 2, N'Blanco', 5), (N'blusa encaje', 3, N'Vino', 3);

DECLARE @Usuario INT = (SELECT TOP 1 u.Id FROM Usuarios u JOIN Roles r ON r.Id = u.RolId ORDER BY r.NivelAcceso DESC, u.Id);
IF @Usuario IS NULL THROW 50001, 'La empresa no tiene usuarios: revisa @EmpresaId.', 1;

BEGIN TRANSACTION;

-- Los colores de ejemplo en la lista de la tienda (Entrada › Colores), si aún no están.
INSERT INTO ColoresPrenda (Nombre, Tono)
SELECT t.Nombre, t.Tono
FROM (VALUES (N'Blanco', '#ffffff'), (N'Negro', '#111111'), (N'Rosado', '#f4a6c0'), (N'Vino', '#7b1e32')) t(Nombre, Tono)
WHERE NOT EXISTS (SELECT 1 FROM ColoresPrenda c WHERE c.Nombre = t.Nombre);

-- La blusa que ya existe toma su primer color.
UPDATE p SET Color = c.Color, FechaModificacion = SYSDATETIME()
FROM Productos p JOIN @Colores c ON c.Nombre = p.Nombre AND c.Orden = 1
WHERE p.Activo = 1 AND p.Color IS NULL;

-- Los demás colores, con códigos EAN-13 internos (prefijo 20) seguidos al mayor de la empresa, como Ean13.Siguiente.
DECLARE @Mayor BIGINT = COALESCE((SELECT MAX(CAST(SUBSTRING(CodigoBarras, 3, 10) AS BIGINT)) FROM Productos
                                  WHERE CodigoBarras LIKE '20%' AND LEN(CodigoBarras) = 13), 0);
DECLARE @Nuevas TABLE (Id INT, Cantidad DECIMAL(12,2), Costo DECIMAL(12,2));

WITH Nuevas AS (
    SELECT p.Nombre, p.Talla, p.CategoriaId, p.UnidadMedidaId, p.PrecioCompra, p.PrecioVenta, c.Color, c.Cantidad,
           Fila = ROW_NUMBER() OVER (ORDER BY p.Nombre, c.Orden)
    FROM @Colores c JOIN Productos p ON p.Nombre = c.Nombre AND p.Color = (SELECT Color FROM @Colores WHERE Nombre = c.Nombre AND Orden = 1)
    WHERE c.Orden > 1 AND p.Activo = 1),
Doces AS (
    SELECT n.*, Doce = '20' + RIGHT(REPLICATE('0', 10) + CAST(@Mayor + n.Fila AS VARCHAR(10)), 10) FROM Nuevas n),
-- Dígito de control: pesos 1 y 3 alternados desde la izquierda; completa la suma a la decena.
Control AS (
    SELECT d.Fila, Digito = (10 - SUM(CAST(SUBSTRING(d.Doce, n.i, 1) AS INT) * CASE WHEN n.i % 2 = 1 THEN 1 ELSE 3 END) % 10) % 10
    FROM Doces d CROSS JOIN (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12)) n(i)
    GROUP BY d.Fila)
INSERT INTO Productos (Codigo, CodigoBarras, Nombre, Descripcion, CategoriaId, UnidadMedidaId, PrecioCompra, PrecioVenta,
                       StockActual, StockMinimo, Talla, Color, Activo, FechaCreacion)
OUTPUT inserted.Id, inserted.StockActual, inserted.PrecioCompra INTO @Nuevas
SELECT d.Doce + CAST(k.Digito AS VARCHAR(1)), d.Doce + CAST(k.Digito AS VARCHAR(1)), d.Nombre, @Marca, d.CategoriaId,
       d.UnidadMedidaId, d.PrecioCompra, d.PrecioVenta, d.Cantidad, 0, d.Talla, d.Color, 1, SYSDATETIME()
FROM Doces d JOIN Control k ON k.Fila = d.Fila;

-- Lo que llegó de cada color nuevo, como existencia inicial.
INSERT INTO MovimientosInventario (ProductoId, Tipo, Cantidad, FechaMovimiento, UsuarioRegistroId, Motivo, CostoUnitario)
SELECT Id, 'Entrada', Cantidad, SYSDATETIME(), @Usuario, 'Inicial', Costo FROM @Nuevas WHERE Cantidad > 0;

COMMIT;
PRINT 'Colores de ejemplo puestos en las blusas.';
GO

/* ---------------------------------------------------------------- Para borrar estos datos de ejemplo
EXEC sp_set_session_context N'EmpresaId', 1003;   -- la misma empresa de arriba
DELETE m FROM MovimientosInventario m JOIN Productos p ON p.Id = m.ProductoId WHERE p.Descripcion = N'EJ- color de ejemplo';
DELETE FROM Productos WHERE Descripcion = N'EJ- color de ejemplo';
UPDATE Productos SET Color = NULL WHERE (Nombre = N'blusa alicia' AND Color = N'Blanco') OR (Nombre = N'blusa encaje' AND Color = N'Negro');
*/
