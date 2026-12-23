# Alimia · Estándares de diseño y desarrollo

Guía única de cómo se ve y cómo se construye Alimia. Si algo nuevo no encaja aquí, primero se
actualiza este documento y luego el código.

---

## 1. Principios

1. **Bootstrap primero.** Todo componente visual sale de Bootstrap 5.3 (grilla, tarjetas, formularios,
   botones, alertas, modales, insignias, tablas, menús). No se crean estilos propios para algo que
   Bootstrap ya resuelve.
2. **Adaptable siempre.** Cada pantalla debe funcionar en celular (360 px), tablet (768 px) y
   computador (≥ 992 px). Se diseña primero para celular.
3. **Una sola fuente de color.** Los colores se usan con las clases y variables de Bootstrap
   (`text-danger`, `bg-primary-subtle`, `var(--bs-primary)`), nunca con valores hex sueltos en el HTML.
4. **Funciona sin internet.** Nada se carga desde CDN: librerías, iconos y fuentes son locales.
5. **Seguro por defecto.** Nada de scripts en línea ni `onclick=""` (lo bloquea la CSP).

---

## 2. Colores

### 2.1 Marca

| Token | Tema claro | Tema oscuro | Uso |
|---|---|---|---|
| `--bs-primary` (naranja Alimia) | `#c4552b` | `#d8693c` | Botón principal, enlaces, elemento activo, marca |
| `--alimia-primario-hover` | `#a9481f` | `#c45a30` | Hover / presionado del botón principal |
| `--bs-primary-bg-subtle` | `#f3ddd5` | `#2b1509` | Fondos suaves de selección |
| `--alimia-azul` | `#3c67b5` | `#6f9ce8` | Rol Inventario, ilustraciones de la app autenticadora |

Definidos en `wwwroot/css/app.css` (sección 1).

### 2.2 Colores con significado (de Bootstrap, sin modificar)

| Significado | Clase | Se usa para |
|---|---|---|
| Peligro | `danger` | Agotado, errores, eliminar/desactivar, bloqueado |
| Advertencia | `warning` | Por agotarse, clave temporal, solicitudes pendientes, Bloq Mayús |
| Información | `info` | Por vencer, avisos informativos, franja de passkeys |
| Éxito | `success` | Activo, operación correcta, requisito cumplido, ✔ |
| Secundario | `secondary` | Botones secundarios, textos de apoyo, inactivo |

Variantes según el caso: `text-*` (texto), `text-bg-*` (insignias), `bg-*-subtle` + `border-*-subtle`
(tarjetas de alerta), `btn-*` / `btn-outline-*` (botones), `alert-*` (mensajes).

### 2.2b Estados del inventario (tokens propios, contraste AA en ambos temas)

| Estado | Clase | Claro | Oscuro |
|---|---|---|---|
| Agotado | `estado-agotado` | `#b02a37` (6.5:1) | `#ea868f` (6.1:1) |
| Por agotarse | `estado-agotarse` | `#946c00` (4.8:1) | `#ffda6a` (11.4:1) |
| Por vencer | `estado-vencer` | `#3c67b5` (5.5:1) | `#6f9ce8` (5.6:1) |

Uso: `texto-estado` (texto), `tarjeta-estado` (franja izquierda de 4 px), `insignia-estado` (insignia suave), `punto`.
**No usar** `text-warning` ni `text-info` sobre fondos claros: el amarillo (1.6:1) y el celeste (2.0:1) no se leen.

### 2.2c Reglas para no saturar de color

1. El color solo comunica **significado** (estado, peligro); lo demás es neutro.
2. **Una sola acción principal sólida** (`btn-primary`) por pantalla; las acciones repetidas en listas van con contorno (`btn-outline-*`).
3. Las tarjetas de estado son **blancas con una franja de color**, no con fondo de color completo.
4. Las acciones destructivas repetidas (desactivar en cada fila) van **neutras** (`btn-outline-secondary boton-borrar`)
   y se ponen rojas solo al pasar el mouse.
5. Los enlaces secundarios («Ver todos») van en gris (`link-secondary`).

### 2.2d Colores de las prendas (Punto de venta)

Cada tienda crea sus colores (nombre y tono) en Punto de venta › Entrada › Colores (tabla `ColoresPrenda`) y las
prendas los escogen de esa lista. Es la **única excepción** a «nada de hex en el HTML»: el tono es un dato de la
tienda, validado como `#rrggbb` (`Colores.PatronTono`), y llega en `style="--color-prenda:…"`. Al crear un color, el
tono se escoge primero en la paleta de `Colores.Sugeridos` (círculos `circulo-escoger`) o en «Otro» (selector del navegador). Se pinta con
`circulo-color` (borde gris para que el blanco se vea en ambos temas); si el color no tiene tono, `sin-tono`
(círculo vacío con borde punteado).

### 2.3 Colores por rol (avatar del encabezado)

| Rol | Color |
|---|---|
| Administrador | `--bs-primary` (naranja) |
| Inventario | `--alimia-azul` |
| Consulta | `--bs-success` (verde) |

### 2.4 Superficies

| Elemento | Clase |
|---|---|
| Fondo de páginas internas | `fondo-pagina` en `<body>` (`#eef0f3` claro / `#17191c` oscuro: más gris que las tarjetas) |
| Tablas de datos | `table table-hover align-middle tabla-datos` (encabezado sombreado, títulos pequeños en mayúscula) |
| Filas de un mismo tiquete (Ventas del día) | `tiquete-agrupado` y, en el siguiente grupo, además `tiquete-alterno` (franja y fondo suave, azul o naranja) |
| Columnas numéricas (cantidades, precios) | `celda-numero` en `<th>` y `<td>` (a la derecha, dígitos de ancho fijo) |
| Tarjetas, encabezado, menú | `bg-body` (por defecto en `.card`) |
| Recuadros dentro de tarjetas | `bg-body-tertiary border rounded` |
| Texto de apoyo | `text-body-secondary` |

---

## 3. Tipografía

**Fuente:** la del sistema operativo (pila de Bootstrap): `system-ui, -apple-system, "Segoe UI", Roboto,
"Helvetica Neue", "Noto Sans", "Liberation Sans", Arial, sans-serif`. No se cargan fuentes externas.
**Monoespaciada** (códigos, claves): `var(--bs-font-monospace)` / clase `font-monospace`.

| Uso | Etiqueta + clase | Tamaño |
|---|---|---|
| Título de página interna | `<h1 class="h3">` | 1.75 rem (28 px) |
| Título de pantalla de acceso | `<h1 class="h5">` | 1.25 rem (20 px) |
| Título de tarjeta | `<h2 class="h6 fw-semibold card-title">` | 1 rem (16 px), igual en todas las tarjetas |
| Subtítulo dentro de tarjeta | `<h3 class="h6">` | 1 rem (16 px) |
| Texto normal | — | 1 rem (16 px) |
| Etiqueta de campo | `form-label small fw-semibold` | 0.875 rem (14 px) |
| Texto de apoyo / ayudas | `small text-body-secondary` o `form-text` | 0.875 rem (14 px) |
| Insignias | `badge` | 0.75 em |

Pesos: normal (400), `fw-semibold` (600) para etiquetas y nombres, `fw-bold` (700) solo para la marca.
No usar `display-*` ni tamaños mayores a `h3` dentro de la aplicación.

---

## 4. Tamaños de controles

| Control | Tamaño estándar | Excepción |
|---|---|---|
| **Todos los botones** | **`btn btn-sm`** (para que no ocupen espacio de más) | El botón pegado a un campo (`input-group`, como el ojo de la contraseña) mide lo mismo que el campo |
| Botón de acción principal | `btn btn-sm btn-primary` | En pantallas de acceso: `btn btn-sm btn-primary w-100` |
| Botón secundario | `btn btn-sm btn-outline-secondary` | — |
| Botón peligroso | `btn btn-sm btn-outline-danger` (o `text-danger` en un menú) | — |
| Campos (`form-control`, `form-select`) | normal | `-sm` cuando comparten fila con botones (barras de búsqueda y filtros) o van dentro de tablas y listas |
| Tamaños grandes (`-lg`) | **No se usan** | — |

Campo de código de 6 dígitos: `form-control campo-codigo` (centrado, 1.25 rem, espaciado entre dígitos).

---

## 5. Espaciado

Escala de Bootstrap: `1` = 0.25 rem · `2` = 0.5 rem · `3` = 1 rem · `4` = 1.5 rem · `5` = 3 rem.

| Caso | Clase |
|---|---|
| Entre campos de un formulario | cada campo en su bloque con `mb-3` |
| Etiqueta → campo | `mb-1` en la etiqueta |
| Entre tarjetas | `gap-4` (columna) o `mb-4` |
| Relleno de página interna | `px-3 px-lg-4 py-3` (igual a la separación de los paneles flotantes) |
| Relleno de tarjeta | `card-body` (por defecto); acceso: `p-3 p-sm-4` |
| Grupos de botones | `d-flex flex-wrap gap-2` |
| Encabezado de la app | `px-3 px-lg-4 py-2 py-lg-3`. A la derecha: botones redondos de **notificaciones** y **tema** (`boton-redondo`), y el **avatar con nombre sin recuadro**, que despliega seguridad y cerrar sesión. No se agregan más botones sueltos; lo nuevo de la cuenta va en el menú del avatar |
| Grillas de campos | `row g-3` |

---

## 6. Bordes, sombras y radios

| Elemento | Valor |
|---|---|
| Radio normal | `var(--bs-border-radius)` (0.375 rem) |
| Radio grande (tarjetas de tabla en celular) | `var(--bs-border-radius-lg)` (0.5 rem) |
| Tarjeta de acceso | 1 rem |
| Chips de filtro | `rounded-pill` |
| Sombra de tarjetas internas | `shadow-sm` |

---

## 7. Diseño adaptable

| Punto de corte | Ancho | Qué cambia |
|---|---|---|
| `sm` | ≥ 576 px | Botones del formulario dejan de ocupar todo el ancho; aparece el texto de «Salir» |
| `md` | ≥ 768 px | Aparece nombre y rol junto al avatar |
| `lg` | ≥ 992 px | El editor de producto muestra la imagen a la derecha |
| `xl` | ≥ 1200 px | El menú pasa de ☰ deslizable a columna fija |

**Regla de oro:** lo que se reacomoda dentro del contenido se decide por el **espacio disponible**, no por
el ancho de la pantalla (el menú lateral cambia cuánto espacio queda). Por eso:

- **Menú:** `offcanvas-xl` (☰ por debajo de 1200 px, columna fija de 240 px desde 1200 px). En pantallas grandes
  se puede **recoger a íconos** (72 px) con «Contraer menú»; la preferencia se guarda en el navegador.
  Todo texto del menú va en `<span class="texto-menu">` y cada opción lleva `title` (se ve al pasar el mouse).
- **Grupos de tarjetas:** `rejilla-adaptable` (pone tantas por fila como quepan, mínimo 280 px cada una).
  No usar `row` + `col-md-4` para tarjetas con contenido.
- **Tablas:** siempre `table-responsive` + `tabla-apilable`, y cada `<td>` con `data-label="…"`.
  Se vuelven tarjetas cuando **su contenedor** mide menos de 640 px (*container query*).
  Tablas con muchas columnas o textos largos agregan `tabla-ancha` (se vuelven tarjetas bajo 896 px).
  La celda principal (nombre) va sin `data-label`; la de acciones lleva `celda-acciones`.
- **Lo que solo aplica en modo tarjeta** (textos de botones, «seleccionar todos») lleva `solo-apilada`
  y va **dentro** del `table-responsive`.
- **Encabezados con título + acción:** el título con `text-nowrap`, la acción con `ms-auto text-nowrap flex-shrink-0`.
- **Modales:** `modal-dialog-centered modal-fullscreen-sm-down` (pantalla completa en celular) y `data-bs-backdrop="static"`:
  tocar afuera no las cierra (se cierran con ✕, Cancelar o Esc). `<ventana>`, `preguntar()` y la ayuda ya lo traen.
- **Menús desplegables dentro de tablas:** `data-bs-popper-config='{"strategy":"fixed"}'`.
- **Grillas:** empezar en `col-12` y ampliar con `col-sm-*`, `col-md-*`, `col-lg-*`.
- Textos largos: `text-truncate` (una línea) o `text-break` (varias líneas).

---

## 8. Componentes

| Necesidad | Usar |
|---|---|
| Mensaje de resultado | `<div id="mensaje" class="alert d-none" role="alert">` + `mostrarMensaje(id, texto, "error"\|"ok"\|"info"\|"aviso")`: sale como aviso flotante que se cierra solo (la alerta queda oculta) |
| Ventana emergente | `<ventana id titulo [formulario] [desplazable] [grande]>` con su `.modal-body` y `.modal-footer` (TagHelper `Views/Ayudantes/VentanaTagHelper.cs`: pone el marco, el título y el botón cerrar) + `dialogo("idModal").show()` / `.hide()` |
| Enviar un cambio desde una ventana o formulario | `enviando(boton, accion, { mensaje: "idAlerta" })`: deshabilita el botón mientras tanto y deja el error en la alerta. Para acciones sin botón, `intentar(accion)` |
| Estado (Activo, Pendiente…) | `badge text-bg-*` |
| Lista de elementos con acciones | `list-group` |
| Lista dentro de una tarjeta lateral (ej. Pedidos por confirmar) | Paginar de 2 en 2 con un paginador ‹ › al pie; sin scroll interno, para que la tarjeta no cambie de alto |
| Lista que puede crecer sin límite dentro de un recuadro (personas de un área del plano) | `.lista-desplazable`: alto máximo (`--alto-lista`, 20rem por defecto) con desplazamiento interno fino. Si dentro hay un `dropdown`, darle `data-bs-popper-config='{"strategy":"fixed"}'` para que no quede recortado |
| Buscar y elegir un insumo | `crearBuscadorInsumos` de `comun.js` (input `role="combobox"` + `ul.dropdown-menu` dentro de `.buscador-insumo`): pide pocas coincidencias al servidor mientras se escribe |
| Pestañas de una página | Parcial `_Pestanas` (`PestanasVista`) con secciones `data-seccion` + `iniciarPestanas(el("pestanas"))` (recuerda la abierta en `#hash`) |
| Filtros de una página | `nav nav-pills nav-compacta` con botones `nav-link` (más bajos que el menú) |
| Lista paginada (una sola forma) | El servidor pagina (`PaginaResultado`, `PaginaResultado.DeLista`; resumen con `Desde`/`Hasta`) y pinta el paginador con la parcial `_Paginacion` (botones `data-pagina`, oculto si cabe en una página). En el JS: `paginarParcial(contenedor, pagina => ruta)` o, si la carga es especial, `paginar(contenedor, (pagina, boton) => …)` |
| Validar un formulario (una sola forma) | Cada campo declara su regla en el HTML (`required`, `min`, `max`, `maxlength`, `pattern`) y su mensaje en `data-error`; el `<form novalidate data-validar>` lo revisa `comun.js` antes de enviarse (al servidor o por JS) y muestra el error en su alerta. Las ventanas con `formulario` ya lo traen. Reglas que no son un campo: `agregarRegla(formulario, () => error)`; mensajes que cambian: `setCustomValidity()`. No escribir `if` de validación en cada script |
| Campo de plata (pesos) | `<input type="text" inputmode="numeric" data-pesos>`: al escribir, `comun.js` pone el punto de miles (50.000), como se muestran los valores en toda la app. El mínimo va en `data-minimo` (con su `data-error`), porque `min` no aplica a texto. Se lee con `valorPesos(campo)` (null si está vacío) y se llena con `ponerPesos(campo, valor)` |
| Abrir una ventana (una sola forma) | `abrirVentana("idVentana", preparar)`: limpia el formulario y el error anterior, deja que `preparar` llene los datos, la muestra y enfoca el primer campo (o el de `data-enfocar`) |
| Filtros colapsables | `collapse` de Bootstrap |
| Ayuda paso a paso | botón con `data-ayuda="app"` o `data-ayuda="passkey"` (`js/ayuda.js`) |
| Plano del turno (Asistencia › Hoy) | Selector de sedes (`nav-pills` desplazable: «Todas» + una por sede con activos/total, elección recordada). Cada sede es un `.sede-mapa` visto desde arriba (paredes, piso, entrada) con un cuarto `.mapa-area` por área: la ilustración de su escena (`img/escenas/<escena>.svg`, columna `AreasTrabajo.Escena`) y las personas en sus puestos (`Escenas` en `Models/Vistas/AsistenciaVistas.cs`, en % del dibujo; las que sobran van debajo). Escena nueva = SVG + puestos + clase `.escena-<escena>` en `app.css`. Cada persona es una `.figura` (dibujo + punto de estado) que abre su ficha con un `dropdown`; «Fuera de turno» va afuera del mapa. Estados: Activo (`turno-activo`) y Fuera de turno (`turno-fuera`) |
| Ayuda de cada pantalla (obligatoria) | botón «?» del encabezado; la guía va en `js/ayuda-opciones.js` como `opcion:<carpeta>` u `opcion:<carpeta>/<página>`. Todo botón nuevo se explica ahí |
| Imprimir una parte de la página (planilla de ruta, estado de resultados) | Botón que llama a `print()`. Lo que no va en el papel lleva `d-print-none` (menú, encabezado y pestañas ya lo traen); al imprimir el tema pasa a claro solo (`comun.js`) y las tablas salen como tabla, enteras (`app.css`). Celdas en 0 se dejan en blanco, como en papel |
| Confirmaciones destructivas | `preguntar({ …, peligro: true })` con un texto que diga qué pasará (ver «Avisos y preguntas») |

**Iconos:** sprite propio en `img/iconos.svg`, trazo de 1.8, `viewBox 0 0 24 24`, sin relleno,
`stroke="currentColor"`. En las vistas: `<icono nombre="caja" />` (TagHelper `Views/Ayudantes/IconoTagHelper.cs`, pone la versión
del sprite); en JS, solo si hace falta: `svgIcono("nombre")`. Para agregar uno, copiar un `<symbol>` existente.

**Ícono de la pestaña:** `img/favicon.svg` (y `/favicon.ico` de respaldo); lo pone `Views/Shared/_Cabeza.cshtml`,
que comparten todas las plantillas.

---

## 9. Organización de archivos

Modelo MVC:

```
Alimia.Api/
├─ Models/                  entidades · Dtos/ (entran y salen) · Vistas/ (modelos de las vistas)
├─ Servicios/<Opción>/      interfaz + servicio: la lógica de negocio
├─ Views/
│  ├─ <Opción>/             Index.cshtml y sus parciales _Algo.cshtml
│  ├─ Shared/               _Layout (internas), _LayoutAcceso (login), _Cabeza, _Avisos, _Paginacion…
│  └─ Ayudantes/            <icono>, <ventana>, Formatos, avisos (C# que ayuda a pintar)
├─ Controllers/             <Opción>Controller: páginas y parciales · Api/: JSON para el JS
│  └─ Ayudantes/            Paginas, lectura de formularios, mensajes de validación
├─ Seguridad/  Data/  Excepciones/
└─ wwwroot/
   ├─ css/app.css
   ├─ img/                  iconos.svg, favicon.svg, marca-agua.svg, escenas/ (plano de Asistencia)
   ├─ js/                   comunes: comun, sesion, acceso, ayuda, ayuda-opciones, camara
   │  └─ paginas/           el script de cada página
   └─ lib/bootstrap/        Bootstrap local (se actualiza con libman.json)
```

- **Idioma:** todo en español (clases, métodos, variables, rutas, textos).
- **Una página interna** es una vista con `_Layout` (menú lateral, encabezado y `<main class="pagina">`, que arma el
  servidor según la sesión): su título dentro de `.encabezado-pagina`, la parcial `_Avisos` debajo, su script en
  `@section Scripts` y, si tiene ruta propia, `@section Migas`. Su controlador hereda de `PaginaInternaController`.
- **Versión de recursos:** CSS y JS se enlazan con `asp-append-version="true"`; la versión cambia sola con el archivo,
  y el navegador los guarda un año (`Intermedios.ArchivosEstaticos`), así las páginas cargan rápido.

---

## 10. JavaScript

- Sin frameworks; JavaScript moderno del navegador. Scripts con `defer`, nunca en línea.
- **El HTML lo pinta el servidor (Razor, que escapa solo).** Lo que cambia sin recargar es una vista parcial que el JS
  pide con `html()` y pone en su contenedor; si trae varias partes (`<template data-parte="…">`), con `repartirPartes()`.
  El JS no arma HTML con datos del servidor; los datos que necesita van en atributos `data-*`.
- Ayudantes comunes (`js/comun.js`), declarados una sola vez: `el()`, `intentar()`, `enviando()`, `iniciarPestanas()`,
  `paginarParcial()` (lista paginada que pinta el servidor), `html()`, `repartirPartes()`, `api()` (JSON), `mostrarMensaje()`,
  `notificar()`, `procesando()`, `preguntar()`, `dialogo()`, `enlazarPrecioTotal()` (precio por unidad ↔ valor total),
  `filasRepetibles()` (filas de formulario que se agregan y quitan, desde una `<template>` que pinta Razor),
  `pesos()`, `numero()`, `hora()`, `valorPesos()` y `ponerPesos()` (campos de plata con `data-pesos`).
- Formularios simples (recuperar, cambiar contraseña, insumo, registro): formulario MVC que procesa el controlador,
  con el error en la misma vista (`_ErroresFormulario`) y el aviso de éxito en la página siguiente (`TempData` →
  `<body data-aviso>`). Los números y fechas se leen con formato invariante (`FormularioInvarianteFactory`).
- No declarar un global llamado `$` (choca con herramientas de Visual Studio); usar `el`.
- Eventos con `addEventListener` o delegación; nada de `onclick="…"` en el HTML.

---

## 11. Código limpio (obligatorio en todo cambio)

1. **Una responsabilidad por pieza:** el controlador solo recibe y responde; la lógica va en el servicio;
   los datos que entran y salen, en DTOs; las reglas de negocio, en clases propias (`ReglasInventario`, `PoliticaClaves`).
2. **Nombres que explican:** en español, completos y sin abreviaturas (`SolicitarCambioClaveAsync`, no `SolClv`).
3. **Sin números ni textos mágicos:** niveles, tiempos, límites y claves de caché van en constantes con nombre
   (`NivelesAcceso`, `TiposSolicitud`, `ProteccionIntentos.BloqueoIp`). En JS, en una constante compartida.
4. **Sin duplicación:** si algo se repite dos veces, se extrae a un ayudante común (C#: `Views/Ayudantes/`, `Controllers/Ayudantes/` o `Seguridad/`; JS: `comun.js`).
5. **Sin código muerto:** lo que ya no se usa se borra (no se comenta). Parámetros, rutas y archivos sin uso, fuera.
6. **Métodos cortos y con salidas tempranas:** validar primero y lanzar la excepción de negocio
   (`ReglaNegocioException`, `AccesoDenegadoException`…); el manejador global la convierte en respuesta.
7. **Comentarios que dicen el porqué,** no el qué. Nada de comentarios obvios.
8. **Asíncrono de punta a punta** (`async`/`await`), inyección de dependencias por interfaz.
9. **Antes de entregar:** compila sin errores ni advertencias, `node --check` en el JS, prueba de punta a punta
   contra una base de prueba aparte, y revisión de duplicados y código sin uso.

## 12. Roles y jerarquía

| Rol | Nivel | Gestiona a | Color del avatar |
|---|---|---|---|
| Desarrollador | 100 | Todos; único con Configuraciones generales y consola de emergencia | `--bs-purple` |
| Administrador | 50 | Inventario y Consulta | `--bs-primary` |
| Inventario | 30 | Nadie | `--alimia-azul` |
| Consulta | 10 | Nadie | `--bs-success` |

Regla: **nadie gestiona a un usuario de su mismo nivel o superior**, ni resuelve sus solicitudes.

## 13. Accesibilidad

- Todo campo tiene `<label>` visible o `aria-label`.
- Botones solo con icono llevan `aria-label`.
- Contraste mínimo AA (los colores de Bootstrap ya lo cumplen; no aclarar textos a mano).
- Las animaciones se apagan con `prefers-reduced-motion`.
- Elementos ocultos con el atributo `hidden` (gana sobre `d-flex` gracias a `app.css`).


## Avisos y preguntas

- **Confirmaciones** («ok»): `notificar(texto, "ok", título)`, o `mostrarMensaje(..., "ok")`, que ya lo hace. Es un
  aviso flotante abajo a la derecha que se cierra solo a los 5 s; al pasar el mouse se pausa.
- **Procesos**: `const p = procesando("Guardando…")`, luego `p.exito(texto, título)` o `p.fallo(texto)`. El mismo
  aviso pasa del spinner al resultado.
- **Cambio de página**: al tocar un enlace interno o enviar un formulario que recarga, `comun.js` pone la clase
  `cargando-pagina` en `<html>` y `app.css` pinta una barra naranja delgada arriba hasta que llega la otra página.
  Es automático: no hay que agregar nada en las vistas.
- **Errores de formulario**: aviso flotante rojo que se cierra solo a los 5 s (`mostrarMensaje`, o `_ErroresFormulario`
  si los devolvió el servidor); no quedan alertas rojas fijas en la página. El campo con el error recibe el foco.
- **Errores de un filtro** (fechas o campos que solo consultan, no guardan): aviso flotante `notificar(texto, "error")`,
  que se cierra solo; la tabla queda como estaba. Mejor aún, que el campo no deje escoger lo inválido (ej. `min` en
  «Hasta» igual a «Desde»).
- **Preguntas**: `await preguntar({ titulo, texto, confirmar, peligro })`. Nunca `confirm()` del navegador.
  `peligro: true` para eliminar o desactivar (ícono de papelera y botón rojo). El foco empieza en «Cancelar».

## Pantallas de acceso (login, recuperar, cambiar contraseña)

- Pantalla dividida: panel naranja con el logo cortado en diagonal (ancho arriba, angosto abajo) a la izquierda, y el
  formulario a la derecha. Desde 992 px es una columna; por debajo, una franja arriba que termina inclinada.
- Solo logo y «Alimia» en el panel; sin textos extra. Las tres pantallas comparten la plantilla de `generar_acceso.py`.
- Temporadas del login: Administración › «Temporadas del login» (solo Desarrollador). Cada temporada tiene fechas
  que se repiten cada año; el login pinta su imagen en el panel con un velo suave. Si se cruzan, gana la más corta.
  Al subir solo se aceptan JPG, PNG o WebP (máx. 2 MB), validados por contenido; SVG no, porque el login es público.
