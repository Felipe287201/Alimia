/* =============================================================================
   Alimia · Llaves de Data Protection
   Las llaves que cifran la app autenticadora y las cookies de sesión se guardan aquí (ContextoLlavesProteccion),
   no en la carpeta de la app: en el hosting la app no puede escribir en ella y las llaves se perdían en cada
   reinicio de IIS. Común a todo Alimia (sin EmpresaId). Solo la usa la app fuera de Development.
   Va después de secciones_prendas.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO

IF OBJECT_ID('dbo.LlavesProteccion') IS NULL
BEGIN
    CREATE TABLE dbo.LlavesProteccion (
        Id      INT IDENTITY(1,1) NOT NULL,
        Nombre  NVARCHAR(MAX)     NULL,
        Xml     NVARCHAR(MAX)     NULL,
        CONSTRAINT PK_LlavesProteccion PRIMARY KEY (Id)
    );
END
GO
