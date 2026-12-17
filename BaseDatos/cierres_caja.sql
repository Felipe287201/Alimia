/* =============================================================================
   Alimia · Cierre de caja del Punto de venta
   - CierresCaja: cada cierre (al terminar el día o cuando alguien entrega la caja). Guarda lo que vendió el sistema
     desde el cierre anterior (de hoy) hasta ese momento, por forma de pago y sin lo devuelto. Nadie escribe valores:
     el sistema los toma de las ventas. Es de una empresa: como se crea después de multi_empresa.sql, aquí mismo lleva
     su EmpresaId, sus únicos por empresa y su Seguridad por filas (si la política existe: en el hosting aún no).
     Base: el efectivo con que empezó esa caja (0 si nadie la registró).
     UsuarioCajaId: quién tenía la caja (se escoge al guardar la base; NULL en lo de antes de pedirlo). UsuarioRegistroId
     es el usuario de la sesión.
   - BasesCaja: la base de la caja abierta (el efectivo con que se abre). Es lo único que alguien escribe; si se
     corrige, cambia la misma fila. No mueve plata en Caja.
   Va después de llaves_proteccion.sql. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID('dbo.CierresCaja') IS NULL
BEGIN
    CREATE TABLE dbo.CierresCaja (
        Id                 INT IDENTITY(1,1) NOT NULL,
        EmpresaId          INT               NOT NULL CONSTRAINT DF_CierresCaja_EmpresaId DEFAULT CAST(SESSION_CONTEXT(N'EmpresaId') AS INT),
        Desde              DATETIME2         NOT NULL,   -- el cierre anterior de ese día, o el comienzo del día
        FechaCierre        DATETIME2         NOT NULL,
        CantidadVentas     INT               NOT NULL,
        Efectivo           DECIMAL(14,2)     NOT NULL,
        Transferencias     DECIMAL(14,2)     NOT NULL,
        Tarjetas           DECIMAL(14,2)     NOT NULL,
        UsuarioRegistroId  INT               NOT NULL,
        CONSTRAINT PK_CierresCaja PRIMARY KEY (Id),
        CONSTRAINT FK_CierresCaja_Empresas FOREIGN KEY (EmpresaId) REFERENCES dbo.Empresas (Id),
        CONSTRAINT FK_CierresCaja_UsuariosRegistro FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios (Id),
        CONSTRAINT UQ_CierresCaja_Empresa_Id UNIQUE (EmpresaId, Id)
    );
    CREATE INDEX IX_CierresCaja_Empresa_FechaCierre ON dbo.CierresCaja (EmpresaId, FechaCierre);
END
GO

IF COL_LENGTH('dbo.CierresCaja', 'Base') IS NULL
    ALTER TABLE dbo.CierresCaja ADD Base DECIMAL(14,2) NOT NULL CONSTRAINT DF_CierresCaja_Base DEFAULT 0;
GO

IF OBJECT_ID('dbo.BasesCaja') IS NULL
BEGIN
    CREATE TABLE dbo.BasesCaja (
        Id                 INT IDENTITY(1,1) NOT NULL,
        EmpresaId          INT               NOT NULL CONSTRAINT DF_BasesCaja_EmpresaId DEFAULT CAST(SESSION_CONTEXT(N'EmpresaId') AS INT),
        FechaRegistro      DATETIME2         NOT NULL,
        Valor              DECIMAL(14,2)     NOT NULL,
        UsuarioRegistroId  INT               NOT NULL,
        CONSTRAINT PK_BasesCaja PRIMARY KEY (Id),
        CONSTRAINT FK_BasesCaja_Empresas FOREIGN KEY (EmpresaId) REFERENCES dbo.Empresas (Id),
        CONSTRAINT FK_BasesCaja_UsuariosRegistro FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios (Id),
        CONSTRAINT UQ_BasesCaja_Empresa_Id UNIQUE (EmpresaId, Id),
        CONSTRAINT CK_BasesCaja_Valor CHECK (Valor >= 0)
    );
    CREATE INDEX IX_BasesCaja_Empresa_FechaRegistro ON dbo.BasesCaja (EmpresaId, FechaRegistro);
END
GO

IF COL_LENGTH('dbo.BasesCaja', 'UsuarioCajaId') IS NULL
    ALTER TABLE dbo.BasesCaja ADD UsuarioCajaId INT NULL CONSTRAINT FK_BasesCaja_UsuariosCaja REFERENCES dbo.Usuarios (Id);
GO

IF COL_LENGTH('dbo.CierresCaja', 'UsuarioCajaId') IS NULL
    ALTER TABLE dbo.CierresCaja ADD UsuarioCajaId INT NULL CONSTRAINT FK_CierresCaja_UsuariosCaja REFERENCES dbo.Usuarios (Id);
GO

-- Seguridad por filas: cada empresa ve y cambia solo sus cierres y bases (como las tablas de multi_empresa.sql). Va en EXEC: SQL
-- Server revisa ALTER SECURITY POLICY al compilar el lote, y al volver a ejecutar fallaría aunque el IF no lo deje pasar.
IF OBJECT_ID('dbo.PoliticaEmpresas') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.security_predicates WHERE target_object_id = OBJECT_ID('dbo.CierresCaja'))
    EXEC (N'ALTER SECURITY POLICY dbo.PoliticaEmpresas
        ADD FILTER PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.CierresCaja,
        ADD BLOCK PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.CierresCaja AFTER INSERT,
        ADD BLOCK PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.CierresCaja AFTER UPDATE;');
GO

IF OBJECT_ID('dbo.PoliticaEmpresas') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.security_predicates WHERE target_object_id = OBJECT_ID('dbo.BasesCaja'))
    EXEC (N'ALTER SECURITY POLICY dbo.PoliticaEmpresas
        ADD FILTER PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.BasesCaja,
        ADD BLOCK PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.BasesCaja AFTER INSERT,
        ADD BLOCK PREDICATE dbo.fn_AccesoEmpresa(EmpresaId) ON dbo.BasesCaja AFTER UPDATE;');
GO
