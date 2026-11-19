/* =============================================================================
   Alimia · Permiso de compras directas por persona
   Quien tiene «Puede registrar compras» anota en Registro lo que compró sin pedido (ej.: un tomate que faltó en el
   restaurante) y cuánto pagó. Lo marca el administrador al crear o editar el usuario. Administrador y Desarrollador
   siempre pueden. Recibir un pedido no necesita este permiso.
   Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

IF COL_LENGTH('dbo.Usuarios', 'PuedeComprar') IS NULL
    ALTER TABLE dbo.Usuarios ADD PuedeComprar BIT NOT NULL CONSTRAINT DF_Usuarios_PuedeComprar DEFAULT 0;
GO
