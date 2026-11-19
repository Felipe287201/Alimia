/* =============================================================================
   Alimia · Asistencia (entrada y salida del personal)
   Ejecutar sobre la base Alimia. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   - RegistrosAsistencia: un registro por turno (entrada y, al marcarla, salida). Se conserva siempre.
   - FotosAsistencia: foto de la entrada; se borra al marcar la salida (o a las 16 horas, si no la marcan).
   - PuntosMarcacion: tablets autorizadas por un administrador para marcar con la cédula.
   ============================================================================= */
USE Alimia;
GO

IF OBJECT_ID('dbo.PuntosMarcacion') IS NULL
BEGIN
    CREATE TABLE dbo.PuntosMarcacion (
        Id             INT IDENTITY(1,1) NOT NULL,
        Nombre         NVARCHAR(60)      NOT NULL,
        TokenHash      CHAR(64)          NOT NULL,   -- SHA-256 del token que guarda la tablet; nunca el token
        Activo         BIT               NOT NULL CONSTRAINT DF_PuntosMarcacion_Activo DEFAULT 1,
        CreadoPorId    INT               NOT NULL,
        FechaCreacion  DATETIME2         NOT NULL CONSTRAINT DF_PuntosMarcacion_FechaCreacion DEFAULT SYSDATETIME(),
        CONSTRAINT PK_PuntosMarcacion           PRIMARY KEY (Id),
        CONSTRAINT UQ_PuntosMarcacion_TokenHash UNIQUE (TokenHash),
        CONSTRAINT FK_PuntosMarcacion_Usuarios  FOREIGN KEY (CreadoPorId) REFERENCES Usuarios(Id)
    );
END
GO

IF OBJECT_ID('dbo.RegistrosAsistencia') IS NULL
BEGIN
    CREATE TABLE dbo.RegistrosAsistencia (
        Id                 INT IDENTITY(1,1) NOT NULL,
        UsuarioId          INT               NOT NULL,
        FechaEntrada       DATETIME2         NOT NULL,   -- hora del servidor, nunca la del equipo
        FechaSalida        DATETIME2         NULL,       -- NULL mientras está en turno
        MedioEntrada       VARCHAR(10)       NOT NULL,
        MedioSalida        VARCHAR(10)       NULL,
        PuntoMarcacionId   INT               NULL,       -- tablet donde marcó la entrada
        CONSTRAINT PK_RegistrosAsistencia                  PRIMARY KEY (Id),
        CONSTRAINT FK_RegistrosAsistencia_Usuarios         FOREIGN KEY (UsuarioId)        REFERENCES Usuarios(Id),
        CONSTRAINT FK_RegistrosAsistencia_PuntosMarcacion  FOREIGN KEY (PuntoMarcacionId) REFERENCES PuntosMarcacion(Id),
        CONSTRAINT CK_RegistrosAsistencia_MedioEntrada     CHECK (MedioEntrada IN ('Tablet', 'Celular')),
        CONSTRAINT CK_RegistrosAsistencia_MedioSalida      CHECK (MedioSalida IS NULL OR MedioSalida IN ('Tablet', 'Celular')),
        CONSTRAINT CK_RegistrosAsistencia_Fechas           CHECK (FechaSalida IS NULL OR FechaSalida >= FechaEntrada)
    );
    CREATE INDEX IX_RegistrosAsistencia_UsuarioId_FechaEntrada ON dbo.RegistrosAsistencia(UsuarioId, FechaEntrada);
    CREATE INDEX IX_RegistrosAsistencia_FechaEntrada ON dbo.RegistrosAsistencia(FechaEntrada);
END
GO

IF OBJECT_ID('dbo.FotosAsistencia') IS NULL
BEGIN
    CREATE TABLE dbo.FotosAsistencia (
        RegistroAsistenciaId   INT            NOT NULL,
        Imagen         VARBINARY(MAX) NOT NULL,
        TipoContenido  VARCHAR(50)    NOT NULL,
        CONSTRAINT PK_FotosAsistencia             PRIMARY KEY (RegistroAsistenciaId),
        CONSTRAINT FK_FotosAsistencia_RegistrosAsistencia FOREIGN KEY (RegistroAsistenciaId) REFERENCES RegistrosAsistencia(Id),
        CONSTRAINT CK_FotosAsistencia_Tipo        CHECK (TipoContenido IN ('image/jpeg', 'image/png'))
    );
END
GO
