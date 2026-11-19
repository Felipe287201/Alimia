/* =============================================================================
   Alimia · Accesos por perfil (qué opciones del menú ve cada rol)
   Ejecutar sobre la base Alimia. Se puede volver a ejecutar sin riesgo: solo crea lo que falta y,
   la primera vez, da a los empleados lo que ya tenían (Registro y Asistencia).
   - RolesModulos: opciones que ve y usa cada rol por debajo de Administrador. Las cambia el Administrador en
     Administración › Usuarios › Accesos por perfil. Administrador y Desarrollador ven todo siempre.
   - Modulo: carpeta de la opción (productos = Inventario, registro, produccion, ventas, clientes, caja, resultados, asistencia).
   ============================================================================= */
USE Alimia;
GO

IF OBJECT_ID('dbo.RolesModulos') IS NULL
BEGIN
    CREATE TABLE dbo.RolesModulos (
        RolId   INT         NOT NULL,
        Modulo  VARCHAR(30) NOT NULL,
        CONSTRAINT PK_RolesModulos        PRIMARY KEY (RolId, Modulo),
        CONSTRAINT FK_RolesModulos_Roles  FOREIGN KEY (RolId) REFERENCES Roles(Id),
        CONSTRAINT CK_RolesModulos_Modulo CHECK (Modulo IN ('productos', 'registro', 'produccion', 'ventas', 'clientes', 'caja', 'resultados', 'asistencia'))
    );

    -- Primera vez: los empleados conservan lo que ya veían.
    INSERT INTO dbo.RolesModulos (RolId, Modulo)
    SELECT r.Id, m.Modulo
    FROM dbo.Roles r
    CROSS JOIN (VALUES ('registro'), ('asistencia')) AS m (Modulo)
    WHERE r.NivelAcceso < 50;
END
GO
