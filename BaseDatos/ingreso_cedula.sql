/* =============================================================================
   Alimia · Ingreso solo con cédula y contraseña (sin código de empresa)
   - CedulasIngreso: de qué empresa es cada cédula (EmpresaId vacío = cuenta global del Desarrollador). Sin Seguridad
     por filas: el ingreso la lee antes de saber la empresa. Cedula es su llave: una cédula tiene una sola cuenta en
     todo Alimia.
   - TR_Usuarios_CedulasIngreso la mantiene sola al crear, editar o borrar usuarios (la app no la escribe).
   - Se quita Empresas.Codigo: ya no se escribe al entrar.
   Si dos empresas tienen la misma cédula, el script se detiene y las lista: hay que cambiar una antes de seguir.
   Va después de empresas_modulos.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID('dbo.CedulasIngreso') IS NULL
BEGIN
    -- Con Seguridad por filas cada empresa solo ve sus usuarios: se recorren una por una.
    CREATE TABLE #Todas (Cedula VARCHAR(20) NOT NULL, UsuarioId INT NOT NULL, EmpresaId INT NULL);
    EXEC sp_set_session_context N'EmpresaId', NULL;
    INSERT INTO #Todas SELECT Cedula, Id, EmpresaId FROM dbo.Usuarios WHERE EmpresaId IS NULL;
    DECLARE @Empresa INT = (SELECT MIN(Id) FROM dbo.Empresas);
    WHILE @Empresa IS NOT NULL
    BEGIN
        EXEC sp_set_session_context N'EmpresaId', @Empresa;
        INSERT INTO #Todas SELECT Cedula, Id, EmpresaId FROM dbo.Usuarios WHERE EmpresaId = @Empresa;
        SET @Empresa = (SELECT MIN(Id) FROM dbo.Empresas WHERE Id > @Empresa);
    END
    EXEC sp_set_session_context N'EmpresaId', NULL;

    -- FOR XML PATH en vez de STRING_AGG: el hosting tiene SQL Server 2016.
    DECLARE @Repetidas NVARCHAR(MAX) = STUFF((SELECT N', ' + Cedula FROM #Todas GROUP BY Cedula HAVING COUNT(*) > 1
                                              FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, N'');
    IF @Repetidas IS NOT NULL
    BEGIN
        DECLARE @Mensaje NVARCHAR(2048) = N'Estas cédulas están en más de una empresa; cambia una antes de seguir: ' + @Repetidas;
        THROW 50001, @Mensaje, 1;
    END

    CREATE TABLE dbo.CedulasIngreso (
        Cedula     VARCHAR(20) NOT NULL,
        UsuarioId  INT         NOT NULL,
        EmpresaId  INT         NULL,
        CONSTRAINT PK_CedulasIngreso           PRIMARY KEY (Cedula),
        CONSTRAINT UQ_CedulasIngreso_UsuarioId UNIQUE (UsuarioId),
        CONSTRAINT FK_CedulasIngreso_Usuarios  FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuarios (Id),
        CONSTRAINT FK_CedulasIngreso_Empresas  FOREIGN KEY (EmpresaId) REFERENCES dbo.Empresas (Id)
    );
    INSERT INTO dbo.CedulasIngreso (Cedula, UsuarioId, EmpresaId) SELECT Cedula, UsuarioId, EmpresaId FROM #Todas;
    DROP TABLE #Todas;
END
GO

-- Al crear o editar un usuario su cédula queda aquí; si ya la tiene otra cuenta, la llave lo impide y no se guarda.
CREATE OR ALTER TRIGGER dbo.TR_Usuarios_CedulasIngreso ON dbo.Usuarios
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    DELETE c FROM dbo.CedulasIngreso c JOIN deleted d ON d.Id = c.UsuarioId;
    INSERT INTO dbo.CedulasIngreso (Cedula, UsuarioId, EmpresaId) SELECT Cedula, Id, EmpresaId FROM inserted;
END
GO

/* ---------------------------------------------------------------- Sin código de empresa */
IF OBJECT_ID('dbo.UQ_Empresas_Codigo') IS NOT NULL ALTER TABLE dbo.Empresas DROP CONSTRAINT UQ_Empresas_Codigo;
IF OBJECT_ID('dbo.CK_Empresas_Codigo') IS NOT NULL ALTER TABLE dbo.Empresas DROP CONSTRAINT CK_Empresas_Codigo;
IF COL_LENGTH('dbo.Empresas', 'Codigo') IS NOT NULL ALTER TABLE dbo.Empresas DROP COLUMN Codigo;
GO
