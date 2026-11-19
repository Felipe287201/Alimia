---
name: nuevo-modulo
description: Crear un módulo u opción nueva en Alimia (modelo, vista y controlador MVC + base de datos + menú) siguiendo el patrón del proyecto. Usar al pedir un módulo, opción o pantalla nueva.
---

# Nuevo módulo en Alimia

Seguir estos pasos en orden. No agregar nada que no se haya pedido. El modelo a copiar es Registro
(`Servicios/Registro/`, `Controllers/RegistroController.cs`, `Controllers/Api/RegistroApiController.cs`, `Views/Registro/`).

## 0. Aclarar antes de construir

Confirmar (con opciones cortas, solo lo que no esté claro):
- Nombre de la opción y ruta (`/<opcion>` para la página, `/api/<opcion>` si el JS envía cambios).
- Qué rol **ve** y qué rol **modifica** (Consulta 10, Inventario 30, Administrador 50, Desarrollador 100).
- Qué datos usa: ¿tablas existentes o hay que crear tablas/columnas?
- ¿Reemplaza una opción «Pronto» del menú (Ventas, Clientes)?

## 1. Modelo (`Models/Dtos/`, `Models/Vistas/`, `Servicios/<Opcion>/`)

- **Servicio:** `I<Opcion>Servicio.cs` + `<Opcion>Servicio.cs`. Validar primero y lanzar las excepciones de
  `Excepciones/ExcepcionesNegocio.cs` (derivan de `ExcepcionNegocio`: `RecursoNoEncontradoException`,
  `ReglaNegocioException`, `ConflictoException`, `AccesoDenegadoException`). Lecturas con `AsNoTracking()` + `Select`
  directo al DTO. Varios cambios relacionados, en una transacción. Usuario actual con `IHttpContextAccessor` +
  `User.UsuarioId()`. Reglas de negocio complejas, en una clase propia.
- **DTOs** (`Models/Dtos/<Opcion>Dtos.cs`): `record` para lo que sale; clase con `DataAnnotations` y `ErrorMessage` en
  español para lo que entra. Rangos decimales con `ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true`.
- **Modelo de la vista** (`Models/Vistas/`), solo si la página junta varias cosas o necesita textos armados.
- Registrar en `Program.cs`: `builder.Services.AddScoped<I<Opcion>Servicio, <Opcion>Servicio>();` y agregar
  `global using Alimia.Api.Servicios.<Opcion>;` en `GlobalUsings.cs`.
- Constantes con nombre; nada de números ni textos mágicos.

## 2. Controladores (`Controllers/`)

- **Páginas:** `<Opcion>Controller : PaginaInternaController`, `[Route("<opcion>")]`, la página en `[HttpGet("")]` y las
  vistas parciales que el JS refresca (`PartialView("_Algo", …)`). Solo recibe y responde; sin lógica.
- **Formularios simples:** `[HttpPost]` + `[AutoValidateAntiforgeryToken]` en la clase; si `ModelState` no es válido o el
  servicio lanza `ExcepcionNegocio`, devolver la misma vista con el error; si sale bien, `TempData[AvisosPagina.Clave]`
  y redirigir (así no se envía dos veces).
- **API** (solo si el JS envía cambios sin recargar): `Controllers/Api/<Opcion>ApiController.cs`, `[ApiController]`,
  `[Route("api/<opcion>")]`, `Ok(await _servicio.XAsync(...))`.
- **Permisos:** la política por defecto ya exige sesión completa. La página y cada acción que modifica datos llevan su
  `[Authorize(Policy = Politicas.<Opcion> | Administrador | Desarrollador)]`.

## 3. Base de datos (solo si cambia)

- Entidad en `Models/` y su configuración en `Data/AlimiaDbContext.cs`.
- Script nuevo `BaseDatos/<tema>.sql` con el encabezado de comentario como los demás, `USE Alimia;` y
  **re-ejecutable** (`IF OBJECT_ID(...) IS NULL`, `IF COL_LENGTH(...) IS NULL`, `MERGE`).
- Convenciones del encabezado de `alimia_modelo.sql`: tablas en plural, `Id`, `<Entidad>Id`, `Fecha...`, `PK_/FK_/UQ_/CK_/IX_`.
- Ejecutarlo primero en la base de prueba, nunca en `Alimia`.

## 4. Vista (`Views/<Opcion>/`) y script (`wwwroot/js/paginas/`)

- `Index.cshtml` con `_Layout` (sale sola de `_ViewStart`): `ViewData["Title"]`, el título `<h1 class="h3">` dentro de
  `.encabezado-pagina`, `<partial name="_Avisos" />` debajo y el script en `@section Scripts` con
  `asp-append-version="true" defer`. Íconos con `<icono nombre="…" />`; fechas y números con `Formatos`.
- Lo que cambia sin recargar, en parciales `_Algo.cshtml` que la página también usa al cargar.
- Ventanas con `<ventana id titulo [formulario]>`; pestañas con el parcial `_Pestanas`. En el script, los ayudantes de
  `comun.js` sin redeclararlos: `el()`, `intentar()`, `enviando()`, `abrirVentana()`, `iniciarPestanas()`,
  `paginarParcial()`. Validación: reglas en el HTML (`required`, `min`, `pattern` + `data-error`) y `data-validar` en el
  formulario; nada de `if` de validación en el script.
- Script: pide las parciales con `html()` (o `repartirPartes()` si trae varias), envía cambios con `api()` y usa
  `mostrarMensaje()`, `notificar()`, `procesando()`, `preguntar()` (nunca `confirm()`). No arma HTML con datos del
  servidor: lo que necesite va en `data-*`. Sin scripts en línea ni `onclick`; eventos con `addEventListener`.
- Diseño según `ESTANDARES.md`: Bootstrap primero, `btn-sm`, tablas `tabla-apilable` con `data-label`,
  tarjetas en `rejilla-adaptable`, modales `modal-dialog-centered modal-fullscreen-sm-down`.
- Guía de la pantalla en `js/ayuda-opciones.js` como `opcion:<opcion>` (botón «?» del encabezado).

## 5. Menú ☰

- El menú lo arma `Views/Shared/_MenuLateral.cshtml` desde `Models/ModulosSistema.cs`. Opción que se da por perfil:
  agregarla a `ModulosSistema.Todos` (clave = ruta, nombre, descripción e ícono) y a `CK_RolesModulos_Modulo`.
  Si reemplaza una opción «Pronto», quitarla de `ModulosSistema.Proximos`.
- Ícono de `img/iconos.svg`; si falta, agregar un `<symbol>` copiando uno existente (trazo 1.8, `viewBox 0 0 24 24`).
- Opción solo para un rol (como Administración): enlace en `_MenuLateral.cshtml` según `Model.NivelAcceso` y la
  política del rol en el controlador.

## 6. Cerrar

- Ejecutar la skill `verificar-entrega`.
- Agregar el módulo a la lista de «Estructura» de `CLAUDE.md`. Si se creó un patrón nuevo, actualizar `ESTANDARES.md`.
- Responder breve: qué se hizo, archivos y cómo probarlo.
