/* =============================================================================
   Alimia · Resultados (estado de resultados e inventario valorizado)
   - Opción «Resultados» del menú: se da por perfil en Accesos por perfil. Al principio no se le da a nadie (la ven
     el administrador y el desarrollador).
   - No crea tablas: todo sale de las ventas, las planillas, los movimientos de inventario y de producto terminado,
     la caja y las comisiones pagadas.
   Va después de comisiones.sql. Se puede volver a ejecutar sin riesgo: solo cambia lo que falta.
   ============================================================================= */
USE Alimia;
GO

/* ---------------------------------------------------------------- Opción del menú
   En una base nueva RolesModulos la crea accesos_perfiles.sql (ya con «resultados»). */
IF OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints
                   WHERE name = 'CK_RolesModulos_Modulo' AND definition LIKE '%resultados%')
    ALTER TABLE dbo.RolesModulos DROP CONSTRAINT CK_RolesModulos_Modulo;
GO
IF OBJECT_ID('dbo.RolesModulos') IS NOT NULL AND OBJECT_ID('dbo.CK_RolesModulos_Modulo') IS NULL
    ALTER TABLE dbo.RolesModulos ADD CONSTRAINT CK_RolesModulos_Modulo
        CHECK (Modulo IN ('productos', 'registro', 'produccion', 'ventas', 'clientes', 'caja', 'resultados', 'asistencia'));
GO
