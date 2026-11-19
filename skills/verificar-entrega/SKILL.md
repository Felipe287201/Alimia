---
name: verificar-entrega
description: Lista de verificación obligatoria antes de dar por terminado cualquier cambio en Alimia: compilar, revisar JS, versión de recursos, seguridad, código limpio y prueba.
---

# Verificar antes de entregar (Alimia)

Recorrer todos los puntos. Si alguno falla, corregirlo; si no se puede, decirlo claramente en la respuesta.

## 1. Compilar

`dotnet build` dentro de `Alimia.Api`: **0 errores y 0 advertencias**.
Si Visual Studio tiene la app abierta (archivos bloqueados), compilar con `-o` a otra carpeta.

## 2. JavaScript

`node --check <archivo>.js` en cada JS modificado.

## 3. Versión de recursos

Todo CSS o JS nuevo se enlaza en su vista con `asp-append-version="true"`: la versión cambia sola con el archivo.
No hay valor que subir a mano.

## 4. Seguridad

- Toda página y toda acción nueva que modifica datos tiene `[Authorize(Policy = Politicas....)]`.
- Formularios MVC con `[AutoValidateAntiforgeryToken]` (y `asp-antiforgery="true"` si el `<form>` lleva `action`).
- El HTML con datos del servidor lo pinta Razor (vista o parcial), no el JS con `innerHTML`.
- Sin scripts en línea, `onclick=""` ni `confirm()` (usar `preguntar()`).
- Contraseñas solo con `Claves.Cifrar` / `Claves.Verificar`; nada sensible en logs.
- Sin secretos en `appsettings.json` (van en secretos de usuario).
- Páginas solo para un rol: con la política del rol en su controlador MVC.
- Archivos subidos: validados por contenido.

## 5. Código limpio (`ESTANDARES.md` §11)

- Controlador sin lógica; lógica en el servicio; reglas en clases propias.
- Nombres completos en español; sin abreviaturas.
- Sin números ni textos mágicos.
- Sin duplicados: si algo se repite, a `Comun/`, `Seguridad/` o `comun.js`. Validar, paginar y abrir ventanas solo con
  los componentes comunes (`data-validar`, `_Paginacion` + `paginar`, `abrirVentana`).
- Sin código comentado, archivos, parámetros ni rutas sin uso.

## 6. Base de datos

- Scripts nuevos re-ejecutables y con encabezado.
- Probado contra la base de prueba, **nunca** contra `Alimia`.

## 7. Prueba de punta a punta

- Ejecutar la app (`dotnet run` → `http://localhost:5263/autenticacion/login`).
- Probar el flujo con un rol que **sí** tiene permiso y con uno que **no**.
- Revisar en 360 px y en computador, tema claro y oscuro.
- Si no se puede ejecutar aquí, dar los pasos exactos para que el dueño lo pruebe.

## 8. Documentación

Si cambió la estructura, un comando o un patrón: actualizar `CLAUDE.md` y/o `ESTANDARES.md` en el mismo cambio.

## 9. Respuesta

Breve: qué se hizo, archivos tocados, cómo probarlo y cualquier punto de esta lista que no se pudo cumplir.
