/* =============================================================================
   Alimia · Membresía mensual de cada empresa
   - Empresas.MembresiaHasta: último día pagado. Al día siguiente nadie de la empresa puede usar Alimia (ve el letrero de
     membresía vencida) hasta que el Desarrollador pulse «Renovar» en Administración › Empresas. NULL = sin vencimiento.
   A las empresas que ya existen les pone el próximo día en que cumplen mes desde que se registraron: ninguna queda
   bloqueada al publicar. Solo la primera vez: después no cambia ninguna fecha.
   Va después de clave_cobro.sql y ANTES de publicar la versión que la usa. Se puede volver a ejecutar sin riesgo.
   ============================================================================= */
USE Alimia;
GO

IF COL_LENGTH('dbo.Empresas', 'MembresiaHasta') IS NULL
BEGIN
    ALTER TABLE dbo.Empresas ADD MembresiaHasta DATE NULL;
    -- Aparte: la columna aún no existe cuando SQL Server revisa este bloque.
    EXEC (N'
        DECLARE @Hoy DATE = SYSDATETIME();
        UPDATE e SET MembresiaHasta = DATEADD(MONTH, m.Meses + CASE WHEN DATEADD(MONTH, m.Meses, r.Dia) > @Hoy THEN 0 ELSE 1 END, r.Dia)
        FROM dbo.Empresas e
        CROSS APPLY (SELECT CAST(e.FechaCreacion AS DATE) AS Dia) r
        CROSS APPLY (SELECT DATEDIFF(MONTH, r.Dia, @Hoy) AS Meses) m;');
END
GO
