/* =============================================================================
   Alimia · Eliminar una empresa con todos sus datos (Administración › Empresas › Eliminar, solo el Desarrollador)
   usp_EliminarEmpresa @EmpresaId borra, en una sola transacción:
   1. Las filas sin EmpresaId que apuntan a filas de la empresa (Notificaciones y UsuarioPasskeys de sus usuarios).
   2. Las filas de cada tabla con EmpresaId, de las hijas a las madres (el orden sale de las llaves foráneas, así que
      sirve también para las tablas que se agreguen después).
   3. La empresa.
   Mientras borra, la conexión trabaja con esa empresa (Seguridad por filas) y al terminar vuelve a la que tenía.
   No toca a los Desarrolladores (globales) ni lo común a todas. No tiene vuelta atrás.
   Va después de multi_empresa.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_EliminarEmpresa
    @EmpresaId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Empresas WHERE Id = @EmpresaId)
        THROW 50001, N'La empresa no existe.', 1;

    DECLARE @EmpresaAnterior SQL_VARIANT = SESSION_CONTEXT(N'EmpresaId');
    EXEC sp_set_session_context @key = N'EmpresaId', @value = @EmpresaId;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Tablas de empresa (las que tienen EmpresaId) y las relaciones entre ellas (sin contar las de una tabla consigo
        -- misma: un solo DELETE borra la fila y la que la nombra).
        DECLARE @Tablas TABLE (Tabla SYSNAME PRIMARY KEY, Borrada BIT NOT NULL DEFAULT 0);
        INSERT INTO @Tablas (Tabla)
        SELECT t.name FROM sys.tables t
        WHERE t.schema_id = SCHEMA_ID('dbo') AND t.name <> 'Empresas' AND COL_LENGTH('dbo.' + t.name, 'EmpresaId') IS NOT NULL;

        DECLARE @Relaciones TABLE (Hija SYSNAME NOT NULL, Madre SYSNAME NOT NULL);
        INSERT INTO @Relaciones (Hija, Madre)
        SELECT DISTINCT OBJECT_NAME(fk.parent_object_id), OBJECT_NAME(fk.referenced_object_id)
        FROM sys.foreign_keys fk
        WHERE fk.parent_object_id <> fk.referenced_object_id
          AND OBJECT_NAME(fk.parent_object_id) IN (SELECT Tabla FROM @Tablas)
          AND OBJECT_NAME(fk.referenced_object_id) IN (SELECT Tabla FROM @Tablas);

        -- 1. Filas sin EmpresaId que apuntan (llave simple a Id) a filas de la empresa.
        DECLARE @sql NVARCHAR(MAX) = N'';
        SELECT @sql += N'DELETE FROM dbo.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) + N' WHERE ' + QUOTENAME(hija.name)
                     + N' IN (SELECT Id FROM dbo.' + QUOTENAME(OBJECT_NAME(fk.referenced_object_id)) + N' WHERE EmpresaId = @EmpresaId);' + CHAR(10)
        FROM sys.foreign_keys fk
        JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
        JOIN sys.columns hija  ON hija.object_id = fkc.parent_object_id AND hija.column_id = fkc.parent_column_id
        JOIN sys.columns madre ON madre.object_id = fkc.referenced_object_id AND madre.column_id = fkc.referenced_column_id
        WHERE madre.name = 'Id'
          AND COL_LENGTH('dbo.' + OBJECT_NAME(fk.parent_object_id), 'EmpresaId') IS NULL
          AND OBJECT_NAME(fk.referenced_object_id) IN (SELECT Tabla FROM @Tablas)
          AND (SELECT COUNT(*) FROM sys.foreign_key_columns x WHERE x.constraint_object_id = fk.object_id) = 1;
        EXEC sp_executesql @sql, N'@EmpresaId INT', @EmpresaId;

        -- 2. En cada vuelta se borran las tablas que ya no tienen hijas pendientes.
        DECLARE @Pendientes INT = (SELECT COUNT(*) FROM @Tablas);
        WHILE @Pendientes > 0
        BEGIN
            DECLARE @Ronda TABLE (Tabla SYSNAME PRIMARY KEY);
            DELETE FROM @Ronda;
            INSERT INTO @Ronda (Tabla)
            SELECT t.Tabla FROM @Tablas t
            WHERE t.Borrada = 0
              AND NOT EXISTS (SELECT 1 FROM @Relaciones r JOIN @Tablas h ON h.Tabla = r.Hija
                              WHERE r.Madre = t.Tabla AND h.Borrada = 0);
            IF NOT EXISTS (SELECT 1 FROM @Ronda)
                THROW 50002, N'Las tablas de la empresa se apuntan en círculo: no hay un orden para borrarlas.', 1;

            SET @sql = N'';
            SELECT @sql += N'DELETE FROM dbo.' + QUOTENAME(Tabla) + N' WHERE EmpresaId = @EmpresaId;' + CHAR(10) FROM @Ronda;
            EXEC sp_executesql @sql, N'@EmpresaId INT', @EmpresaId;

            UPDATE t SET Borrada = 1 FROM @Tablas t JOIN @Ronda r ON r.Tabla = t.Tabla;
            SET @Pendientes = (SELECT COUNT(*) FROM @Tablas WHERE Borrada = 0);
        END

        -- 3. La empresa.
        DELETE FROM dbo.Empresas WHERE Id = @EmpresaId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        EXEC sp_set_session_context @key = N'EmpresaId', @value = @EmpresaAnterior;
        THROW;
    END CATCH

    EXEC sp_set_session_context @key = N'EmpresaId', @value = @EmpresaAnterior;
END
GO
