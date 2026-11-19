/* =========================================================
   ALIMIA - Modelo de base de datos (SQL Server)

   CONVENCIONES DE NOMBRES
   - Idioma: español en todo el modelo.
   - Tablas: plural, PascalCase (Productos, MovimientosInventario).
   - Columnas: singular, PascalCase (StockActual).
   - Llave primaria: Id.
   - Llave foránea: [Entidad]Id  (CategoriaId, UnidadMedidaId).
   - Fechas: empiezan por "Fecha" (FechaCreacion, FechaVencimiento).
   - Booleanos: adjetivo (Activo).
   - Restricciones: PK_Tabla, FK_Tabla_TablaReferenciada,
     UQ_Tabla_Columna, CK_Tabla_Columna, IX_Tabla_Columna.
   - Vistas: vw_Descripcion.
   - Procedimientos: usp_VerboEntidad (no usar sp_, está reservado
     para los procedimientos del sistema de SQL Server).
   ========================================================= */

CREATE DATABASE Alimia;
GO
USE Alimia;
GO

/* =========================================================
   CATÁLOGOS
   ========================================================= */

/* Roles: qué puede hacer la persona en el sistema.
   NivelAcceso: a mayor número, más permisos (50 = acceso total). */
CREATE TABLE Roles (
    Id           INT IDENTITY(1,1) NOT NULL,
    Nombre       NVARCHAR(50)      NOT NULL,
    Descripcion  NVARCHAR(200)     NULL,
    NivelAcceso  INT               NOT NULL,
    CONSTRAINT PK_Roles              PRIMARY KEY (Id),
    CONSTRAINT UQ_Roles_Nombre       UNIQUE (Nombre),
    CONSTRAINT UQ_Roles_NivelAcceso  UNIQUE (NivelAcceso),
    CONSTRAINT CK_Roles_NivelAcceso  CHECK (NivelAcceso BETWEEN 1 AND 100)
);

/* Cargos: qué hace la persona en la empresa (gestión humana). */
CREATE TABLE Cargos (
    Id            INT IDENTITY(1,1) NOT NULL,
    Nombre        NVARCHAR(60)      NOT NULL,
    Descripcion   NVARCHAR(200)     NULL,
    RolSugeridoId INT               NULL,    -- rol que se propone al crear un usuario con este cargo
    Activo        BIT               NOT NULL DEFAULT 1,
    CONSTRAINT PK_Cargos         PRIMARY KEY (Id),
    CONSTRAINT UQ_Cargos_Nombre  UNIQUE (Nombre),
    CONSTRAINT FK_Cargos_Roles   FOREIGN KEY (RolSugeridoId) REFERENCES Roles(Id)
);

CREATE TABLE Categorias (
    Id      INT IDENTITY(1,1) NOT NULL,
    Nombre  NVARCHAR(60)      NOT NULL,
    Activo  BIT               NOT NULL DEFAULT 1,
    CONSTRAINT PK_Categorias         PRIMARY KEY (Id),
    CONSTRAINT UQ_Categorias_Nombre  UNIQUE (Nombre)
);

CREATE TABLE UnidadesMedida (
    Id           INT IDENTITY(1,1) NOT NULL,
    Abreviatura  VARCHAR(10)       NOT NULL,   -- kg
    Nombre       NVARCHAR(40)      NOT NULL,   -- Kilogramo
    CONSTRAINT PK_UnidadesMedida              PRIMARY KEY (Id),
    CONSTRAINT UQ_UnidadesMedida_Abreviatura  UNIQUE (Abreviatura),
    CONSTRAINT UQ_UnidadesMedida_Nombre       UNIQUE (Nombre)
);

/* =========================================================
   PERSONAS
   ========================================================= */

/* Usuarios: datos del trabajador + cuenta de acceso.
   El login usa Cedula + clave. */
CREATE TABLE Usuarios (
    Id                  INT IDENTITY(1,1) NOT NULL,
    Cedula              VARCHAR(20)       NOT NULL,
    Nombres             NVARCHAR(80)      NOT NULL,
    Apellidos           NVARCHAR(80)      NOT NULL,
    CargoId             INT               NOT NULL,
    RolId               INT               NOT NULL,
    Telefono            VARCHAR(20)       NULL,
    CorreoElectronico   VARCHAR(120)      NULL,
    ClaveHash           VARCHAR(255)      NOT NULL,   -- nunca guardar la clave en texto plano
    FechaIngreso        DATE              NOT NULL,   -- ingreso a la empresa
    FechaUltimoAcceso   DATETIME2         NULL,       -- último login
    FechaCreacion       DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    Activo              BIT               NOT NULL DEFAULT 1,
    CONSTRAINT PK_Usuarios         PRIMARY KEY (Id),
    CONSTRAINT UQ_Usuarios_Cedula  UNIQUE (Cedula),
    CONSTRAINT FK_Usuarios_Cargos  FOREIGN KEY (CargoId) REFERENCES Cargos(Id),
    CONSTRAINT FK_Usuarios_Roles   FOREIGN KEY (RolId)   REFERENCES Roles(Id)
);

CREATE TABLE Proveedores (
    Id                 INT IDENTITY(1,1) NOT NULL,
    Nit                VARCHAR(20)       NOT NULL,
    Nombre             NVARCHAR(120)     NOT NULL,
    NombreContacto     NVARCHAR(100)     NULL,
    Telefono           VARCHAR(20)       NULL,
    CorreoElectronico  VARCHAR(120)      NULL,
    Direccion          NVARCHAR(150)     NULL,
    Activo             BIT               NOT NULL DEFAULT 1,
    CONSTRAINT PK_Proveedores      PRIMARY KEY (Id),
    CONSTRAINT UQ_Proveedores_Nit  UNIQUE (Nit)
);

/* =========================================================
   INVENTARIO
   ========================================================= */

CREATE TABLE Productos (
    Id                  INT IDENTITY(1,1) NOT NULL,
    Codigo              VARCHAR(20)       NOT NULL,   -- SKU, ej: CAF-001
    Nombre              NVARCHAR(120)     NOT NULL,
    Descripcion         NVARCHAR(500)     NULL,
    CategoriaId         INT               NOT NULL,
    UnidadMedidaId      INT               NOT NULL,
    PrecioCompra        DECIMAL(12,2)     NOT NULL,
    StockActual         DECIMAL(12,2)     NOT NULL DEFAULT 0,
    StockMinimo         DECIMAL(12,2)     NOT NULL DEFAULT 0,   -- por debajo: "Por agotarse"
    Ubicacion           NVARCHAR(30)      NULL,                 -- ej: Estante A-03
    UrlImagen           VARCHAR(300)      NULL,
    FechaVencimiento    DATE              NULL,                 -- cercana: "Por vencer"
    FechaCreacion       DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    FechaModificacion   DATETIME2         NULL,
    Activo              BIT               NOT NULL DEFAULT 1,
    CONSTRAINT PK_Productos                 PRIMARY KEY (Id),
    CONSTRAINT UQ_Productos_Codigo          UNIQUE (Codigo),
    CONSTRAINT CK_Productos_PrecioCompra    CHECK (PrecioCompra >= 0),
    CONSTRAINT CK_Productos_StockActual     CHECK (StockActual >= 0),
    CONSTRAINT CK_Productos_StockMinimo     CHECK (StockMinimo >= 0),
    CONSTRAINT FK_Productos_Categorias      FOREIGN KEY (CategoriaId)    REFERENCES Categorias(Id),
    CONSTRAINT FK_Productos_UnidadesMedida  FOREIGN KEY (UnidadMedidaId) REFERENCES UnidadesMedida(Id)
);

/* Relación muchos a muchos: un producto tiene varios proveedores
   y un proveedor surte varios productos. */
CREATE TABLE ProductosProveedores (
    ProductoId   INT NOT NULL,
    ProveedorId  INT NOT NULL,
    CONSTRAINT PK_ProductosProveedores              PRIMARY KEY (ProductoId, ProveedorId),
    CONSTRAINT FK_ProductosProveedores_Productos    FOREIGN KEY (ProductoId)  REFERENCES Productos(Id),
    CONSTRAINT FK_ProductosProveedores_Proveedores  FOREIGN KEY (ProveedorId) REFERENCES Proveedores(Id)
);

/* =========================================================
   OPERACIÓN
   ========================================================= */

/* Pedidos a proveedores (botón "Pedir" y "Pedidos por confirmar").
   Estado es lógica del sistema, por eso es un CHECK y no un catálogo. */
CREATE TABLE Pedidos (
    Id                 INT IDENTITY(1,1) NOT NULL,
    ProductoId         INT               NOT NULL,
    ProveedorId        INT               NOT NULL,
    Cantidad           DECIMAL(12,2)     NOT NULL,
    Estado             VARCHAR(20)       NOT NULL DEFAULT 'Pendiente',
    FechaPedido        DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    FechaRecepcion     DATETIME2         NULL,
    UsuarioRegistroId  INT               NOT NULL,   -- quién hizo el pedido
    CONSTRAINT PK_Pedidos              PRIMARY KEY (Id),
    CONSTRAINT CK_Pedidos_Cantidad     CHECK (Cantidad > 0),
    CONSTRAINT CK_Pedidos_Estado       CHECK (Estado IN ('Pendiente', 'Recibido', 'Cancelado')),
    CONSTRAINT FK_Pedidos_Productos    FOREIGN KEY (ProductoId)        REFERENCES Productos(Id),
    CONSTRAINT FK_Pedidos_Proveedores  FOREIGN KEY (ProveedorId)       REFERENCES Proveedores(Id),
    CONSTRAINT FK_Pedidos_Usuarios     FOREIGN KEY (UsuarioRegistroId) REFERENCES Usuarios(Id)
);

/* Historial de entradas y salidas (gráfica de Consumo). */
CREATE TABLE MovimientosInventario (
    Id                 INT IDENTITY(1,1) NOT NULL,
    ProductoId         INT               NOT NULL,
    Tipo               VARCHAR(10)       NOT NULL,
    Cantidad           DECIMAL(12,2)     NOT NULL,
    FechaMovimiento    DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    PedidoId           INT               NULL,       -- si la entrada vino de un pedido
    UsuarioRegistroId  INT               NOT NULL,   -- quién registró el movimiento
    CONSTRAINT PK_MovimientosInventario            PRIMARY KEY (Id),
    CONSTRAINT CK_MovimientosInventario_Tipo       CHECK (Tipo IN ('Entrada', 'Salida')),
    CONSTRAINT CK_MovimientosInventario_Cantidad   CHECK (Cantidad > 0),
    CONSTRAINT FK_MovimientosInventario_Productos  FOREIGN KEY (ProductoId)        REFERENCES Productos(Id),
    CONSTRAINT FK_MovimientosInventario_Pedidos    FOREIGN KEY (PedidoId)          REFERENCES Pedidos(Id),
    CONSTRAINT FK_MovimientosInventario_Usuarios   FOREIGN KEY (UsuarioRegistroId) REFERENCES Usuarios(Id)
);

/* =========================================================
   ÍNDICES (llaves foráneas y búsquedas frecuentes)
   ========================================================= */
CREATE INDEX IX_Usuarios_CargoId                         ON Usuarios(CargoId);
CREATE INDEX IX_Usuarios_RolId                           ON Usuarios(RolId);
CREATE INDEX IX_Productos_CategoriaId                    ON Productos(CategoriaId);
CREATE INDEX IX_Pedidos_Estado                           ON Pedidos(Estado);
CREATE INDEX IX_MovimientosInventario_ProductoId_Fecha   ON MovimientosInventario(ProductoId, FechaMovimiento);
GO

/* =========================================================
   VISTA: productos con su estado de inventario
   (tarjetas Agotado / Por agotarse / Por vencer).
   El estado se calcula, no se guarda.
   ========================================================= */
CREATE VIEW vw_ProductosEstadoInventario AS
SELECT
    p.Id,
    p.Codigo,
    p.Nombre,
    c.Nombre         AS Categoria,
    p.StockActual,
    p.StockMinimo,
    um.Abreviatura   AS UnidadMedida,
    p.FechaVencimiento,
    CASE
        WHEN p.StockActual = 0 THEN 'Agotado'
        WHEN p.FechaVencimiento <= DATEADD(DAY, 3, CAST(GETDATE() AS DATE)) THEN 'Por vencer'
        WHEN p.StockActual <= p.StockMinimo THEN 'Por agotarse'
        ELSE 'Normal'
    END AS EstadoInventario
FROM Productos p
INNER JOIN Categorias     c  ON c.Id  = p.CategoriaId
INNER JOIN UnidadesMedida um ON um.Id = p.UnidadMedidaId
WHERE p.Activo = 1;
GO

/* =========================================================
   PROCEDIMIENTO: confirmar la llegada de un pedido
   (botón "Confirmar llegada"). Transacción: o se hace todo, o nada.
   ========================================================= */
CREATE PROCEDURE usp_ConfirmarLlegadaPedido
    @PedidoId           INT,
    @UsuarioRegistroId  INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @ProductoId INT, @Cantidad DECIMAL(12,2);

        SELECT @ProductoId = ProductoId, @Cantidad = Cantidad
        FROM Pedidos
        WHERE Id = @PedidoId AND Estado = 'Pendiente';

        IF @ProductoId IS NULL
            THROW 50001, 'El pedido no existe o ya fue procesado.', 1;

        UPDATE Pedidos
        SET Estado = 'Recibido', FechaRecepcion = SYSDATETIME()
        WHERE Id = @PedidoId;

        UPDATE Productos
        SET StockActual = StockActual + @Cantidad,
            FechaModificacion = SYSDATETIME()
        WHERE Id = @ProductoId;

        INSERT INTO MovimientosInventario (ProductoId, Tipo, Cantidad, PedidoId, UsuarioRegistroId)
        VALUES (@ProductoId, 'Entrada', @Cantidad, @PedidoId, @UsuarioRegistroId);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

/* =========================================================
   DATOS DE PRUEBA (tomados del diseño)
   ========================================================= */
INSERT INTO Roles (Nombre, Descripcion, NivelAcceso)
VALUES
(N'Administrador', N'Acceso total al sistema',                   50),   -- Id 1
(N'Inventario',    N'Gestiona productos, pedidos y proveedores', 30),   -- Id 2
(N'Consulta',      N'Solo puede ver información',                10);   -- Id 3

INSERT INTO Cargos (Nombre, Descripcion, RolSugeridoId)
VALUES
(N'Administrador(a)',   N'Dirige la operación del negocio', 1),   -- Id 1
(N'Auxiliar de bodega', N'Recibe y organiza el inventario', 2),   -- Id 2
(N'Cocinero(a)',        N'Usa los insumos en producción',   3);   -- Id 3

INSERT INTO Categorias (Nombre)
VALUES (N'Café y té'), (N'Alimentos'), (N'Lácteos'), (N'Aceites'), (N'Carnes');   -- Id 1 a 5

INSERT INTO UnidadesMedida (Abreviatura, Nombre)
VALUES ('und', N'Unidad'), ('kg', N'Kilogramo'), ('L', N'Litro');   -- Id 1 a 3

INSERT INTO Usuarios (Cedula, Nombres, Apellidos, CargoId, RolId, Telefono, ClaveHash, FechaIngreso)
VALUES
('1000000000', N'Laura',  N'Gómez', 1, 1, '3001112233', 'CAMBIAR_POR_HASH', '2024-02-01'),
('1000000001', N'Carlos', N'Ruiz',  2, 2, '3004445566', 'CAMBIAR_POR_HASH', '2025-06-15');

INSERT INTO Proveedores (Nit, Nombre, NombreContacto, Telefono)
VALUES
('900123456-1', N'Lácteos del Valle',    N'Andrés Pérez', '3105559142'),
('900654321-2', N'Distribuidora Andina', N'Marta López',  '3155559176');

INSERT INTO Productos (Codigo, Nombre, Descripcion, CategoriaId, UnidadMedidaId, PrecioCompra, StockActual, StockMinimo, Ubicacion, FechaVencimiento)
VALUES
('CAF-001', N'Café de especialidad 250 g', N'Café de origen tostado medio.', 1, 1, 185000, 42,  10, N'Estante A-03', NULL),
('ALI-001', N'Harina de maíz',             NULL, 2, 2,   4500,  0,    5, NULL, NULL),
('ALI-002', N'Sal refinada',               NULL, 2, 2,   2000,  0,    3, NULL, NULL),
('ACE-001', N'Aceite vegetal',             NULL, 4, 3,   9800,  4.5,  5, NULL, NULL),
('LAC-001', N'Queso campesino',            NULL, 3, 2,  18000,  2.5,  3, NULL, DATEADD(DAY, 2, CAST(GETDATE() AS DATE))),
('CAR-001', N'Pollo',                      NULL, 5, 2,  14000,  6,    2, NULL, DATEADD(DAY, 3, CAST(GETDATE() AS DATE)));

INSERT INTO ProductosProveedores (ProductoId, ProveedorId)
VALUES (5, 1), (5, 2), (4, 2), (2, 2);

INSERT INTO Pedidos (ProductoId, ProveedorId, Cantidad, UsuarioRegistroId)
VALUES (4, 2, 3, 1), (5, 1, 8, 1);
GO

/* =========================================================
   CONSULTAS DE PRUEBA
   ========================================================= */

-- Tarjetas de inventario
SELECT * FROM vw_ProductosEstadoInventario;

-- Login: usuario por cédula con su cargo, rol y nivel de acceso
SELECT u.Id, u.Cedula, u.Nombres, u.Apellidos, u.ClaveHash,
       c.Nombre AS Cargo, r.Nombre AS Rol, r.NivelAcceso
FROM Usuarios u
INNER JOIN Cargos c ON c.Id = u.CargoId
INNER JOIN Roles  r ON r.Id = u.RolId
WHERE u.Cedula = '1000000000' AND u.Activo = 1;

-- Desplegable de cargos con su rol sugerido (LEFT JOIN: el rol sugerido es opcional)
SELECT c.Id, c.Nombre AS Cargo, c.RolSugeridoId, r.Nombre AS RolSugerido
FROM Cargos c
LEFT JOIN Roles r ON r.Id = c.RolSugeridoId
WHERE c.Activo = 1;

-- Usuarios con permiso para confirmar pedidos (nivel 30 o más)
SELECT u.Nombres, u.Apellidos, r.Nombre AS Rol, r.NivelAcceso
FROM Usuarios u
INNER JOIN Roles r ON r.Id = u.RolId
WHERE r.NivelAcceso >= 30 AND u.Activo = 1;

-- Confirmar la llegada del pedido 1 y ver el cambio de stock
-- EXEC usp_ConfirmarLlegadaPedido @PedidoId = 1, @UsuarioRegistroId = 1;
-- SELECT * FROM vw_ProductosEstadoInventario;
