/* =============================================================================
   Alimia · Datos de ejemplo: fábrica de arepas (basado en la planilla de contabilidad)
   Para ver el proceso con datos: insumos con su costo y existencias, proveedores que los venden por bulto, bloque,
   caja o paca, y referencias con su receta (lote que rinde 100 paquetes).
   Todo lo de ejemplo lleva código o NIT que empieza por «EJ-». BORRARLO ANTES DE ENTREGAR AL CLIENTE
   (al final está cómo). Va después de referencias_recetas.sql. Se puede volver a ejecutar: no duplica nada.
   ============================================================================= */
USE Alimia;
GO

SET NOCOUNT ON;

DECLARE @Usuario INT = (SELECT TOP 1 u.Id FROM Usuarios u JOIN Roles r ON r.Id = u.RolId ORDER BY r.NivelAcceso DESC, u.Id);
DECLARE @kg INT = (SELECT Id FROM UnidadesMedida WHERE Abreviatura = 'kg');
DECLARE @und INT = (SELECT Id FROM UnidadesMedida WHERE Abreviatura = 'und');

IF @Usuario IS NULL OR @kg IS NULL OR @und IS NULL
    THROW 50001, 'Faltan usuarios o las unidades kg y und: ejecuta antes los scripts del modelo.', 1;

/* ---------------------------------------------------------------- Categorías */
INSERT INTO Categorias (Nombre)
SELECT v.Nombre FROM (VALUES (N'Granos y harinas'), (N'Lácteos'), (N'Condimentos'), (N'Empaques')) v(Nombre)
WHERE NOT EXISTS (SELECT 1 FROM Categorias c WHERE c.Nombre = v.Nombre);

/* ---------------------------------------------------------------- Proveedores */
INSERT INTO Proveedores (Nit, Nombre, NombreContacto, Telefono)
SELECT v.Nit, v.Nombre, v.Contacto, v.Telefono
FROM (VALUES
    ('EJ-900100001', N'Agroindustria del Maíz (ejemplo)', N'Rigoberto Díaz', '3001000001'),
    ('EJ-900100002', N'Lácteos del Valle (ejemplo)',      N'Luis Pardo',     '3001000002'),
    ('EJ-900100003', N'Mayorista Central (ejemplo)',      N'Carmen Ruiz',    '3001000003'),
    ('EJ-900100004', N'Químicos Industriales (ejemplo)',  N'Mauricio León',  '3001000004'),
    ('EJ-900100005', N'Empaques y Bolsas (ejemplo)',      N'Sandra Mora',    '3001000005')
) v(Nit, Nombre, Contacto, Telefono)
WHERE NOT EXISTS (SELECT 1 FROM Proveedores p WHERE p.Nit = v.Nit);

/* ---------------------------------------------------------------- Insumos (costo por unidad de medida, como en la planilla) */
INSERT INTO Productos (Codigo, Nombre, CategoriaId, UnidadMedidaId, PrecioCompra, StockActual, StockMinimo, Ubicacion)
SELECT v.Codigo, v.Nombre, c.Id, CASE v.Unidad WHEN 'kg' THEN @kg ELSE @und END, v.Costo, v.Existencias, v.Minimo, v.Ubicacion
FROM (VALUES
    ('EJ-MAIZ',    N'Maíz blanco',                N'Granos y harinas', 'kg',  2000.00, 300.00, 100.00, N'Bodega 1'),
    ('EJ-ALMIDON', N'Almidón de yuca',            N'Granos y harinas', 'kg',  8180.00,  40.00,  20.00, N'Bodega 1'),
    ('EJ-QCAMP',   N'Queso campesino',            N'Lácteos',          'kg', 20000.00,  12.00,   8.00, N'Cuarto frío'),
    ('EJ-QDOBLE',  N'Queso doble crema',          N'Lácteos',          'kg', 17200.00,  10.00,   5.00, N'Cuarto frío'),
    ('EJ-MANTEQ',  N'Mantequilla',                N'Lácteos',          'kg', 14000.00,   6.00,   3.00, N'Cuarto frío'),
    ('EJ-AZUCAR',  N'Azúcar',                     N'Condimentos',      'kg',  4200.00,  45.00,  25.00, N'Bodega 1'),
    ('EJ-SAL',     N'Sal',                        N'Condimentos',      'kg',  1100.00,  15.00,   5.00, N'Bodega 1'),
    ('EJ-QUIMICO', N'Químico para masa',          N'Condimentos',      'kg', 38000.00,   4.00,   2.00, N'Bodega 1'),
    ('EJ-BOLSA5',  N'Bolsa para 5 arepas',        N'Empaques',         'und',  250.00, 900.00, 500.00, N'Empaque'),
    ('EJ-BOLSA10', N'Bolsa para 10 arepas',       N'Empaques',         'und',  350.00, 400.00, 300.00, N'Empaque')
) v(Codigo, Nombre, Categoria, Unidad, Costo, Existencias, Minimo, Ubicacion)
JOIN Categorias c ON c.Nombre = v.Categoria
WHERE NOT EXISTS (SELECT 1 FROM Productos p WHERE p.Codigo = v.Codigo);

-- Lo que ya hay en bodega entra como «Existencia inicial», igual que al crear un insumo en la app.
INSERT INTO MovimientosInventario (ProductoId, Tipo, Motivo, Cantidad, CostoUnitario, UsuarioRegistroId)
SELECT p.Id, 'Entrada', 'Inicial', p.StockActual, p.PrecioCompra, @Usuario
FROM Productos p
WHERE p.Codigo LIKE 'EJ-%' AND p.StockActual > 0
  AND NOT EXISTS (SELECT 1 FROM MovimientosInventario m WHERE m.ProductoId = p.Id);

/* ---------------------------------------------------------------- Quién vende cada insumo, cómo y a qué precio */
INSERT INTO ProductosProveedores (ProductoId, ProveedorId, UnidadCompraId, FactorCompra, PrecioCompra)
SELECT p.Id, pv.Id, u.Id, v.Trae, v.Precio
FROM (VALUES
    ('EJ-MAIZ',    'EJ-900100001', 'bulto',  50,   100000),   -- bulto de 50 kg a $100.000
    ('EJ-MAIZ',    'EJ-900100003', 'kg',      1,     2300),   -- otro proveedor, por kg
    ('EJ-ALMIDON', 'EJ-900100004', 'bulto',  25,   204500),
    ('EJ-QCAMP',   'EJ-900100002', 'kg',      1,    20000),
    ('EJ-QDOBLE',  'EJ-900100002', 'bloque', 2.5,   43000),   -- 1 bloque son 2,5 kg
    ('EJ-MANTEQ',  'EJ-900100002', 'caja',    5,    70000),
    ('EJ-AZUCAR',  'EJ-900100003', 'bulto',  50,   210000),
    ('EJ-SAL',     'EJ-900100003', 'kg',      1,     1100),
    ('EJ-QUIMICO', 'EJ-900100004', 'bulto',  25,   950000),
    ('EJ-BOLSA5',  'EJ-900100005', 'paca',  100,    25000),
    ('EJ-BOLSA10', 'EJ-900100005', 'paca',  100,    35000)
) v(Insumo, Nit, Unidad, Trae, Precio)
JOIN Productos p ON p.Codigo = v.Insumo
JOIN Proveedores pv ON pv.Nit = v.Nit
JOIN UnidadesMedida u ON u.Abreviatura = v.Unidad
WHERE NOT EXISTS (SELECT 1 FROM ProductosProveedores pp WHERE pp.ProductoId = p.Id AND pp.ProveedorId = pv.Id);

/* ---------------------------------------------------------------- Referencias (precio de venta y peso de la planilla) */
INSERT INTO Referencias (Codigo, Nombre, Descripcion, PrecioVenta, PesoGramos, Rendimiento)
SELECT v.Codigo, v.Nombre, v.Descripcion, v.Precio, v.Peso, 100
FROM (VALUES
    ('EJ-ANT5',  N'Arepa antioqueña x 5',      N'Paquete de 5 arepas delgadas.',          2000, 725),
    ('EJ-X10',   N'Arepa x 10',                N'Paquete de 10 arepas.',                   4800, 1800),
    ('EJ-RQ5',   N'Arepa rellena de queso x 5', N'5 arepas rellenas de queso doble crema.', 6000, 750),
    ('EJ-QMB',   N'Arepa de queso molido x 5', N'Masa con queso campesino molido.',        3500, 675),
    ('EJ-OBLEA', N'Oblea pequeña x 5',         N'Arepa dulce delgada.',                    2000, 590)
) v(Codigo, Nombre, Descripcion, Precio, Peso)
WHERE NOT EXISTS (SELECT 1 FROM Referencias r WHERE r.Codigo = v.Codigo);

-- Receta de un lote que rinde 100 paquetes, en la unidad de medida de cada insumo.
INSERT INTO RecetasInsumos (ReferenciaId, ProductoId, Cantidad)
SELECT r.Id, p.Id, v.Cantidad
FROM (VALUES
    ('EJ-ANT5',  'EJ-MAIZ',     45.0), ('EJ-ANT5',  'EJ-SAL',     0.5), ('EJ-ANT5',  'EJ-BOLSA5',  100),
    ('EJ-X10',   'EJ-MAIZ',    110.0), ('EJ-X10',   'EJ-SAL',     1.2), ('EJ-X10',   'EJ-BOLSA10', 100),
    ('EJ-RQ5',   'EJ-MAIZ',     42.0), ('EJ-RQ5',   'EJ-QDOBLE', 6.25), ('EJ-RQ5',   'EJ-MANTEQ',  1.0),
    ('EJ-RQ5',   'EJ-SAL',      0.5),  ('EJ-RQ5',   'EJ-BOLSA5',  100),
    ('EJ-QMB',   'EJ-MAIZ',     38.0), ('EJ-QMB',   'EJ-QCAMP',   5.0), ('EJ-QMB',   'EJ-SAL',     0.5),
    ('EJ-QMB',   'EJ-BOLSA5',   100),
    ('EJ-OBLEA', 'EJ-MAIZ',     36.0), ('EJ-OBLEA', 'EJ-AZUCAR',  3.0), ('EJ-OBLEA', 'EJ-MANTEQ',  1.0),
    ('EJ-OBLEA', 'EJ-ALMIDON',  2.0),  ('EJ-OBLEA', 'EJ-QUIMICO', 0.2), ('EJ-OBLEA', 'EJ-BOLSA5',  100)
) v(Referencia, Insumo, Cantidad)
JOIN Referencias r ON r.Codigo = v.Referencia
JOIN Productos p ON p.Codigo = v.Insumo
WHERE NOT EXISTS (SELECT 1 FROM RecetasInsumos l WHERE l.ReferenciaId = r.Id AND l.ProductoId = p.Id);

-- Resumen: costo de hoy por paquete de cada referencia de ejemplo.
SELECT r.Nombre AS Referencia, r.PrecioVenta AS Precio,
       CAST(SUM(l.Cantidad * p.PrecioCompra) / r.Rendimiento AS DECIMAL(12, 0)) AS [Costo por paquete]
FROM Referencias r
JOIN RecetasInsumos l ON l.ReferenciaId = r.Id
JOIN Productos p ON p.Id = l.ProductoId
WHERE r.Codigo LIKE 'EJ-%'
GROUP BY r.Nombre, r.PrecioVenta, r.Rendimiento
ORDER BY r.Nombre;
GO

/* ---------------------------------------------------------------- Para borrar todos los datos de ejemplo
-- Antes, borra los de datos_ejemplo_ventas.sql y datos_ejemplo_clientes.sql (usan estas referencias).
DELETE l FROM RecetasInsumos l JOIN Referencias r ON r.Id = l.ReferenciaId WHERE r.Codigo LIKE 'EJ-%';
DELETE FROM Referencias WHERE Codigo LIKE 'EJ-%';
DELETE m FROM MovimientosInventario m JOIN Productos p ON p.Id = m.ProductoId WHERE p.Codigo LIKE 'EJ-%';
SET QUOTED_IDENTIFIER ON;   -- Caja tiene índices filtrados (SSMS ya lo trae así; sqlcmd no)
DELETE mc FROM MovimientosCaja mc JOIN Pedidos pe ON pe.Id = mc.PedidoId JOIN Productos p ON p.Id = pe.ProductoId WHERE p.Codigo LIKE 'EJ-%';
DELETE pe FROM Pedidos pe JOIN Productos p ON p.Id = pe.ProductoId WHERE p.Codigo LIKE 'EJ-%';
DELETE pp FROM ProductosProveedores pp JOIN Productos p ON p.Id = pp.ProductoId WHERE p.Codigo LIKE 'EJ-%';
DELETE i FROM ProductoImagenes i JOIN Productos p ON p.Id = i.ProductoId WHERE p.Codigo LIKE 'EJ-%';
DELETE FROM Productos WHERE Codigo LIKE 'EJ-%';
DELETE FROM Proveedores WHERE Nit LIKE 'EJ-%';
-- Las categorías Granos y harinas, Condimentos y Empaques se pueden dejar: sirven para los insumos reales.
*/
