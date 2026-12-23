# Alimia

Sistema de inventario de insumos: alertas de stock y vencimiento, pedidos a proveedores,
consumo y seguridad de acceso. **Varias empresas cliente en una sola base**: cada una ve solo sus datos. ASP.NET Core 10 **MVC** (C#, vistas Razor) + EF Core 10 sobre SQL Server Express,
con JavaScript sin frameworks para lo que cambia sin recargar y Bootstrap 5.3 local.
**Todo va en español:** código, nombres, rutas, textos y respuestas.

## Forma de trabajo (pedido del dueño del proyecto)

- **Hacer exactamente lo que se pide, sin agregados.** Nada de resúmenes, botones, secciones o datos extra
  "por si acaso". Si una idea extra parece útil, se **propone en una línea** y se espera la respuesta.
- **Cada cosa en su lugar:** la navegación es el menú ☰; los datos viven en su módulo (el Inventario en Inventario).
  No repetir información ni accesos en otras pantallas.
- **Si algo no está claro, preguntar antes** de construir, con opciones cortas. Si se puede decidir con buen
  criterio, decidir y explicar en una línea; no preguntar lo que no hace falta.
- **Con capturas de pantalla: analizar primero** qué se ve mal y por qué (causa), y prever cómo queda el cambio en
  otros anchos (360, 768, ≥ 992 px) y con más o menos datos. No arreglar un síntoma creando otro
  (ej. igualar alturas y dejar huecos).
- **Leer antes de cambiar:** antes de crear algo nuevo, buscar si ya existe un ayudante, clase o estilo que lo
  resuelva (`comun.js`, `app.css`, `Views/Ayudantes/`, `Controllers/Ayudantes/`, `Seguridad/`) y copiar el patrón del módulo más parecido.
- **Respuestas breves:** qué se hizo, en qué archivos y cómo probarlo.

## Antes de escribir código

Seguir la sección 11 «Código limpio» de **`ESTANDARES.md`**: una responsabilidad por pieza, nombres claros en
español, sin números ni textos mágicos, sin duplicación ni código muerto, y verificar antes de entregar.

## Antes de tocar la interfaz

Seguir **`ESTANDARES.md`** (colores, tipografía, tamaños, espaciado, componentes, diseño adaptable, avisos).
Resumen: Bootstrap primero, `app.css` solo para la marca y lo que Bootstrap no trae, nada de CDN,
nada de scripts en línea ni `onclick` (CSP), todo adaptable a celular/tablet, el HTML lo pinta Razor (el JS no arma
HTML con datos del servidor: pide vistas parciales), preguntas con `preguntar()` (nunca `confirm()`), y CSS/JS con
`asp-append-version="true"` (la versión es automática).
Si algo nuevo no encaja en `ESTANDARES.md`, se actualiza primero ese documento y luego el código.

## Estructura

Modelo MVC (`Alimia.Api/`):

- **Model:** `Models/` (entidades), `Models/Dtos/` (datos que entran y salen), `Models/Vistas/` (modelos de las vistas),
  `Servicios/<Opción>/` (interfaz + servicio con la lógica de negocio), `Data/AlimiaDbContext.cs`.
- **View:** `Views/<Opción>/` (página `Index.cshtml` y sus parciales `_Algo.cshtml`), `Views/Shared/` (`_Layout` de las
  páginas internas, `_LayoutAcceso` del login, `_Avisos`, `_Paginacion`, `_CampoAcceso`, `_Camara`…).
  `Views/Ayudantes/`: lo que ayuda a pintar las vistas (`<icono>`, `<ventana>`, `Formatos`, avisos).
- **Controller:** `Controllers/<Opción>Controller.cs` (páginas y vistas parciales; las internas heredan de
  `PaginaInternaController`) y `Controllers/Api/<Opción>ApiController.cs` (JSON para lo que el JS cambia sin recargar).
  `Controllers/Ayudantes/`: apoyo de los controladores (`Paginas`, lectura de formularios, mensajes de validación).
- `Seguridad/` (BCrypt, TOTP, WebAuthn, sesiones, límites por IP, auditoría, correo, consola, imágenes subidas),
  `Excepciones/` (excepciones de negocio + manejador global).
- `wwwroot/` por tipo: `css/app.css`, `img/` (íconos, favicon, `escenas/`), `js/` (comunes: `comun.js`, `sesion.js`,
  `acceso.js`, `ayuda.js`, `camara.js`…) y `js/paginas/` (el script de cada página), `lib/` (Bootstrap).
- Lo que se repite va una sola vez y sirve para todas las páginas: en el JS, los ayudantes de `comun.js` (`el`,
  `intentar`, `enviando`, `validar`/`data-validar`, `abrirVentana`, `iniciarPestanas`, `paginar`/`paginarParcial`,
  `html`, `api`…); en las vistas, `<ventana>`, `<icono>` y los parciales de `Views/Shared/` (`_Paginacion`, `_Pestanas`…).
  Antes de escribir una validación, un paginador o una ventana, usar estos; si algo se repite dos veces, se vuelve uno.
- `BaseDatos/`: scripts SQL (ver «Base de datos»).

## Cómo agregar un módulo nuevo

1. `Servicios/<Opción>/` con `I<Opción>Servicio` y `<Opción>Servicio`, `Models/Dtos/<Opción>Dtos.cs`,
   `Controllers/<Opción>Controller.cs` (vistas) y, si el JS envía cambios, `Controllers/Api/<Opción>ApiController.cs`
   (copiar el patrón de Registro). Agregar el espacio de nombres del servicio a `GlobalUsings.cs`.
2. Registrar el servicio en `Program.cs` (`AddScoped<IServicio, Servicio>()`).
3. Proteger cada acción con `[Authorize(Policy = Politicas.…)]` según el rol que la usa.
4. Errores con las excepciones de `Excepciones/ExcepcionesNegocio.cs`; nunca devolver `BadRequest` a mano.
5. Si cambia la base: script nuevo en `BaseDatos/` re-ejecutable (`IF OBJECT_ID(...) IS NULL`, `IF COL_LENGTH(...)`),
   y actualizar el modelo en `Models/` y `AlimiaDbContext`. **Tabla nueva = de una empresa:** su clase implementa
   `IDeEmpresa` (si no, la app no arranca) y la tabla se agrega a la lista `#TablasEmpresa` de `multi_empresa.sql`, que
   se vuelve a ejecutar (pone EmpresaId, llaves compuestas, únicos por empresa y Seguridad por filas). Si el script que
   la crea va después de `multi_empresa.sql` en el orden, lo hace él mismo (copiar `ColoresPrenda` en `colores_prendas.sql`:
   EmpresaId con su valor por defecto, únicos por empresa y `ALTER SECURITY POLICY`). Solo lo común a
   todas va en `AlimiaDbContext.Globales`.
6. Vista `Views/<Opción>/Index.cshtml` (usa `_Layout` sola) y su script en `wwwroot/js/paginas/`. Si es una opción
   del menú que se da por perfil, agregarla a `Models/ModulosSistema.cs` (con su ícono: el menú sale de ahí) y a
   `CK_RolesModulos_Modulo`; la página se protege con `[Authorize(Policy = …)]` en su controlador.
7. **Todo guiado:** agregar la guía de cada pantalla nueva en `wwwroot/js/ayuda-opciones.js`
   (botón «?» del encabezado), y actualizarla cada vez que se agregue o cambie un botón.

## Comandos

- Compilar: `dotnet build` dentro de `Alimia.Api`. Si Visual Studio tiene la app abierta, compilar con
  `-o` a otra carpeta para no chocar con los archivos bloqueados.
- Revisar JavaScript: `node --check <archivo>.js` en cada JS que se toque.
- Ejecutar: `dotnet run` dentro de `Alimia.Api` → `http://localhost:5263/autenticacion/login`
  (perfil `https`: `https://localhost:7065`). Swagger en `/swagger`, solo en Development.
- Consola de emergencia, **solo para cuentas con rol Desarrollador** (pide reescribir la cédula para confirmar):
  `dotnet run -- restablecer-clave <cédula>` y `dotnet run -- reiniciar-metodos <cédula>`.
  Los demás usuarios se gestionan dentro de la app.
- **No ejecutar `limpiar_modulos.bat`:** es un script viejo que borra archivos y luego se borra a sí mismo.

## Base de datos

- Conexión `ConnectionStrings:Alimia` en `appsettings.json` → `.\SQLEXPRESS`, base `Alimia` (la real).
- **Probar siempre contra una base de prueba aparte, nunca contra `Alimia`.** Para apuntar la app a la de prueba
  sin tocar `appsettings.json`, usar secretos de usuario:
  `dotnet user-secrets set "ConnectionStrings:Alimia" "Server=.\SQLEXPRESS;Database=AlimiaPruebas;Trusted_Connection=True;TrustServerCertificate=True;"`
- Los scripts traen `USE Alimia;`: para la base de prueba, cambiar esa línea al ejecutarlos (no al guardarlos).
- Orden en una base nueva: `alimia_modelo.sql` → `seguridad_login.sql` → `imagenes_productos.sql` → `costos_inventario.sql` → `proveedores_precios.sql` → `referencias_recetas.sql` → `produccion.sql` → `clientes.sql` → `ventas.sql` → `planillas_ruta.sql` → `caja.sql` → `cuentas_cobrar_pagar.sql` → `comisiones.sql` → `planillas_cierre.sql` → `comisiones_tramos.sql` → `ventas_insumos.sql` → `resultados.sql` → `categorias_caja.sql` (las de la empresa) → `permiso_compras.sql`
  → `temporadas_login.sql` → `asistencia.sql` → `areas_trabajo.sql` (sedes, áreas y cargos iniciales; después se manejan en Administración › Sedes, áreas y cargos) → `accesos_perfiles.sql`
  → `multi_empresa.sql` (varias empresas; los anteriores ya no se vuelven a ejecutar sobre una base con empresas) → `punto_venta.sql` → `empresas_modulos.sql` → `ingreso_cedula.sql` → `devoluciones_venta.sql` → `tallas_prendas.sql` → `descuentos_venta.sql` → `doble_factor_usuario.sql` → `inventario_punto_venta.sql` → `eliminar_empresa.sql` → `ingreso_local.sql` → `colores_prendas.sql` → `secciones_prendas.sql` → `llaves_proteccion.sql` → `cierres_caja.sql` → `eliminar_ventas.sql` → `vistas_punto_venta.sql` → `clave_cobro.sql` → `membresia_empresas.sql` → `pagos_venta.sql` → `retiros_caja.sql` → datos de ejemplo (`datos_ejemplo_proveedores.sql`,
  `datos_ejemplo_consumo.sql`; `datos_ejemplo_asistencia.sql` crea personas ficticias y `datos_ejemplo_referencias.sql`
  una fábrica de arepas y `datos_ejemplo_clientes.sql` sus listas de precios y clientes, `datos_ejemplo_ventas.sql` producción, ventas y una planilla de ruta, `datos_ejemplo_colores.sql` colores para las blusas del Punto de venta (descripción «EJ-»), `datos_ejemplo_metas.sql` metas y ventas de las últimas semanas para Meta de vendedores (observación «EJ-»), `datos_ejemplo_resumen.sql` vendedores, prendas y 30 días de ventas para las gráficas del Resumen (descripción y observación «EJ-»), con código/NIT/nombre «EJ-»: borrarlos antes de entregar al cliente, cada script trae cómo).
  Todos menos `alimia_modelo.sql` se pueden volver a ejecutar sin riesgo.
- En el hosting la app entra con un usuario que solo lee y guarda datos (`alimiaco_app`); los scripts se ejecutan con
  el dueño. `usuario_aplicacion.sql` le da lo único extra que necesita (ejecutar `usp_EliminarEmpresa`).
- **Varias empresas** (`multi_empresa.sql`): cada tabla de datos lleva `EmpresaId`. La app filtra sola por la empresa de
  la sesión (`AlimiaDbContext`) y SQL Server lo vuelve a exigir con Seguridad por filas. Para consultar o cargar datos a
  mano: `EXEC sp_set_session_context N'EmpresaId', <Id>;` primero (sin eso no se ve ninguna fila de empresa; los INSERT
  sin EmpresaId toman esa empresa). Las empresas se crean en Administración › Empresas (solo el Desarrollador), que
  les pone cargos, categorías, caja principal y su primer administrador (`DatosInicialesEmpresa`).
- Convenciones de nombres (tablas en plural, `Id`, `<Entidad>Id`, `Fecha…`, `PK_/FK_/UQ_/CK_/IX_`, `usp_`):
  ver el encabezado de `alimia_modelo.sql`.

## Roles y jerarquía

Desarrollador (100) > Administrador (50) > Inventario (30) > Consulta (10). Todos entran solo con **cédula y contraseña**: la cédula
tiene una sola cuenta en todo Alimia y dice de qué empresa es (tabla `CedulasIngreso`, la llena un disparador).
`Usuarios.Ingreso` dice cómo entra: `Cedula` (una persona), `CodigoLocal` (la cuenta de un local del Punto de venta, que
usan los empleados: entra con el código del local, guardado en la columna `Cedula`; nunca Administrador y no es vendedor)
o `Ninguno` (solo registrado para escogerlo como vendedor; el ingreso lo trata como si no existiera). El
Desarrollador es **global** (sin empresa): su panel general es Administración › Empresas, y puede entrar a una para darle
soporte («Volver a mis empresas» en el menú de la cuenta). Nadie gestiona a alguien de su mismo
nivel o superior ni resuelve sus solicitudes. Las opciones del menú (Inventario, Registro, Producción, Ventas, Clientes, Caja, Resultados, Asistencia, Punto de venta) se dan
por perfil en Administración › Usuarios › Accesos por perfil (tabla `RolesModulos`); Administrador y Desarrollador
ven todo. Cada opción se protege con su política (`Politicas.Inventario`, `Registro`, `Produccion`, `Ventas`, `Clientes`, `Caja`, `Resultados`, `Asistencia`, `PuntoVenta`) en su controlador
MVC y en su API. **Cada empresa tiene solo las opciones que el Desarrollador le da** al crearla o editarla en
Administración › Empresas (tabla `EmpresasModulos`): Sistema POS = `ModulosSistema.SistemaPos` (solo el Punto de venta); Sistema completo =
las que se escojan. En los dos se marcan además las **vistas del Punto de venta**. **Vista nueva del Punto de venta** = una
entrada en `VistasPuntoVenta.Todas` (la casilla de Empresas y la pestaña salen solas, apagada en las empresas que ya existen), su
sección en la página dentro de `@if (Model.Ve(…))` y `[VistaPuntoVenta(…)]` en cada acción suya. Nadie de la empresa ve las demás y su Administrador solo reparte esas. Opción
nueva = constante en `Models/ModulosSistema.cs` + `CK_RolesModulos_Modulo`; las empresas que ya existen no la tienen
hasta que se la enciendan en Opciones (las nuevas nacen con todas). Las opciones que aún no existen (`ModulosSistema.Proximos`) solo las ve el Administrador como «Pronto». Solo el Desarrollador ve y cambia las Configuraciones generales y
las Temporadas del login. **Membresía mensual** (`Empresas.MembresiaHasta`, reglas en `Servicios/Empresas/Membresia.cs`): pasada esa fecha, la
sesión completa deja de cumplirse para toda la empresa y sus páginas llevan a `/membresia`, hasta que el Desarrollador
pulse «Renovar» en Empresas. Al Desarrollador no lo bloquea. Lo que no usa sesión (tablet) lo revisa aparte.
Los niveles viven solo en `Models/NivelesAcceso.cs` (el JS no los conoce: la vista ya
trae lo que cada rol puede ver).

## Reglas de seguridad que no se deben romper

- **Ninguna empresa ve datos de otra:** nunca `IgnoreQueryFilters()`, ni SQL a mano sin la empresa, ni tomar `EmpresaId`
  de un formulario (lo pone `AlimiaDbContext` al guardar). Lo que no tiene sesión (ingreso, tablet) fija la empresa con
  `ContextoEmpresa.Usar` (el ingreso la saca de `CedulasIngreso`).
- Contraseñas solo con `Claves.Cifrar` / `Claves.Verificar` (BCrypt); nunca en texto plano ni en logs.
- El ingreso responde igual (texto y tiempo) exista o no el usuario.
- Cambiar clave o métodos debe cambiar `SelloSeguridad` (cierra las demás sesiones).
- Las contraseñas las administra la empresa: **no hay recuperación por correo**. «¿Olvidaste tu contraseña?»
  crea una solicitud (`SolicitudesReinicioAuth`, `Tipo = Clave`); un administrador verifica la identidad por
  teléfono, la aprueba y entrega en persona la contraseña temporal, que el usuario debe cambiar al entrar.
- Páginas y API se protegen con las políticas de `Sesiones.cs` (`[Authorize(Policy = …)]`); por defecto todo exige
  sesión completa. Sin sesión, las páginas llevan al ingreso y la API y las vistas parciales responden 401.
  Los formularios MVC llevan `[AutoValidateAntiforgeryToken]` (y `asp-antiforgery="true"` si el `<form>` tiene `action`).
- Las acciones sensibles nuevas (usuarios, roles, claves, configuraciones) se registran con `Seguridad/Auditoria.cs`.
- Archivos subidos: validar por contenido, no por extensión; nunca aceptar SVG en páginas públicas.
- No escribir secretos (clave del correo, cadenas con usuario/clave) en `appsettings.json`; van en secretos de usuario.

## Antes de entregar (lista de verificación)

1. `dotnet build` sin errores ni advertencias.
2. `node --check` en cada JS modificado.
3. CSS/JS nuevos enlazados con `asp-append-version="true"` (no hay versión que subir a mano).
4. Probar el flujo de punta a punta contra la base de prueba, en celular (360 px) y computador.
5. Revisar que no quedó código duplicado, comentado o sin uso.
