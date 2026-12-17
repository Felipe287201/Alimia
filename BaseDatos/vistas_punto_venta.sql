/* =============================================================================
   Alimia · Vistas del Punto de venta por empresa
   El Desarrollador marca en Administración › Empresas qué vistas (Entrada, Caja, Ventas del día…) tiene cada empresa,
   también con Sistema POS. Se guardan en EmpresasModulos como «puntoventa/<vista>» (Models/VistasPuntoVenta.cs).
   La primera vez, cada empresa con Punto de venta queda con todas (lo que ya veía). Las que ya tienen alguna no se tocan
   («Vender» siempre va), así que no vuelve a encender lo que se apagó.
   Va después de eliminar_ventas.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO

INSERT INTO dbo.EmpresasModulos (EmpresaId, Modulo)
SELECT m.EmpresaId, v.Modulo
FROM dbo.EmpresasModulos m
CROSS JOIN (VALUES ('puntoventa/vender'), ('puntoventa/entrada'), ('puntoventa/consultar'), ('puntoventa/caja'),
                   ('puntoventa/ventas-dia'), ('puntoventa/inventario'), ('puntoventa/resumen'), ('puntoventa/metas'),
                   ('puntoventa/ventas-vendedor')) AS v (Modulo)
WHERE m.Modulo = 'puntoventa'
  AND NOT EXISTS (SELECT 1 FROM dbo.EmpresasModulos x WHERE x.EmpresaId = m.EmpresaId AND x.Modulo LIKE 'puntoventa/%');
GO
