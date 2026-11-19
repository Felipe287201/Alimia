/* =============================================================================
   Alimia · Tipo de sistema y opciones del menú de cada empresa
   - Empresas.TipoSistema: Pos (Inventario, Punto de venta y Caja, fijo) o Completo (las opciones que escoja el
     Desarrollador). Se elige al crear o editar la empresa en Administración › Empresas.
   - EmpresasModulos: qué opciones (Inventario, Registro, Punto de venta…) tiene cada empresa. Las decide el
     Desarrollador al crear o editar la empresa. Lo que no esté aquí no lo ve nadie de la empresa, ni su
     Administrador; en Accesos por perfil solo se reparte lo que la empresa tiene.
   - Modulo: la clave de Models/ModulosSistema.cs (la app la valida al guardar).
   - Es de la configuración de las empresas (como Empresas): sin Seguridad por filas, la maneja el Desarrollador global.
   - La primera vez, cada empresa queda con todas las opciones (lo que ya veía).
   Va después de punto_venta.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID('dbo.EmpresasModulos') IS NULL
BEGIN
    CREATE TABLE dbo.EmpresasModulos (
        EmpresaId  INT          NOT NULL,
        Modulo     VARCHAR(30)  NOT NULL,
        CONSTRAINT PK_EmpresasModulos          PRIMARY KEY (EmpresaId, Modulo),
        CONSTRAINT FK_EmpresasModulos_Empresas FOREIGN KEY (EmpresaId) REFERENCES dbo.Empresas (Id)
    );

    INSERT INTO dbo.EmpresasModulos (EmpresaId, Modulo)
    SELECT e.Id, m.Modulo
    FROM dbo.Empresas e
    CROSS JOIN (VALUES ('productos'), ('registro'), ('produccion'), ('ventas'), ('clientes'), ('caja'), ('resultados'),
                       ('asistencia'), ('puntoventa')) AS m (Modulo);
END
GO

IF COL_LENGTH('dbo.Empresas', 'TipoSistema') IS NULL
    ALTER TABLE dbo.Empresas ADD TipoSistema VARCHAR(10) NOT NULL
        CONSTRAINT DF_Empresas_TipoSistema DEFAULT 'Completo'
        CONSTRAINT CK_Empresas_TipoSistema CHECK (TipoSistema IN ('Pos', 'Completo'));
GO
