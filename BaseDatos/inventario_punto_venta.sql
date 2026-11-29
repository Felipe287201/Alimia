/* =============================================================================
   Alimia · Permiso de ver el inventario del Punto de venta por persona
   Quien tiene «Puede ver el inventario» abre la pestaña Inventario del Punto de venta (costos, existencias, valor en
   tienda, categorías y etiquetas en lote). Lo marca el administrador al crear o editar el usuario. Administrador y
   Desarrollador siempre pueden. Vender, dar entrada y consultar una prenda no lo necesitan.
   Va después de doble_factor_usuario.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

IF COL_LENGTH('dbo.Usuarios', 'PuedeVerInventario') IS NULL
    ALTER TABLE dbo.Usuarios ADD PuedeVerInventario BIT NOT NULL CONSTRAINT DF_Usuarios_PuedeVerInventario DEFAULT 0;
GO
