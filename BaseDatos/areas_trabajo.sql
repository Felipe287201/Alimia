/* =============================================================================
   Alimia · Sedes, áreas de trabajo y cargos del personal
   Ejecutar sobre la base Alimia. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   - Sedes: Restaurante y Fábrica de arepas. El plano de Asistencia dibuja un recuadro por sede.
   - AreasTrabajo: dónde trabaja cada persona (Salón, Cocina, Preparación de masa…), dentro de su sede.
     El plano ubica ahí a quien está en turno.
   - AreasTrabajo.Escena: cómo se dibuja el puesto en el plano (mostrador, cocina, mesas, mesa de trabajo,
     asador, banda, estantes o genérica).
   - Usuarios.AreaTrabajoId: área asignada a cada persona (se elige al crear o editar el usuario).
   - Cargos de restaurante y fábrica: Mesero(a), Cajero(a) y Operario(a) de producción.
   ============================================================================= */
USE Alimia;
GO

IF OBJECT_ID('dbo.Sedes') IS NULL
BEGIN
    CREATE TABLE dbo.Sedes (
        Id     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sedes PRIMARY KEY,
        Nombre NVARCHAR(60)      NOT NULL CONSTRAINT UQ_Sedes_Nombre UNIQUE,
        Activo BIT               NOT NULL CONSTRAINT DF_Sedes_Activo DEFAULT 1
    );
END
GO

MERGE dbo.Sedes AS destino
USING (VALUES (N'Restaurante'), (N'Fábrica de arepas')) AS origen (Nombre)
ON destino.Nombre = origen.Nombre
WHEN NOT MATCHED THEN INSERT (Nombre) VALUES (origen.Nombre);
GO

IF OBJECT_ID('dbo.AreasTrabajo') IS NULL
BEGIN
    CREATE TABLE dbo.AreasTrabajo (
        Id     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AreasTrabajo PRIMARY KEY,
        Nombre NVARCHAR(60)      NOT NULL CONSTRAINT UQ_AreasTrabajo_Nombre UNIQUE,
        Activo BIT               NOT NULL CONSTRAINT DF_AreasTrabajo_Activo DEFAULT 1
    );
END
GO

IF COL_LENGTH('dbo.AreasTrabajo', 'SedeId') IS NULL
    ALTER TABLE dbo.AreasTrabajo ADD SedeId INT NULL
        CONSTRAINT FK_AreasTrabajo_Sedes REFERENCES dbo.Sedes (Id);
GO

IF COL_LENGTH('dbo.AreasTrabajo', 'Escena') IS NULL
    ALTER TABLE dbo.AreasTrabajo ADD Escena NVARCHAR(20) NOT NULL
        CONSTRAINT DF_AreasTrabajo_Escena DEFAULT N'generica'
        CONSTRAINT CK_AreasTrabajo_Escena CHECK (Escena IN (N'generica', N'mostrador', N'cocina', N'mesas',
                                                            N'mesa-trabajo', N'asador', N'banda', N'estantes'));
GO

-- «Amasado» pasó a llamarse «Preparación de masa».
IF NOT EXISTS (SELECT 1 FROM dbo.AreasTrabajo WHERE Nombre = N'Preparación de masa')
    UPDATE dbo.AreasTrabajo SET Nombre = N'Preparación de masa' WHERE Nombre = N'Amasado';
GO

-- Las áreas que ya tienen sede o escena las conservan (se pueden haber cambiado a mano).
MERGE dbo.AreasTrabajo AS destino
USING (SELECT a.Nombre, s.Id AS SedeId, a.Escena
       FROM (VALUES (N'Salón',               N'Restaurante',       N'mesas'),
                    (N'Cocina',              N'Restaurante',       N'cocina'),
                    (N'Caja',                N'Restaurante',       N'mostrador'),
                    (N'Preparación de masa', N'Fábrica de arepas', N'mesa-trabajo'),
                    (N'Cocción',             N'Fábrica de arepas', N'asador'),
                    (N'Empaque',             N'Fábrica de arepas', N'banda'),
                    (N'Bodega',              N'Fábrica de arepas', N'estantes')) AS a (Nombre, Sede, Escena)
       JOIN dbo.Sedes s ON s.Nombre = a.Sede) AS origen
ON destino.Nombre = origen.Nombre
WHEN MATCHED AND (destino.SedeId IS NULL OR destino.Escena = N'generica') THEN UPDATE SET
    SedeId = ISNULL(destino.SedeId, origen.SedeId),
    Escena = CASE WHEN destino.Escena = N'generica' THEN origen.Escena ELSE destino.Escena END
WHEN NOT MATCHED THEN INSERT (Nombre, SedeId, Escena) VALUES (origen.Nombre, origen.SedeId, origen.Escena);
GO

MERGE dbo.Cargos AS destino
USING (VALUES (N'Mesero(a)'), (N'Cajero(a)'), (N'Operario(a) de producción')) AS origen (Nombre)
ON destino.Nombre = origen.Nombre
WHEN NOT MATCHED THEN INSERT (Nombre, RolSugeridoId, Activo)
    VALUES (origen.Nombre, (SELECT Id FROM dbo.Roles WHERE Nombre = N'Consulta'), 1);
GO

IF COL_LENGTH('dbo.Usuarios', 'AreaTrabajoId') IS NULL
    ALTER TABLE dbo.Usuarios ADD AreaTrabajoId INT NULL
        CONSTRAINT FK_Usuarios_AreasTrabajo REFERENCES dbo.AreasTrabajo (Id);
GO
