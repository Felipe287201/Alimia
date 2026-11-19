---
name: revisar-pantalla
description: Analizar y corregir un problema visual de Alimia a partir de una captura o descripción: causa primero, prever otros anchos y datos, y arreglar sin crear otro problema.
---

# Revisar y corregir una pantalla de Alimia

No tocar código hasta terminar los pasos 1 a 3.

## 1. Qué se ve mal

Decir en una o dos líneas, concretas: qué elemento, qué se ve y qué debería verse.
Si la captura no deja claro qué molesta, preguntar con opciones cortas.

## 2. Por qué pasa (causa)

- Ubicar la vista (`Views/<Opcion>/Index.cshtml` y sus parciales `_*.cshtml`), su script (`wwwroot/js/paginas/`) y las reglas de
  `css/app.css` que la afectan.
- Encontrar la regla o el dato que lo provoca: clase de Bootstrap, regla de `app.css`, *container query*
  (`tabla-apilable` bajo 640 px, `tabla-ancha` bajo 896 px), menú lateral fijo o contraído, texto largo, muchos o pocos datos.
- Arreglar la causa, no el síntoma.

## 3. Prever el cambio

Antes de aplicarlo, revisar cómo queda en:
- Anchos: 360 px (celular), 768 px (tablet), 992 px y ≥ 1200 px (menú fijo y menú contraído a íconos).
- Tema claro y oscuro.
- Con pocos datos, muchos datos y textos largos.

Si el arreglo crea otro problema en alguno de esos casos (huecos, desbordes, saltos de alto), buscar otro.
Si hay dos arreglos razonables con resultados visibles distintos, proponerlos en una línea cada uno y esperar.

## 4. Arreglar, en este orden de preferencia

1. Una clase de Bootstrap que ya resuelva el caso.
2. Una clase existente de `app.css`.
3. Una regla nueva en `app.css`, en su sección, con variables de Bootstrap (`var(--bs-...)`).

Nunca: colores hex sueltos en el HTML, `style=""` para maquillar, alturas fijas para igualar tarjetas,
`-lg`, `text-warning`/`text-info` sobre fondo claro, ni scripts en línea.

## 5. Cerrar

- Si hay navegador disponible, comprobar en 360 px y en computador; si no, decir exactamente cómo probarlo.
- Responder breve: causa (una línea), qué se cambió, archivos y cómo probarlo.
