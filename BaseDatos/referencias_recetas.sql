/* =============================================================================
   Alimia · Referencias y recetas
   - Referencia: lo que la empresa produce y vende (arepa, empanada, combo…), con su precio de venta.
   - Receta: qué insumos lleva y cuánto de cada uno (en la unidad de medida del insumo) para preparar un lote
     que rinde «Rendimiento» unidades. El costo de una unidad se calcula con el costo de hoy de cada insumo.
   Va después de proveedores_precios.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

IF OBJECT_ID('dbo.Referencias') IS NULL
BEGIN
    CREATE TABLE dbo.Referencias (
        Id                 INT IDENTITY(1,1) NOT NULL,
        Codigo             VARCHAR(20)       NOT NULL,
        Nombre             NVARCHAR(120)     NOT NULL,
        Descripcion        NVARCHAR(500)     NULL,
        PrecioVenta        DECIMAL(12,2)     NOT NULL,   -- precio base de una unidad
        PesoGramos         DECIMAL(12,2)     NULL,       -- peso de una unidad, si se controla
        Rendimiento        DECIMAL(12,2)     NOT NULL CONSTRAINT DF_Referencias_Rendimiento DEFAULT 1,   -- unidades que salen de la receta
        FechaCreacion      DATETIME2         NOT NULL CONSTRAINT DF_Referencias_FechaCreacion DEFAULT SYSDATETIME(),
        FechaModificacion  DATETIME2         NULL,
        Activo             BIT               NOT NULL CONSTRAINT DF_Referencias_Activo DEFAULT 1,
        CONSTRAINT PK_Referencias              PRIMARY KEY (Id),
        CONSTRAINT UQ_Referencias_Codigo       UNIQUE (Codigo),
        CONSTRAINT CK_Referencias_PrecioVenta  CHECK (PrecioVenta >= 0),
        CONSTRAINT CK_Referencias_PesoGramos   CHECK (PesoGramos > 0),
        CONSTRAINT CK_Referencias_Rendimiento  CHECK (Rendimiento > 0)
    );
END
GO

IF OBJECT_ID('dbo.RecetasInsumos') IS NULL
BEGIN
    CREATE TABLE dbo.RecetasInsumos (
        ReferenciaId  INT            NOT NULL,
        ProductoId    INT            NOT NULL,   -- el insumo
        Cantidad      DECIMAL(12,4)  NOT NULL,   -- en la unidad de medida del insumo, para todo el lote
        CONSTRAINT PK_RecetasInsumos              PRIMARY KEY (ReferenciaId, ProductoId),
        CONSTRAINT FK_RecetasInsumos_Referencias  FOREIGN KEY (ReferenciaId) REFERENCES dbo.Referencias(Id),
        CONSTRAINT FK_RecetasInsumos_Productos    FOREIGN KEY (ProductoId)   REFERENCES dbo.Productos(Id),
        CONSTRAINT CK_RecetasInsumos_Cantidad     CHECK (Cantidad > 0)
    );
    CREATE INDEX IX_RecetasInsumos_ProductoId ON dbo.RecetasInsumos(ProductoId);
END
GO
