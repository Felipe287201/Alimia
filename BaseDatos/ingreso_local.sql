/* =============================================================================
   Alimia · Cómo entra cada usuario (Usuarios.Ingreso)
   - Cedula:      una persona que entra con su cédula y su contraseña (como hasta ahora).
   - CodigoLocal: la cuenta de un local del Punto de venta, que usan los empleados cuando no está el administrador.
                  Entra con el código del local (va en la columna Cedula: es único en todo Alimia, igual que la cédula).
   - Ninguno:     solo queda registrado (sale en «¿Quién vendió?»); no entra a Alimia.
   Va después de inventario_punto_venta.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH('dbo.Usuarios', 'Ingreso') IS NULL
    ALTER TABLE dbo.Usuarios ADD Ingreso VARCHAR(12) NOT NULL CONSTRAINT DF_Usuarios_Ingreso DEFAULT 'Cedula';
GO

IF OBJECT_ID('dbo.CK_Usuarios_Ingreso') IS NULL
    ALTER TABLE dbo.Usuarios ADD CONSTRAINT CK_Usuarios_Ingreso CHECK (Ingreso IN ('Cedula', 'CodigoLocal', 'Ninguno'));
GO
