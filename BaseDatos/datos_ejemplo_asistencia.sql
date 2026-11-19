/* =============================================================================
   Alimia · Datos de ejemplo para el plano de Asistencia
   Personas ficticias (cédulas 10000001xx y 1000000001): borrarlas antes de entregar al cliente.
   Crea personas de ejemplo con su área en el Restaurante y en la Fábrica de arepas, y el turno
   de hoy: en cada sede la mayoría activos y dos que ya salieron (Fuera de turno).
   Las personas de ejemplo no pueden iniciar sesión.
   Se puede volver a ejecutar: rehace el turno de hoy de estas personas con horas relativas a ahora.
   Requiere asistencia.sql y areas_trabajo.sql.
   ============================================================================= */
USE Alimia;
GO

DECLARE @Escenario TABLE (Cedula NVARCHAR(20), Nombres NVARCHAR(80), Apellidos NVARCHAR(80),
                          Cargo NVARCHAR(60), Area NVARCHAR(60), EntroHaceMin INT, SalioHaceMin INT NULL);
INSERT INTO @Escenario VALUES
    -- Restaurante
    (N'1000000101', N'Sofía',     N'Ramírez', N'Mesero(a)',                 N'Salón',          240, NULL),
    (N'1000000110', N'Valentina', N'Ortiz',   N'Mesero(a)',                 N'Salón',          235, NULL),
    (N'1000000102', N'Julián',    N'Castro',  N'Mesero(a)',                 N'Salón',          420,   60),
    (N'1000000103', N'Marta',     N'López',   N'Cajero(a)',                 N'Caja',           200, NULL),
    (N'1000000112', N'Natalia',   N'Rojas',   N'Cajero(a)',                 N'Caja',           480,  120),
    (N'1000000104', N'Andrés',    N'Mora',    N'Cocinero(a)',               N'Cocina',         310, NULL),
    (N'1000000111', N'Camilo',    N'Suárez',  N'Cocinero(a)',               N'Cocina',         305, NULL),
    -- Fábrica de arepas
    (N'1000000001', N'Carlos',    N'Ruiz',    N'Auxiliar de bodega',        N'Bodega',         280, NULL),
    (N'1000000106', N'Rosa',      N'Díaz',    N'Operario(a) de producción', N'Preparación de masa', 330, NULL),
    (N'1000000107', N'Luis',      N'Torres',  N'Operario(a) de producción', N'Preparación de masa', 320, NULL),
    (N'1000000105', N'Diana',     N'Pérez',   N'Cocinero(a)',               N'Cocción',        290, NULL),
    (N'1000000113', N'Jorge',     N'Méndez',  N'Operario(a) de producción', N'Cocción',        450,   90),
    (N'1000000108', N'Paola',     N'Vargas',  N'Operario(a) de producción', N'Empaque',        260, NULL),
    (N'1000000109', N'Óscar',     N'Rincón',  N'Operario(a) de producción', N'Empaque',        400,   30);

-- Personas: las que ya existen solo reciben su área; las nuevas quedan sin clave válida (no pueden entrar).
MERGE dbo.Usuarios AS destino
USING (SELECT e.*, c.Id AS CargoId, c.RolSugeridoId AS RolId, a.Id AS AreaTrabajoId
       FROM @Escenario e
       JOIN dbo.Cargos c ON c.Nombre = e.Cargo
       JOIN dbo.AreasTrabajo a ON a.Nombre = e.Area) AS origen
ON destino.Cedula = origen.Cedula
WHEN MATCHED THEN UPDATE SET Nombres = origen.Nombres, Apellidos = origen.Apellidos, AreaTrabajoId = origen.AreaTrabajoId
WHEN NOT MATCHED THEN INSERT (Cedula, Nombres, Apellidos, CargoId, RolId, ClaveHash, FechaIngreso, AreaTrabajoId)
    VALUES (origen.Cedula, origen.Nombres, origen.Apellidos, origen.CargoId, origen.RolId, N'!sin-acceso',
            CAST(GETDATE() AS DATE), origen.AreaTrabajoId);

-- Turno de hoy, con horas relativas a ahora para que siempre se vea «en vivo».
DECLARE @Ahora DATETIME2 = SYSDATETIME();
DELETE f FROM dbo.FotosAsistencia f
JOIN dbo.RegistrosAsistencia r ON r.Id = f.RegistroAsistenciaId
JOIN dbo.Usuarios u ON u.Id = r.UsuarioId
JOIN @Escenario e ON e.Cedula = u.Cedula
WHERE r.FechaEntrada >= DATEADD(HOUR, -16, @Ahora);
DELETE r FROM dbo.RegistrosAsistencia r
JOIN dbo.Usuarios u ON u.Id = r.UsuarioId
JOIN @Escenario e ON e.Cedula = u.Cedula
WHERE r.FechaEntrada >= DATEADD(HOUR, -16, @Ahora);

INSERT INTO dbo.RegistrosAsistencia (UsuarioId, FechaEntrada, FechaSalida, MedioEntrada, MedioSalida)
SELECT u.Id, DATEADD(MINUTE, -e.EntroHaceMin, @Ahora), DATEADD(MINUTE, -e.SalioHaceMin, @Ahora),
       N'Celular', CASE WHEN e.SalioHaceMin IS NULL THEN NULL ELSE N'Celular' END
FROM @Escenario e JOIN dbo.Usuarios u ON u.Cedula = e.Cedula;
GO
