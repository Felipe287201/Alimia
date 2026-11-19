/* =============================================================================
   Alimia · Categorías iniciales de Caja
   - Las de la planilla de contabilidad de la empresa (hoja «Listas»), con su área y si son costo o gasto. Después se
     cambian en Caja › Categorías.
   - No van las de ventas (entran solas a Caja) ni «Materia prima» (se compra con pedidos y su costo ya entra por receta
     en Resultados: anotarla aquí la contaría dos veces).
   Va después de caja.sql. Se puede volver a ejecutar sin riesgo: solo crea las que no existen (por nombre).
   ============================================================================= */
USE Alimia;
GO

INSERT INTO dbo.CategoriasCaja (Nombre, Area, Clasificacion)
SELECT n.Nombre, n.Area, n.Clasificacion
FROM (VALUES
    (N'Mano de obra operativa asador',               'Produccion',     'Costo'),
    (N'Mano de obra operativa moldeador',            'Produccion',     'Costo'),
    (N'Mano de obra operativa molendero',            'Produccion',     'Costo'),
    (N'Liquidaciones y prestaciones de mano de obra', 'Produccion',    'Costo'),
    (N'Servicios públicos',                          'Produccion',     'Costo'),
    (N'Arriendo',                                    'Produccion',     'Costo'),
    (N'Utensilios de aseo',                          'Produccion',     'Gasto'),
    (N'Mantenimiento producción',                    'Produccion',     'Gasto'),
    (N'Compra de equipos',                           'Produccion',     'Gasto'),
    (N'Mano de obra distribución',                   'Distribucion',   'Gasto'),
    (N'Mano de obra ventas (impulsaciones)',         'Distribucion',   'Gasto'),
    (N'Mantenimiento camioneta',                     'Distribucion',   'Gasto'),
    (N'Papelería',                                   'Administracion', 'Gasto'),
    (N'Nómina administrativa',                       'Administracion', 'Gasto'),
    (N'Software administrativo',                     'Administracion', 'Gasto'),
    (N'Publicidad y marketing',                      'Ventas',         'Gasto')
) AS n (Nombre, Area, Clasificacion)
WHERE NOT EXISTS (SELECT 1 FROM dbo.CategoriasCaja c WHERE c.Nombre = n.Nombre);
GO
