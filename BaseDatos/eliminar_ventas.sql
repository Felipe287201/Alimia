/* =============================================================================
   Alimia · Permiso de eliminar ventas del Punto de venta por empresa
   Con «Puede eliminar ventas», el administrador de la empresa ve la papelera en Punto de venta › Ventas del día (la venta
   queda anulada: las prendas vuelven al inventario y la plata sale de la caja). Lo marca el Desarrollador al crear o
   editar la empresa; viene apagado. El Desarrollador siempre puede.
   Va después de cierres_caja.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

IF COL_LENGTH('dbo.Empresas', 'PermiteEliminarVentas') IS NULL
    ALTER TABLE dbo.Empresas ADD PermiteEliminarVentas BIT NOT NULL CONSTRAINT DF_Empresas_PermiteEliminarVentas DEFAULT 0;
GO
