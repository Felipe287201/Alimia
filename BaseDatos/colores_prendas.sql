/* =============================================================================
   Alimia · Colores de las prendas (Punto de venta)
   - Productos.Color: el color de la prenda (Azul, Rojo…); vacío en los insumos y en las prendas sin color.
     Como la talla, cada color es una prenda distinta, con su propio código y etiqueta.
   - ColoresPrenda: los colores de cada tienda (nombre y tono #rrggbb). Se crean en Punto de venta › Entrada › Colores y
     se escogen de la lista al crear o editar una prenda. Productos.Color guarda el nombre (cambiarlo cambia las prendas).
     Es de una empresa: como se crea después de multi_empresa.sql, aquí mismo lleva su EmpresaId, sus únicos por empresa
     y sus reglas en la Seguridad por filas (PoliticaEmpresas).
   - Los colores que ya escribieron las prendas pasan a la lista de su empresa (con un tono parecido, o gris).
   Va después de ingreso_local.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH('dbo.Productos', 'Color') IS NULL
    ALTER TABLE dbo.Productos ADD Color NVARCHAR(30) NULL;
GO

/* ---------------------------------------------------------------- Colores de cada tienda */
IF OBJECT_ID('dbo.ColoresPrenda') IS NULL
BEGIN
    CREATE TABLE dbo.ColoresPrenda (
        Id         INT IDENTITY(1,1) NOT NULL,
        EmpresaId  INT               NOT NULL CONSTRAINT DF_ColoresPrenda_EmpresaId DEFAULT CAST(SESSION_CONTEXT(N'EmpresaId') AS INT),
        Nombre     NVARCHAR(30)      NOT NULL,
        Tono       CHAR(7)           NOT NULL,
        CONSTRAINT PK_ColoresPrenda PRIMARY KEY (Id),
        CONSTRAINT FK_ColoresPrenda_Empresas FOREIGN KEY (EmpresaId) REFERENCES dbo.Empresas (Id),
        CONSTRAINT UQ_ColoresPrenda_Empresa_Id UNIQUE (EmpresaId, Id),
        CONSTRAINT UQ_ColoresPrenda_Empresa_Nombre UNIQUE (EmpresaId, Nombre),
        CONSTRAINT CK_ColoresPrenda_Tono CHECK (Tono LIKE '#[0-9a-f][0-9a-f][0-9a-f][0-9a-f][0-9a-f][0-9a-f]')
    );
END
GO

-- Seguridad por filas: cada empresa ve y cambia solo sus colores (como las tablas de multi_empresa.sql).
IF NOT EXISTS (SELECT 1 FROM sys.security_predicates WHERE target_object_id = OBJECT_ID('dbo.ColoresPrenda'))
    ALTER SECURITY POLICY dbo.PoliticaEmpresas
        ADD FILTER PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.ColoresPrenda,
        ADD BLOCK PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.ColoresPrenda AFTER INSERT,
        ADD BLOCK PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.ColoresPrenda AFTER UPDATE;
GO

/* ---------------------------------------------------------------- Los colores que ya usan las prendas */
-- Tono parecido para los nombres comunes (sin tildes y en minúscula); los demás quedan en gris y se cambian en la app.
DECLARE @Tonos TABLE (Nombre NVARCHAR(30) PRIMARY KEY, Tono CHAR(7));
INSERT INTO @Tonos VALUES
    (N'amarillo', '#f5d000'), (N'azul', '#1f5fbf'), (N'azul cielo', '#7ec4f0'), (N'azul marino', '#1b2a4a'),
    (N'beige', '#e3d3b4'), (N'blanco', '#ffffff'), (N'cafe', '#6b4226'), (N'caqui', '#b5a27a'), (N'coral', '#f2735f'),
    (N'crema', '#f6efdc'), (N'dorado', '#c9a227'), (N'fucsia', '#d6247f'), (N'gris', '#8a8f96'), (N'lila', '#c3a6e0'),
    (N'morado', '#6c3a9c'), (N'mostaza', '#c99a1d'), (N'naranja', '#f07f1e'), (N'negro', '#111111'),
    (N'plateado', '#c0c4c9'), (N'rojo', '#d32f2f'), (N'rosado', '#f4a6c0'), (N'turquesa', '#22b5ad'),
    (N'verde', '#2e9e4f'), (N'verde militar', '#4b5d34'), (N'vino', '#7b1e32');
DECLARE @Gris CHAR(7) = '#9e9e9e';

-- Cada empresa por turno: la Seguridad por filas solo deja ver y crear lo de la empresa de la conexión.
DECLARE @Empresa INT = (SELECT MIN(Id) FROM dbo.Empresas);
WHILE @Empresa IS NOT NULL
BEGIN
    EXEC sp_set_session_context N'EmpresaId', @Empresa;
    INSERT INTO dbo.ColoresPrenda (Nombre, Tono)
    SELECT c.Color, COALESCE(t.Tono, @Gris)
    FROM (SELECT DISTINCT Color FROM dbo.Productos WHERE Color IS NOT NULL) c
    LEFT JOIN @Tonos t ON t.Nombre = LOWER(c.Color) COLLATE Latin1_General_CI_AI
    WHERE NOT EXISTS (SELECT 1 FROM dbo.ColoresPrenda x WHERE x.Nombre = c.Color);
    SET @Empresa = (SELECT MIN(Id) FROM dbo.Empresas WHERE Id > @Empresa);
END
EXEC sp_set_session_context N'EmpresaId', NULL;
GO
