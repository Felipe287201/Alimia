/* =============================================================================
   Alimia · Sección de las prendas (Punto de venta)
   - Productos.Seccion: Ventas o Promociones; cada sección tiene su meta de venta para las comisiones de los
     vendedores. Vacía en los insumos.
   - Las prendas que ya existen (las que tienen código de barras) quedan en Ventas.
   - VentasProductos.Seccion: la sección que tenía la prenda al cobrarla (Meta de vendedores: Venta local o Venta
     promoción); así lo vendido no cambia si después se cambia la prenda. Las ventas que ya existen toman la de su prenda.
   - MetasVenta: las metas de cada sección (cuántas prendas debe vender cada vendedor en un día y cuánto gana al llegar).
     Cada sección puede tener varias (10, 20, 30…), sin repetir las prendas. Las configura el administrador en Punto de
     venta › Meta de vendedores. Es de una empresa: como se crea después de multi_empresa.sql, aquí mismo lleva su
     EmpresaId, sus únicos por empresa y su Seguridad por filas. Si ya existía con una sola meta por sección (y «0» como
     sin meta), pasa a varias y se quitan las de 0 prendas.
   Va después de colores_prendas.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH('dbo.Productos', 'Seccion') IS NULL
    ALTER TABLE dbo.Productos ADD Seccion NVARCHAR(12) NULL;
GO

IF OBJECT_ID('dbo.CK_Productos_Seccion') IS NULL
    ALTER TABLE dbo.Productos ADD CONSTRAINT CK_Productos_Seccion CHECK (Seccion IN (N'Ventas', N'Promociones'));
GO

IF COL_LENGTH('dbo.VentasProductos', 'Seccion') IS NULL
    ALTER TABLE dbo.VentasProductos ADD Seccion NVARCHAR(12) NULL;
GO

IF OBJECT_ID('dbo.CK_VentasProductos_Seccion') IS NULL
    ALTER TABLE dbo.VentasProductos ADD CONSTRAINT CK_VentasProductos_Seccion CHECK (Seccion IN (N'Ventas', N'Promociones'));
GO

/* ---------------------------------------------------------------- Meta de cada sección */
IF OBJECT_ID('dbo.MetasVenta') IS NULL
BEGIN
    CREATE TABLE dbo.MetasVenta (
        Id         INT IDENTITY(1,1) NOT NULL,
        EmpresaId  INT               NOT NULL CONSTRAINT DF_MetasVenta_EmpresaId DEFAULT CAST(SESSION_CONTEXT(N'EmpresaId') AS INT),
        Seccion    NVARCHAR(12)      NOT NULL,
        Prendas    INT               NOT NULL,
        Valor      DECIMAL(12,2)     NOT NULL,
        CONSTRAINT PK_MetasVenta PRIMARY KEY (Id),
        CONSTRAINT FK_MetasVenta_Empresas FOREIGN KEY (EmpresaId) REFERENCES dbo.Empresas (Id),
        CONSTRAINT UQ_MetasVenta_Empresa_Id UNIQUE (EmpresaId, Id),
        CONSTRAINT UQ_MetasVenta_Empresa_Seccion_Prendas UNIQUE (EmpresaId, Seccion, Prendas),
        CONSTRAINT CK_MetasVenta_Seccion CHECK (Seccion IN (N'Ventas', N'Promociones')),
        CONSTRAINT CK_MetasVenta_Prendas CHECK (Prendas > 0),
        CONSTRAINT CK_MetasVenta_Valor CHECK (Valor >= 0)
    );
END
GO

-- Si ya existía con una meta por sección: pasa a varias (sin repetir las prendas) y las de 0 prendas («sin meta») se quitan.
IF OBJECT_ID('dbo.UQ_MetasVenta_Empresa_Seccion') IS NOT NULL
    ALTER TABLE dbo.MetasVenta DROP CONSTRAINT UQ_MetasVenta_Empresa_Seccion;
GO
IF OBJECT_ID('dbo.UQ_MetasVenta_Empresa_Seccion_Prendas') IS NULL
    ALTER TABLE dbo.MetasVenta ADD CONSTRAINT UQ_MetasVenta_Empresa_Seccion_Prendas UNIQUE (EmpresaId, Seccion, Prendas);
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_MetasVenta_Prendas' AND definition LIKE '%>=%')
BEGIN
    -- Con Seguridad por filas cada empresa solo ve sus metas: se recorren una por una.
    DECLARE @EmpresaMeta INT = (SELECT MIN(Id) FROM dbo.Empresas);
    WHILE @EmpresaMeta IS NOT NULL
    BEGIN
        EXEC sp_set_session_context N'EmpresaId', @EmpresaMeta;
        DELETE FROM dbo.MetasVenta WHERE Prendas = 0;
        SET @EmpresaMeta = (SELECT MIN(Id) FROM dbo.Empresas WHERE Id > @EmpresaMeta);
    END
    EXEC sp_set_session_context N'EmpresaId', NULL;
    ALTER TABLE dbo.MetasVenta DROP CONSTRAINT CK_MetasVenta_Prendas;
    ALTER TABLE dbo.MetasVenta ADD CONSTRAINT CK_MetasVenta_Prendas CHECK (Prendas > 0);
END
GO

-- Seguridad por filas: cada empresa ve y cambia solo sus metas (como las tablas de multi_empresa.sql). Va en EXEC: SQL
-- Server revisa ALTER SECURITY POLICY al compilar el lote, y al volver a ejecutar fallaría aunque el IF no lo deje pasar.
IF NOT EXISTS (SELECT 1 FROM sys.security_predicates WHERE target_object_id = OBJECT_ID('dbo.MetasVenta'))
    EXEC (N'ALTER SECURITY POLICY dbo.PoliticaEmpresas
        ADD FILTER PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.MetasVenta,
        ADD BLOCK PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.MetasVenta AFTER INSERT,
        ADD BLOCK PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.MetasVenta AFTER UPDATE;');
GO

-- Con Seguridad por filas cada empresa solo ve sus prendas: se recorren una por una.
DECLARE @Empresa INT = (SELECT MIN(Id) FROM dbo.Empresas);
WHILE @Empresa IS NOT NULL
BEGIN
    EXEC sp_set_session_context N'EmpresaId', @Empresa;
    UPDATE dbo.Productos SET Seccion = N'Ventas' WHERE Seccion IS NULL AND CodigoBarras IS NOT NULL;
    UPDATE l SET Seccion = p.Seccion
      FROM dbo.VentasProductos l JOIN dbo.Productos p ON p.Id = l.ProductoId
     WHERE l.Seccion IS NULL AND p.Seccion IS NOT NULL;
    SET @Empresa = (SELECT MIN(Id) FROM dbo.Empresas WHERE Id > @Empresa);
END
EXEC sp_set_session_context N'EmpresaId', NULL;
GO
