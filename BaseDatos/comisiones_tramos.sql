/* =============================================================================
   Alimia · Comisión por tramos (Ventas › Quincena › Forma de pago)
   - El porcentaje de la forma de pago vale desde $0. Además, el administrador puede poner tramos: «desde tanto en la
     quincena, tal porcentaje». Se aplica el del tramo más alto que alcance la base de la quincena (lo vendido o lo
     cobrado, según la forma), sobre toda la base.
   - Al pagar, LiquidacionesComision.Porcentaje guarda el porcentaje que se aplicó.
   Va después de comisiones.sql. Se puede volver a ejecutar sin riesgo: solo crea lo que falta.
   ============================================================================= */
USE Alimia;
GO

IF OBJECT_ID('dbo.ComisionesTramos') IS NULL
BEGIN
    CREATE TABLE dbo.ComisionesTramos (
        UsuarioVendedorId  INT            NOT NULL,
        Desde              DECIMAL(14,2)  NOT NULL,   -- base mínima de la quincena para este porcentaje
        Porcentaje         DECIMAL(5,2)   NOT NULL,
        CONSTRAINT PK_ComisionesTramos                       PRIMARY KEY (UsuarioVendedorId, Desde),
        CONSTRAINT FK_ComisionesTramos_ComisionesVendedores  FOREIGN KEY (UsuarioVendedorId)
            REFERENCES dbo.ComisionesVendedores(UsuarioVendedorId) ON DELETE CASCADE,
        CONSTRAINT CK_ComisionesTramos_Desde                 CHECK (Desde > 0),
        CONSTRAINT CK_ComisionesTramos_Porcentaje            CHECK (Porcentaje BETWEEN 0 AND 100)
    );
END
GO
