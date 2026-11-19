/* =============================================================================
   Alimia · Proveedores de ejemplo
   Deja cada insumo activo con al menos dos proveedores, para poder probar «Pedir».
   Se puede volver a ejecutar: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

-- Proveedores nuevos (los dos que ya existían se conservan)
MERGE Proveedores AS destino
USING (VALUES
    ('901112233-4', N'Avícola La Granja',       N'Jorge Ramírez',  '3205551821', 'ventas@avicolalagranja.example',  N'Km 4 vía Funza'),
    ('901223344-5', N'Café Sierra Nevada',      N'Lucía Herrera',  '3015554490', 'pedidos@cafesierra.example',       N'Cra 12 # 45-20'),
    ('901334455-6', N'Mayorista El Surtidor',   N'Camilo Torres',  '3115557733', 'surtidor@mayorista.example',       N'Central de Abastos, bodega 18')
) AS origen (Nit, Nombre, NombreContacto, Telefono, CorreoElectronico, Direccion)
ON destino.Nit = origen.Nit
WHEN NOT MATCHED THEN
    INSERT (Nit, Nombre, NombreContacto, Telefono, CorreoElectronico, Direccion)
    VALUES (origen.Nit, origen.Nombre, origen.NombreContacto, origen.Telefono, origen.CorreoElectronico, origen.Direccion);
GO

-- Qué proveedor surte cada insumo
;WITH Relaciones (Producto, Proveedor) AS (
    SELECT * FROM (VALUES
        (N'Café de especialidad 250 g', N'Café Sierra Nevada'),
        (N'Café de especialidad 250 g', N'Mayorista El Surtidor'),
        (N'Harina de maíz',             N'Distribuidora Andina'),
        (N'Harina de maíz',             N'Mayorista El Surtidor'),
        (N'Sal refinada',               N'Distribuidora Andina'),
        (N'Sal refinada',               N'Mayorista El Surtidor'),
        (N'Aceite vegetal',             N'Distribuidora Andina'),
        (N'Aceite vegetal',             N'Mayorista El Surtidor'),
        (N'Queso campesino',            N'Lácteos del Valle'),
        (N'Queso campesino',            N'Distribuidora Andina'),
        (N'Pollo',                      N'Avícola La Granja'),
        (N'Pollo',                      N'Mayorista El Surtidor')
    ) v (Producto, Proveedor)
)
-- Cada proveedor lo vende en la unidad de medida del insumo, al costo de hoy (se cambia en el formulario del insumo).
INSERT INTO ProductosProveedores (ProductoId, ProveedorId, UnidadCompraId, FactorCompra, PrecioCompra)
SELECT p.Id, pv.Id, p.UnidadMedidaId, 1, p.PrecioCompra
FROM Relaciones r
JOIN Productos p ON p.Nombre = r.Producto
JOIN Proveedores pv ON pv.Nombre = r.Proveedor
WHERE NOT EXISTS (SELECT 1 FROM ProductosProveedores pp WHERE pp.ProductoId = p.Id AND pp.ProveedorId = pv.Id);

PRINT CONCAT('Relaciones insumo-proveedor nuevas: ', @@ROWCOUNT);
GO

-- Insumos activos que sigan sin proveedor (debería quedar vacío)
SELECT p.Nombre AS [Insumo sin proveedor]
FROM Productos p
WHERE p.Activo = 1 AND NOT EXISTS (SELECT 1 FROM ProductosProveedores pp WHERE pp.ProductoId = p.Id);
GO
