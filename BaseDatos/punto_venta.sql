/* =============================================================================
   Alimia · Punto de venta (mostrador con pistola e impresora POS)
   - Productos.CodigoBarras: EAN-13 de uso interno (empieza en 20) que Alimia genera para imprimir la etiqueta que
     se pega en cada prenda. Único dentro de la empresa. La pistola lo lee para vender, dar entrada o consultar.
   - Opción del menú «puntoventa» (Accesos por perfil).
   Va después de multi_empresa.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH('dbo.Productos', 'CodigoBarras') IS NULL
    ALTER TABLE dbo.Productos ADD CodigoBarras VARCHAR(13) NULL
        CONSTRAINT CK_Productos_CodigoBarras CHECK (CodigoBarras NOT LIKE '%[^0-9]%' AND LEN(CodigoBarras) = 13);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Productos_Empresa_CodigoBarras')
    CREATE UNIQUE INDEX UQ_Productos_Empresa_CodigoBarras ON dbo.Productos (EmpresaId, CodigoBarras)
        WHERE CodigoBarras IS NOT NULL;
GO

/* ---------------------------------------------------------------- Opción del menú */
IF OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints
                   WHERE name = 'CK_RolesModulos_Modulo' AND definition LIKE '%puntoventa%')
    ALTER TABLE dbo.RolesModulos DROP CONSTRAINT CK_RolesModulos_Modulo;
GO
IF OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NULL
    ALTER TABLE dbo.RolesModulos ADD CONSTRAINT CK_RolesModulos_Modulo
        CHECK (Modulo IN ('productos', 'registro', 'produccion', 'ventas', 'clientes', 'caja', 'resultados', 'asistencia', 'puntoventa'));
GO
