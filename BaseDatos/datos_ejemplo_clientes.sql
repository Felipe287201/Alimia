/* =============================================================================
   Alimia · Datos de ejemplo: listas de precios y clientes (basado en la planilla de contabilidad)
   Restaurantes con 20 % de descuento, distribuidores con 10 % y un precio especial, y algunos clientes.
   Todo lo de ejemplo empieza por «EJ-». BORRARLO ANTES DE ENTREGAR AL CLIENTE (al final está cómo).
   Va después de clientes.sql y datos_ejemplo_referencias.sql. Se puede volver a ejecutar: no duplica nada.
   ============================================================================= */
USE Alimia;
GO
-- El índice único con filtro (NIT o cédula) lo exige; sqlcmd lo trae apagado.
SET QUOTED_IDENTIFIER ON;
GO

SET NOCOUNT ON;

INSERT INTO ListasPrecios (Nombre, Descuento)
SELECT v.Nombre, v.Descuento
FROM (VALUES (N'EJ-Restaurantes', 20), (N'EJ-Distribuidores', 10)) v(Nombre, Descuento)
WHERE NOT EXISTS (SELECT 1 FROM ListasPrecios l WHERE l.Nombre = v.Nombre);

-- A los distribuidores la rellena de queso les sale a precio especial (no al 10 %).
INSERT INTO ListasPreciosReferencias (ListaPrecioId, ReferenciaId, Precio)
SELECT l.Id, r.Id, v.Precio
FROM (VALUES (N'EJ-Distribuidores', 'EJ-RQ5', 5100)) v(Lista, Referencia, Precio)
JOIN ListasPrecios l ON l.Nombre = v.Lista
JOIN Referencias r ON r.Codigo = v.Referencia
WHERE NOT EXISTS (SELECT 1 FROM ListasPreciosReferencias x WHERE x.ListaPrecioId = l.Id AND x.ReferenciaId = r.Id);

INSERT INTO Clientes (Nombre, Documento, NombreContacto, Telefono, Direccion, ListaPrecioId)
SELECT v.Nombre, v.Documento, v.Contacto, v.Telefono, v.Direccion, l.Id
FROM (VALUES
    (N'EJ-Restaurante La Esquina', 'EJ-900200001', N'Sonia Ruiz',  '3002000001', N'Calle 10 # 5-20',  N'EJ-Restaurantes'),
    (N'EJ-Asadero El Fogón',       'EJ-900200002', N'Jorge Peña',  '3002000002', N'Carrera 7 # 12-40', N'EJ-Restaurantes'),
    (N'EJ-Distribuidora Andrés',   'EJ-1010000001', NULL,          '3002000003', NULL,                 N'EJ-Distribuidores'),
    (N'EJ-Tienda Don Luis',        NULL,           N'Luis Mora',   '3002000004', N'Calle 3 # 8-15',   NULL)
) v(Nombre, Documento, Contacto, Telefono, Direccion, Lista)
LEFT JOIN ListasPrecios l ON l.Nombre = v.Lista
WHERE NOT EXISTS (SELECT 1 FROM Clientes c WHERE c.Nombre = v.Nombre);
GO

/* ---------------------------------------------------------------- Para borrar los datos de ejemplo
-- Antes, borra los de datos_ejemplo_ventas.sql (sus ventas usan estos clientes).
DELETE FROM Clientes WHERE Nombre LIKE 'EJ-%';
DELETE x FROM ListasPreciosReferencias x JOIN ListasPrecios l ON l.Id = x.ListaPrecioId WHERE l.Nombre LIKE 'EJ-%';
DELETE FROM ListasPrecios WHERE Nombre LIKE 'EJ-%';
*/
