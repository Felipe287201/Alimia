/* =============================================================================
   Alimia · Imágenes de los insumos (subidas desde el equipo)
   Ejecutar sobre la base Alimia. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   Productos.UrlImagen se conserva: apunta a /api/productos/{id}/imagen cuando el insumo tiene foto.
   ============================================================================= */
USE Alimia;
GO

IF OBJECT_ID('dbo.ProductoImagenes') IS NULL
BEGIN
    CREATE TABLE dbo.ProductoImagenes (
        ProductoId         INT            NOT NULL,
        Imagen             VARBINARY(MAX) NOT NULL,
        TipoContenido      VARCHAR(50)    NOT NULL,
        FechaActualizacion DATETIME2      NOT NULL CONSTRAINT DF_ProductoImagenes_FechaActualizacion DEFAULT SYSDATETIME(),
        CONSTRAINT PK_ProductoImagenes PRIMARY KEY (ProductoId),
        CONSTRAINT FK_ProductoImagenes_Productos FOREIGN KEY (ProductoId) REFERENCES Productos(Id),
        CONSTRAINT CK_ProductoImagenes_Tipo CHECK (TipoContenido IN ('image/png', 'image/jpeg'))
    );
END
GO
