# Alimia

API ASP.NET Core 8 (C#) + EF Core 8 sobre SQL Server Express, con frontend HTML/JS servido desde
`Alimia.Api/wwwroot` y Bootstrap 5.3 local. Todo el código, los textos y los nombres van en español.

## Forma de trabajo (pedido del dueño del proyecto)

- **Hacer exactamente lo que se pide, sin agregados.** Nada de resúmenes, botones, secciones o datos extra
  "por si acaso". Si una idea extra parece útil, se **propone en una línea** y se espera la respuesta.
- **Cada cosa en su lugar:** la navegación es el menú ☰; los datos viven en su módulo (el Inventario en Inventario).
  No repetir información ni accesos en otras pantallas.
- **Si algo no está claro, preguntar antes** de construir, con opciones cortas. Si se puede decidir con buen
  criterio, decidir y explicar en una línea; no preguntar lo que no hace falta.
- **Con capturas de pantalla: analizar primero** qué se ve mal y por qué (causa), y prever cómo queda el cambio en
  otros anchos y con más o menos datos. No arreglar un síntoma creando otro (ej. igualar alturas y dejar huecos).
- Respuestas breves: qué se hizo, dónde y cómo probarlo.

## Antes de escribir código

Seguir la sección «Código limpio» de **`ESTANDARES.md`**: una responsabilidad por pieza, nombres claros en español,
sin números ni textos mágicos, sin duplicación ni código muerto, y verificar (compilar + prueba) antes de entregar.

## Antes de tocar la interfaz

Seguir **`ESTANDARES.md`** (colores, tipografía, tamaños, espaciado, componentes, diseño adaptable).
Resumen: Bootstrap primero, `app.css` solo para la marca y lo que Bootstrap no trae, nada de CDN,
nada de scripts en línea (CSP), todo adaptable a celular/tablet, subir `?v=` al cambiar CSS/JS.

## Estructura

- `Alimia.Api/Modulos/<Opción>/`: controlador, servicio, interfaz y DTOs de cada opción
  (Productos, Autenticacion, MiSeguridad, Administracion).
- `Alimia.Api/Seguridad/`: BCrypt, TOTP, WebAuthn, sesiones, límites por IP, auditoría, correo.
- `Alimia.Api/wwwroot/<opción>/`: páginas de cada opción; `wwwroot/compartido/`: CSS, JS e iconos comunes.
- `BaseDatos/`: `alimia_modelo.sql` (modelo) y `seguridad_login.sql` (seguridad; se puede re-ejecutar).

## Comandos

- Compilar: `dotnet build` dentro de `Alimia.Api` (si Visual Studio tiene la app abierta, compilar con `-o` a otra carpeta).
- Consola de emergencia, **solo para cuentas con rol Desarrollador** (pide reescribir la cédula para confirmar):
  `dotnet run -- restablecer-clave <cédula>` y `dotnet run -- reiniciar-metodos <cédula>`.
  Los demás usuarios se gestionan dentro de la app.

## Roles y jerarquía

Desarrollador (100) > Administrador (50) > Inventario (30) > Consulta (10). Nadie gestiona a alguien de su mismo
nivel o superior ni resuelve sus solicitudes. Solo el Desarrollador ve y cambia las Configuraciones generales.
Los niveles viven en `Models/NivelesAcceso.cs` y en `NIVEL` de `wwwroot/compartido/js/comun.js` (deben coincidir).

## Reglas de seguridad que no se deben romper

- Contraseñas solo con `Claves.Cifrar` / `Claves.Verificar` (BCrypt); nunca en texto plano ni en logs.
- El ingreso responde igual (texto y tiempo) exista o no el usuario.
- Cambiar clave o métodos debe cambiar `SelloSeguridad` (cierra las demás sesiones).
- Las contraseñas las administra la empresa: **no hay recuperación por correo**. «¿Olvidaste tu contraseña?»
  crea una solicitud (`SolicitudesReinicioAuth`, `Tipo = Clave`); un administrador verifica la identidad por
  teléfono, la aprueba y entrega en persona la contraseña temporal, que el usuario debe cambiar al entrar.
- Las páginas internas se protegen en `Seguridad/Intermedios.cs`; la API, con las políticas de `Sesiones.cs`.
- Probar cambios contra una base de prueba aparte, no contra `Alimia`.
