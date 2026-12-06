/* =============================================================================
   Alimia · Varias empresas en una sola base
   Cada empresa cliente ve solo lo suyo. Tres barreras:
   1. Columna EmpresaId en cada tabla de datos, con llaves foráneas compuestas (EmpresaId, …Id): una fila nunca
      puede apuntar a una fila de otra empresa, y los únicos (código, NIT, cédula…) son únicos dentro de la empresa.
   2. La app filtra todas las consultas por la empresa de la sesión (filtros de EF Core) y la pone sola al guardar.
   3. Seguridad por filas de SQL Server (PoliticaEmpresas): la app dice en cada conexión qué empresa es
      (SESSION_CONTEXT 'EmpresaId') y SQL Server oculta y bloquea las filas de las demás.
   - Empresas: los clientes (se crean en Administración › Empresas).
   - Comunes a todas (sin EmpresaId): Roles, UnidadesMedida, ConfiguracionSistema, TemporadasLogin.
   - Del usuario (sin EmpresaId; se consultan siempre por su UsuarioId): UsuarioPasskeys, Notificaciones.
   - EmpresaId vacío: Usuarios con rol Desarrollador (cuenta global, entra a cualquier empresa) y AuditoriaAccesos
     de ingresos sin empresa.
   - Las filas que no tengan empresa al ejecutarlo quedan en la «Empresa principal» (se crea si hace falta).
   Para consultar o cargar datos a mano en SQL Server Management Studio, primero:
       EXEC sp_set_session_context N'EmpresaId', <Id de la empresa>;
   Sin eso no se ve ninguna fila de empresa. Los INSERT sin EmpresaId toman la empresa del SESSION_CONTEXT.
   Va después de accesos_perfiles.sql y antes de los datos de ejemplo. Se puede volver a ejecutar sin riesgo.
   Los scripts anteriores a este no se vuelven a ejecutar sobre una base con empresas.
   ============================================================================= */
USE Alimia;
GO
-- Los índices filtrados lo exigen (sqlcmd lo trae apagado).
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/* ---------------------------------------------------------------- Empresas */
IF OBJECT_ID('dbo.Empresas') IS NULL
BEGIN
    CREATE TABLE dbo.Empresas (
        Id             INT IDENTITY(1,1) NOT NULL,
        Nombre         NVARCHAR(120)     NOT NULL,
        Nit            VARCHAR(20)       NULL,
        Activa         BIT               NOT NULL CONSTRAINT DF_Empresas_Activa DEFAULT 1,
        FechaCreacion  DATETIME2         NOT NULL CONSTRAINT DF_Empresas_FechaCreacion DEFAULT SYSDATETIME(),
        CONSTRAINT PK_Empresas PRIMARY KEY (Id)
    );
END
GO

-- La política se quita mientras se cambian las tablas (las funciones con SCHEMABINDING las bloquean) y se crea al final.
IF EXISTS (SELECT 1 FROM sys.security_policies WHERE name = 'PoliticaEmpresas')
    DROP SECURITY POLICY dbo.PoliticaEmpresas;
GO

/* ---------------------------------------------------------------- Tablas de cada empresa */
IF OBJECT_ID('tempdb..#TablasEmpresa') IS NOT NULL DROP TABLE #TablasEmpresa;
CREATE TABLE #TablasEmpresa (Tabla SYSNAME PRIMARY KEY, Obligatoria BIT NOT NULL);
INSERT INTO #TablasEmpresa (Tabla, Obligatoria) VALUES
    ('AreasTrabajo', 1), ('Cajas', 1), ('Cargos', 1), ('Categorias', 1), ('CategoriasCaja', 1), ('Clientes', 1),
    ('ComisionesTramos', 1), ('ComisionesVendedores', 1), ('CuadresCaja', 1), ('FotosAsistencia', 1),
    ('LiquidacionesComision', 1), ('ListasPrecios', 1), ('ListasPreciosReferencias', 1), ('MovimientosCaja', 1),
    ('MovimientosInventario', 1), ('MovimientosReferencias', 1), ('Pedidos', 1), ('PlanesProduccion', 1),
    ('PlanesProduccionReferencias', 1), ('PlanillasRuta', 1), ('PlanillasRutaReferencias', 1), ('ProductoImagenes', 1),
    ('Productos', 1), ('ProductosProveedores', 1), ('Proveedores', 1), ('PuntosMarcacion', 1), ('RecetasInsumos', 1),
    ('Referencias', 1), ('RegistrosAsistencia', 1), ('RolesModulos', 1), ('Sedes', 1), ('SolicitudesReinicioAuth', 1),
    ('Ventas', 1), ('VentasProductos', 1), ('VentasReferencias', 1),
    ('Usuarios', 0), ('AuditoriaAccesos', 0);

DECLARE @sql NVARCHAR(MAX) = N'';

-- 1. Columna EmpresaId (vacía por ahora) con su llave foránea a Empresas.
SELECT @sql += N'ALTER TABLE dbo.' + QUOTENAME(Tabla) + N' ADD EmpresaId INT NULL CONSTRAINT '
             + QUOTENAME('FK_' + Tabla + '_Empresas') + N' REFERENCES dbo.Empresas (Id);' + CHAR(10)
FROM #TablasEmpresa WHERE COL_LENGTH('dbo.' + Tabla, 'EmpresaId') IS NULL;
EXEC sp_executesql @sql;
GO

-- 2. El Desarrollador es global: sin empresa y sin cargo (los cargos son de cada empresa).
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Usuarios') AND name = 'CargoId' AND is_nullable = 0)
    ALTER TABLE dbo.Usuarios ALTER COLUMN CargoId INT NULL;
UPDATE u SET CargoId = NULL, AreaTrabajoId = NULL
FROM dbo.Usuarios u JOIN dbo.Roles r ON r.Id = u.RolId
WHERE r.NivelAcceso >= 100 AND u.EmpresaId IS NULL AND (u.CargoId IS NOT NULL OR u.AreaTrabajoId IS NOT NULL);

-- 3. Lo que ya existía sin empresa queda en la empresa «principal».
DECLARE @sql NVARCHAR(MAX) = N'';
SELECT @sql += N'IF EXISTS (SELECT 1 FROM dbo.' + QUOTENAME(Tabla) + N' WHERE EmpresaId IS NULL'
             + CASE Tabla WHEN 'Usuarios' THEN N' AND RolId NOT IN (SELECT Id FROM dbo.Roles WHERE NivelAcceso >= 100)'
                          WHEN 'AuditoriaAccesos' THEN N' AND 1 = 0' ELSE N'' END
             + N') SET @hay = 1;' + CHAR(10)
FROM #TablasEmpresa;
DECLARE @hay BIT = 0;
EXEC sp_executesql @sql, N'@hay BIT OUTPUT', @hay OUTPUT;

IF @hay = 1
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.Empresas WHERE Nombre = N'Empresa principal')
        INSERT INTO dbo.Empresas (Nombre) VALUES (N'Empresa principal');
    DECLARE @Principal INT = (SELECT Id FROM dbo.Empresas WHERE Nombre = N'Empresa principal');

    SET @sql = N'';
    SELECT @sql += N'UPDATE dbo.' + QUOTENAME(Tabla) + N' SET EmpresaId = @Principal WHERE EmpresaId IS NULL'
                 + CASE Tabla WHEN 'Usuarios' THEN N' AND RolId NOT IN (SELECT Id FROM dbo.Roles WHERE NivelAcceso >= 100)'
                              WHEN 'AuditoriaAccesos' THEN N' AND UsuarioId IN (SELECT Id FROM dbo.Usuarios WHERE EmpresaId = @Principal)'
                              ELSE N'' END + N';' + CHAR(10)
    FROM #TablasEmpresa;
    EXEC sp_executesql @sql, N'@Principal INT', @Principal;
END

-- 4. Obligatoria donde aplica, y por defecto la empresa de la conexión (para INSERT hechos a mano o por procedimientos).
SET @sql = N'';
SELECT @sql += N'ALTER TABLE dbo.' + QUOTENAME(t.Tabla) + N' ALTER COLUMN EmpresaId INT NOT NULL;' + CHAR(10)
FROM #TablasEmpresa t
JOIN sys.columns c ON c.object_id = OBJECT_ID('dbo.' + t.Tabla) AND c.name = 'EmpresaId'
WHERE t.Obligatoria = 1 AND c.is_nullable = 1;
SELECT @sql += N'ALTER TABLE dbo.' + QUOTENAME(t.Tabla) + N' ADD CONSTRAINT ' + QUOTENAME('DF_' + t.Tabla + '_EmpresaId')
             + N' DEFAULT CAST(SESSION_CONTEXT(N''EmpresaId'') AS INT) FOR EmpresaId;' + CHAR(10)
FROM #TablasEmpresa t
WHERE OBJECT_ID('dbo.DF_' + t.Tabla + '_EmpresaId') IS NULL;
EXEC sp_executesql @sql;
GO

/* ---------------------------------------------------------------- Únicos dentro de cada empresa */
-- Cada tabla que otra referencia tiene un único (EmpresaId, Id): es el destino de las llaves compuestas.
DECLARE @sql NVARCHAR(MAX) = N'';
SELECT @sql += N'ALTER TABLE dbo.' + QUOTENAME(t.Tabla) + N' ADD CONSTRAINT ' + QUOTENAME('UQ_' + t.Tabla + '_Empresa_Id')
             + N' UNIQUE (EmpresaId, Id);' + CHAR(10)
FROM #TablasEmpresa t
WHERE COL_LENGTH('dbo.' + t.Tabla, 'Id') IS NOT NULL
  AND OBJECT_ID('dbo.UQ_' + t.Tabla + '_Empresa_Id') IS NULL;
EXEC sp_executesql @sql;

-- Los únicos de negocio (nombre, código, NIT, cédula, fecha…) pasan a contar dentro de la empresa.
-- Se exceptúa la huella de las tablets: es aleatoria y única en todo el sistema.
SET @sql = N'';
SELECT @sql +=
      CASE WHEN i.is_unique_constraint = 1
           THEN N'ALTER TABLE dbo.' + QUOTENAME(t.Tabla) + N' DROP CONSTRAINT ' + QUOTENAME(i.name) + N';'
           ELSE N'DROP INDEX ' + QUOTENAME(i.name) + N' ON dbo.' + QUOTENAME(t.Tabla) + N';' END + CHAR(10)
    + N'CREATE UNIQUE INDEX ' + QUOTENAME(i.name) + N' ON dbo.' + QUOTENAME(t.Tabla) + N' (EmpresaId, '
    + STUFF((SELECT N', ' + QUOTENAME(c.name)
             FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
             WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0
             ORDER BY ic.key_ordinal FOR XML PATH('')), 1, 2, N'') + N')'
    + ISNULL(N' WHERE ' + i.filter_definition, N'') + N';' + CHAR(10)
FROM #TablasEmpresa t
JOIN sys.indexes i ON i.object_id = OBJECT_ID('dbo.' + t.Tabla)
WHERE i.is_unique = 1 AND i.is_primary_key = 0
  AND i.name NOT IN ('UQ_' + t.Tabla + '_Empresa_Id', 'UQ_PuntosMarcacion_TokenHash')
  AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND c.name = 'EmpresaId');
EXEC sp_executesql @sql;

-- Los accesos por perfil son de cada empresa: la llave pasa a (EmpresaId, RolId, Modulo).
IF NOT EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
               JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
               WHERE i.name = 'PK_RolesModulos' AND c.name = 'EmpresaId')
BEGIN
    ALTER TABLE dbo.RolesModulos DROP CONSTRAINT PK_RolesModulos;
    ALTER TABLE dbo.RolesModulos ADD CONSTRAINT PK_RolesModulos PRIMARY KEY (EmpresaId, RolId, Modulo);
END
GO

/* ---------------------------------------------------------------- Llaves foráneas compuestas */
-- Toda relación entre tablas de empresa exige la misma empresa en las dos filas: (EmpresaId, XId) → (EmpresaId, Id).
-- Las que apuntan a Usuarios quedan simples: el Desarrollador es global y registra cosas en cualquier empresa.
DECLARE @sql NVARCHAR(MAX) = N'';
SELECT @sql +=
      N'ALTER TABLE dbo.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) + N' DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';' + CHAR(10)
    + N'ALTER TABLE dbo.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) + N' ADD CONSTRAINT ' + QUOTENAME(fk.name)
    + N' FOREIGN KEY (EmpresaId, ' + QUOTENAME(hijo.name) + N') REFERENCES dbo.' + QUOTENAME(OBJECT_NAME(fk.referenced_object_id))
    + N' (EmpresaId, Id)'
    + CASE fk.delete_referential_action WHEN 1 THEN N' ON DELETE CASCADE' ELSE N'' END + N';' + CHAR(10)
FROM sys.foreign_keys fk
JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
JOIN sys.columns hijo  ON hijo.object_id = fkc.parent_object_id AND hijo.column_id = fkc.parent_column_id
JOIN sys.columns padre ON padre.object_id = fkc.referenced_object_id AND padre.column_id = fkc.referenced_column_id
JOIN #TablasEmpresa th ON th.Tabla = OBJECT_NAME(fk.parent_object_id)
JOIN #TablasEmpresa tp ON tp.Tabla = OBJECT_NAME(fk.referenced_object_id) AND tp.Obligatoria = 1
WHERE padre.name = 'Id'
  AND (SELECT COUNT(*) FROM sys.foreign_key_columns x WHERE x.constraint_object_id = fk.object_id) = 1;
EXEC sp_executesql @sql;

/* ---------------------------------------------------------------- Índices para filtrar por empresa */
SET @sql = N'';
SELECT @sql += N'CREATE INDEX ' + QUOTENAME('IX_' + t.Tabla + '_EmpresaId') + N' ON dbo.' + QUOTENAME(t.Tabla) + N' (EmpresaId);' + CHAR(10)
FROM #TablasEmpresa t
WHERE NOT EXISTS (SELECT 1 FROM sys.indexes i
                  JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
                  JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE i.object_id = OBJECT_ID('dbo.' + t.Tabla) AND c.name = 'EmpresaId');
EXEC sp_executesql @sql;
GO

/* ---------------------------------------------------------------- Seguridad por filas */
-- Visible y modificable solo si es de la empresa de la conexión. Las filas sin empresa (Desarrollador, auditoría
-- de ingresos sin empresa) son globales.
CREATE OR ALTER FUNCTION dbo.fn_AccesoEmpresa (@EmpresaId INT)
RETURNS TABLE
WITH SCHEMABINDING
AS
RETURN SELECT 1 AS Permitido
       WHERE @EmpresaId IS NULL OR @EmpresaId = CAST(SESSION_CONTEXT(N'EmpresaId') AS INT);
GO

DECLARE @sql NVARCHAR(MAX) = N'CREATE SECURITY POLICY dbo.PoliticaEmpresas' + CHAR(10);
-- FOR XML PATH en vez de STRING_AGG: el hosting tiene SQL Server 2016.
SET @sql += STUFF((
    SELECT N',' + CHAR(10)
         + N'    ADD FILTER PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.' + QUOTENAME(Tabla) + N',' + CHAR(10)
         + N'    ADD BLOCK PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.' + QUOTENAME(Tabla) + N' AFTER INSERT,' + CHAR(10)
         + N'    ADD BLOCK PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.' + QUOTENAME(Tabla) + N' AFTER UPDATE'
    FROM #TablasEmpresa
    ORDER BY Tabla
    FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, N'');
SET @sql += CHAR(10) + N'WITH (STATE = ON);';
EXEC sp_executesql @sql;
GO

DROP TABLE #TablasEmpresa;
GO
