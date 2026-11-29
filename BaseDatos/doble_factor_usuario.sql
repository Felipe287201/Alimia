/* =============================================================================
   Alimia · Doble factor por persona
   El administrador decide al crear o editar el usuario si entra con app autenticadora («Usa doble factor»).
   Administrador y Desarrollador lo usan siempre. Todo sigue dependiendo de «TwoFactorHabilitado» en Configuraciones
   generales: apagado, nadie lo usa.
   Reemplaza la configuración «TwoFactorAlcance». Mientras exista (la primera vez), se marca a quien ya tiene la app
   autenticadora configurada (y a todos, si estaba en «todos») para que sigan entrando igual, y se borra.
   Va después de descuentos_venta.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH('dbo.Usuarios', 'UsaDobleFactor') IS NULL
    ALTER TABLE dbo.Usuarios ADD UsaDobleFactor BIT NOT NULL CONSTRAINT DF_Usuarios_UsaDobleFactor DEFAULT 0;
GO

IF EXISTS (SELECT 1 FROM dbo.ConfiguracionSistema WHERE Clave = 'TwoFactorAlcance')
BEGIN
    DECLARE @Todos BIT = IIF(EXISTS (SELECT 1 FROM dbo.ConfiguracionSistema
                                     WHERE Clave = 'TwoFactorAlcance' AND LOWER(LTRIM(RTRIM(Valor))) = 'todos'), 1, 0);
    -- Con Seguridad por filas cada empresa solo ve sus usuarios: se recorren una por una.
    DECLARE @Empresa INT = (SELECT MIN(Id) FROM dbo.Empresas);
    WHILE @Empresa IS NOT NULL
    BEGIN
        EXEC sp_set_session_context N'EmpresaId', @Empresa;
        UPDATE dbo.Usuarios SET UsaDobleFactor = 1 WHERE EmpresaId = @Empresa AND (@Todos = 1 OR TotpActivo = 1);
        SET @Empresa = (SELECT MIN(Id) FROM dbo.Empresas WHERE Id > @Empresa);
    END
    EXEC sp_set_session_context N'EmpresaId', NULL;
END
DELETE FROM dbo.ConfiguracionSistema WHERE Clave = 'TwoFactorAlcance';
GO
