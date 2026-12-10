/* =============================================================================
   Alimia · Usuario de la base solo para la aplicación (hosting)
   La app entra con un usuario que solo lee y guarda datos (alimiaco_app: db_datareader y db_datawriter, lo crea el
   hosting o el panel). El dueño (alimiaco_admin) queda para ejecutar los scripts. Lo único que la app necesita además
   es ejecutar usp_EliminarEmpresa (Administración › Empresas › Eliminar); este script se lo da.
   Se ejecuta con el usuario dueño, después de que exista alimiaco_app. Si el usuario no existe, no hace nada.
   Si responde «Cannot find the user» o «permission denied», pedirle al hosting:
   GRANT EXECUTE ON dbo.usp_EliminarEmpresa TO alimiaco_app;
   Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO

IF USER_ID(N'alimiaco_app') IS NULL
    PRINT N'No existe el usuario alimiaco_app: créalo primero en el panel o pídeselo al hosting.';
ELSE
    GRANT EXECUTE ON dbo.usp_EliminarEmpresa TO alimiaco_app;
GO

-- Comprobación: lo que puede hacer la app (debe salir 1 en las tres columnas).
IF USER_ID(N'alimiaco_app') IS NOT NULL
    SELECT IS_ROLEMEMBER(N'db_datareader', N'alimiaco_app') AS Lee,
           IS_ROLEMEMBER(N'db_datawriter', N'alimiaco_app') AS Guarda,
           (SELECT COUNT(*) FROM sys.database_permissions
             WHERE grantee_principal_id = USER_ID(N'alimiaco_app') AND major_id = OBJECT_ID(N'dbo.usp_EliminarEmpresa')
               AND permission_name = N'EXECUTE' AND state = N'G') AS EliminaEmpresas;
GO
