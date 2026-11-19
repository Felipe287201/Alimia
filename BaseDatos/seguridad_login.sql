/* =============================================================================
   Alimia · Blindaje del inicio de sesión
   Ejecutar sobre la base Alimia DESPUÉS de alimia_modelo.sql.
   Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

/* ---------- 1. Columnas de seguridad en Usuarios ---------- */
IF COL_LENGTH('Usuarios', 'DebeCambiarClave') IS NULL
    ALTER TABLE Usuarios ADD DebeCambiarClave BIT NOT NULL CONSTRAINT DF_Usuarios_DebeCambiarClave DEFAULT 1;
IF COL_LENGTH('Usuarios', 'IntentosFallidos') IS NULL
    ALTER TABLE Usuarios ADD IntentosFallidos INT NOT NULL CONSTRAINT DF_Usuarios_IntentosFallidos DEFAULT 0;
IF COL_LENGTH('Usuarios', 'BloqueadoHasta') IS NULL
    ALTER TABLE Usuarios ADD BloqueadoHasta DATETIME2 NULL;
IF COL_LENGTH('Usuarios', 'SelloSeguridad') IS NULL
    ALTER TABLE Usuarios ADD SelloSeguridad UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Usuarios_SelloSeguridad DEFAULT NEWID();
IF COL_LENGTH('Usuarios', 'TotpSecreto') IS NULL
    ALTER TABLE Usuarios ADD TotpSecreto NVARCHAR(1000) NULL;          -- cifrado con Data Protection
IF COL_LENGTH('Usuarios', 'TotpActivo') IS NULL
    ALTER TABLE Usuarios ADD TotpActivo BIT NOT NULL CONSTRAINT DF_Usuarios_TotpActivo DEFAULT 0;
IF COL_LENGTH('Usuarios', 'TotpUltimoPaso') IS NULL
    ALTER TABLE Usuarios ADD TotpUltimoPaso BIGINT NULL;               -- evita reutilizar un código
IF COL_LENGTH('Usuarios', 'PasskeyAviso') IS NULL
    ALTER TABLE Usuarios ADD PasskeyAviso VARCHAR(20) NULL;            -- NULL | MasTarde | NoMostrar
IF COL_LENGTH('Usuarios', 'PasskeyAvisoHasta') IS NULL
    ALTER TABLE Usuarios ADD PasskeyAvisoHasta DATETIME2 NULL;
GO

/* ---------- 1b. Rol Desarrollador (por encima de Administrador) ----------
   Jerarquía: nadie gestiona a alguien de su mismo nivel o superior.
   Desarrollador (100) gestiona a todos · Administrador (50) gestiona a Inventario y Consulta. */
-- El modelo base limitaba el nivel a 1..50; el Desarrollador usa 100.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Roles_NivelAcceso' AND definition NOT LIKE '%100%')
BEGIN
    ALTER TABLE Roles DROP CONSTRAINT CK_Roles_NivelAcceso;
    ALTER TABLE Roles ADD CONSTRAINT CK_Roles_NivelAcceso CHECK (NivelAcceso BETWEEN 1 AND 100);
END
GO
IF NOT EXISTS (SELECT 1 FROM Roles WHERE Nombre = N'Desarrollador')
    INSERT INTO Roles (Nombre, Descripcion, NivelAcceso)
    VALUES (N'Desarrollador', N'Dueño técnico del sistema: gestiona a todos, configura la seguridad y usa la consola de emergencia', 100);
IF NOT EXISTS (SELECT 1 FROM Cargos WHERE Nombre = N'Desarrollador(a)')
    INSERT INTO Cargos (Nombre, Descripcion, RolSugeridoId)
    SELECT N'Desarrollador(a)', N'Mantiene y administra técnicamente Alimia', Id FROM Roles WHERE Nombre = N'Desarrollador';
GO

/* ---------- 2. Passkeys (WebAuthn) ---------- */
IF OBJECT_ID('UsuarioPasskeys') IS NULL
CREATE TABLE UsuarioPasskeys (
    Id              INT IDENTITY(1,1) NOT NULL,
    UsuarioId       INT               NOT NULL,
    CredencialId    VARBINARY(1024)   NOT NULL,
    ClavePublica    VARBINARY(2048)   NOT NULL,   -- clave COSE (ES256 o RS256)
    Contador        BIGINT            NOT NULL DEFAULT 0,
    Nombre          NVARCHAR(60)      NOT NULL,
    FechaCreacion   DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    FechaUltimoUso  DATETIME2         NULL,
    CONSTRAINT PK_UsuarioPasskeys PRIMARY KEY (Id),
    CONSTRAINT FK_UsuarioPasskeys_Usuarios FOREIGN KEY (UsuarioId) REFERENCES Usuarios(Id)
);
GO

/* ---------- 3. Auditoría de accesos ---------- */
IF OBJECT_ID('AuditoriaAccesos') IS NULL
CREATE TABLE AuditoriaAccesos (
    Id          BIGINT IDENTITY(1,1) NOT NULL,
    UsuarioId   INT               NULL,
    Cedula      VARCHAR(20)       NULL,
    Evento      VARCHAR(40)       NOT NULL,
    Exito       BIT               NOT NULL,
    Ip          VARCHAR(45)       NULL,
    Navegador   NVARCHAR(300)     NULL,
    Detalle     NVARCHAR(500)     NULL,
    Fecha       DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_AuditoriaAccesos PRIMARY KEY (Id)
);
GO

/* ---------- 4. Recuperación de contraseña ----------
   Ya no se usan enlaces por correo: las contraseñas las administra la empresa y se piden a un
   administrador (solicitud de tipo «Clave» en SolicitudesReinicioAuth). Se retira la tabla anterior. */
IF OBJECT_ID('TokensRecuperacionClave') IS NOT NULL
    DROP TABLE TokensRecuperacionClave;
GO

/* ---------- 5. Solicitudes de seguridad (reiniciar métodos o pedir contraseña nueva) ---------- */
IF OBJECT_ID('SolicitudesReinicioAuth') IS NULL
CREATE TABLE SolicitudesReinicioAuth (
    Id                  INT IDENTITY(1,1) NOT NULL,
    UsuarioId           INT               NOT NULL,
    Telefono            VARCHAR(20)       NOT NULL,
    Mensaje             NVARCHAR(500)     NULL,
    Ip                  VARCHAR(45)       NULL,
    Navegador           NVARCHAR(300)     NULL,
    Estado              VARCHAR(20)       NOT NULL DEFAULT 'Pendiente',   -- Pendiente | Aprobada | Rechazada
    FechaSolicitud      DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    ResueltaPorId       INT               NULL,
    FechaResolucion     DATETIME2         NULL,
    NotaResolucion      NVARCHAR(500)     NULL,
    CONSTRAINT PK_SolicitudesReinicioAuth PRIMARY KEY (Id),
    CONSTRAINT FK_SolicitudesReinicioAuth_Usuarios   FOREIGN KEY (UsuarioId)     REFERENCES Usuarios(Id),
    CONSTRAINT FK_SolicitudesReinicioAuth_Resolvio   FOREIGN KEY (ResueltaPorId) REFERENCES Usuarios(Id)
);
GO

IF COL_LENGTH('SolicitudesReinicioAuth', 'Tipo') IS NULL
    ALTER TABLE SolicitudesReinicioAuth ADD Tipo VARCHAR(20) NOT NULL
        CONSTRAINT DF_SolicitudesReinicioAuth_Tipo DEFAULT 'Metodos';      -- Metodos | Clave
GO

/* ---------- 6. Notificaciones dentro de la aplicación ---------- */
IF OBJECT_ID('Notificaciones') IS NULL
CREATE TABLE Notificaciones (
    Id          INT IDENTITY(1,1) NOT NULL,
    UsuarioId   INT               NOT NULL,
    Titulo      NVARCHAR(120)     NOT NULL,
    Mensaje     NVARCHAR(500)     NOT NULL,
    Leida       BIT               NOT NULL DEFAULT 0,
    Fecha       DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_Notificaciones PRIMARY KEY (Id),
    CONSTRAINT FK_Notificaciones_Usuarios FOREIGN KEY (UsuarioId) REFERENCES Usuarios(Id)
);
GO

/* ---------- 7. Configuraciones generales ---------- */
IF OBJECT_ID('ConfiguracionSistema') IS NULL
CREATE TABLE ConfiguracionSistema (
    Clave        VARCHAR(60)    NOT NULL,
    Valor        NVARCHAR(200)  NOT NULL,
    Categoria    NVARCHAR(40)   NOT NULL,
    Descripcion  NVARCHAR(300)  NULL,
    CONSTRAINT PK_ConfiguracionSistema PRIMARY KEY (Clave)
);
GO

IF NOT EXISTS (SELECT 1 FROM ConfiguracionSistema WHERE Clave = 'TwoFactorHabilitado')
    INSERT INTO ConfiguracionSistema VALUES ('TwoFactorHabilitado', 'true', N'Seguridad', N'Encender o apagar el doble factor (true / false).');
IF NOT EXISTS (SELECT 1 FROM ConfiguracionSistema WHERE Clave = 'TwoFactorAlcance')
    INSERT INTO ConfiguracionSistema VALUES ('TwoFactorAlcance', 'todos', N'Seguridad', N'A quién aplica el doble factor: superadmin / todos.');
IF NOT EXISTS (SELECT 1 FROM ConfiguracionSistema WHERE Clave = 'PasskeysHabilitado')
    INSERT INTO ConfiguracionSistema VALUES ('PasskeysHabilitado', 'true', N'Seguridad', N'Permitir passkeys (true / false).');
IF NOT EXISTS (SELECT 1 FROM ConfiguracionSistema WHERE Clave = 'PasskeysMaximoPorUsuario')
    INSERT INTO ConfiguracionSistema VALUES ('PasskeysMaximoPorUsuario', '5', N'Seguridad', N'Máximo de passkeys por usuario (1 a 20).');
IF NOT EXISTS (SELECT 1 FROM ConfiguracionSistema WHERE Clave = 'WebAuthnRpId')
    INSERT INTO ConfiguracionSistema VALUES ('WebAuthnRpId', 'localhost', N'Seguridad', N'Dominio de las passkeys, sin https ni puerto. Cambiarlo invalida las passkeys registradas.');
GO

/* =============================================================================
   REINICIO DE EMERGENCIA (equivale al script 026b de la guía)
   Borra la app autenticadora y las passkeys de un usuario. Úsalo solo si el
   único Administrador perdió sus métodos. Cambia la cédula y ejecuta este bloque.
   Para una contraseña temporal usa:  dotnet run -- restablecer-clave <cedula>
   =============================================================================
DECLARE @Cedula VARCHAR(20) = '1000000000';
DECLARE @Id INT = (SELECT Id FROM Usuarios WHERE Cedula = @Cedula);
DELETE FROM UsuarioPasskeys WHERE UsuarioId = @Id;
UPDATE Usuarios SET TotpSecreto = NULL, TotpActivo = 0, TotpUltimoPaso = NULL,
       IntentosFallidos = 0, BloqueadoHasta = NULL, SelloSeguridad = NEWID()
WHERE Id = @Id;
INSERT INTO AuditoriaAccesos (UsuarioId, Cedula, Evento, Exito, Detalle)
VALUES (@Id, @Cedula, 'ReinicioEmergenciaSql', 1, N'Métodos reiniciados por script de emergencia');
*/
