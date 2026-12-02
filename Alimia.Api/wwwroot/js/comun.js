// No se llama «$»: chocaría con herramientas de Visual Studio.
const el = id => document.getElementById(id);

// Ícono del sprite propio. La plantilla deja en <html data-iconos> la dirección del sprite con su versión.
function svgIcono(nombre, clase = "") {
  return `<svg class="icono ${clase}" aria-hidden="true"><use href="${document.documentElement.dataset.iconos}#${nombre}"/></svg>`;
}

// ---------- Tema claro / oscuro (Bootstrap: data-bs-theme) ----------

function aplicarTema(tema) {
  document.documentElement.setAttribute("data-bs-theme", tema === "claro" ? "light" : "dark");
  try { localStorage.setItem("tema", tema); } catch { }
  const boton = document.getElementById("cambiarTema");
  if (!boton) return;
  const aOscuro = tema === "claro";
  // Botón redondo del encabezado: solo ícono; en las pantallas de acceso lleva texto corto.
  const texto = boton.classList.contains("boton-redondo")
    ? ""
    : `<span class="d-none d-sm-inline ms-1">${aOscuro ? "Oscuro" : "Claro"}</span>`;
  boton.innerHTML = `${svgIcono(aOscuro ? "luna" : "sol")}${texto}`;
  boton.setAttribute("aria-label", aOscuro ? "Cambiar a tema oscuro" : "Cambiar a tema claro");
  boton.title = boton.getAttribute("aria-label");
}

let temaGuardado = "oscuro";
try { temaGuardado = localStorage.getItem("tema") || "oscuro"; } catch { }
aplicarTema(temaGuardado);

document.addEventListener("DOMContentLoaded", () => aplicarTema(temaGuardado));

// Al imprimir, siempre en claro (el papel es blanco); al terminar vuelve el tema elegido.
addEventListener("beforeprint", () => document.documentElement.setAttribute("data-bs-theme", "light"));
addEventListener("afterprint", () => aplicarTema(temaGuardado));

// Delegado: el botón de tema puede crearse después (por ejemplo, dentro del menú de cuenta).
document.addEventListener("click", e => {
  if (!e.target.closest("#cambiarTema")) return;
  temaGuardado = temaGuardado === "claro" ? "oscuro" : "claro";
  aplicarTema(temaGuardado);
});

// ---------- Menú lateral recogido (preferencia de cada persona, en su navegador) ----------
let menuContraido = false;
try { menuContraido = localStorage.getItem("menuContraido") === "1"; } catch { }
document.documentElement.classList.toggle("menu-contraido", menuContraido);

function rotularBotonMenu() {
  const boton = document.getElementById("contraerMenu");
  if (!boton) return;
  const texto = menuContraido ? "Expandir menú" : "Contraer menú";
  boton.setAttribute("aria-label", texto);
  boton.title = texto;
}

document.addEventListener("DOMContentLoaded", rotularBotonMenu);
document.addEventListener("click", e => {
  if (!e.target.closest("#contraerMenu")) return;
  menuContraido = !menuContraido;
  document.documentElement.classList.toggle("menu-contraido", menuContraido);
  rotularBotonMenu();
  try { localStorage.setItem("menuContraido", menuContraido ? "1" : "0"); } catch { }
});

// ---------- Cambio de página: barra de carga arriba mientras llega la otra página ----------
// Escucha en burbuja: si la página o la validación ya detuvieron el clic o el envío (defaultPrevented), no se muestra.
function mostrarCargaPagina() {
  document.documentElement.classList.add("cargando-pagina");
}

function cambiaDePagina(enlace) {
  if (enlace.hasAttribute("download") || (enlace.target && enlace.target !== "_self")) return false;
  const destino = new URL(enlace.href, location.href);
  if (destino.origin !== location.origin) return false;
  const mismaPagina = destino.pathname === location.pathname && destino.search === location.search;
  return !(mismaPagina && destino.hash);
}

document.addEventListener("click", e => {
  if (e.defaultPrevented || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;
  const enlace = e.target.closest("a[href]");
  if (enlace && cambiaDePagina(enlace)) mostrarCargaPagina();
});

document.addEventListener("submit", e => {
  const formulario = e.target;
  if (e.defaultPrevented || (formulario.target && formulario.target !== "_self")) return;
  mostrarCargaPagina();
});

// Al volver con «Atrás», el navegador puede mostrar la página guardada tal como quedó: se quita la barra.
addEventListener("pageshow", () => document.documentElement.classList.remove("cargando-pagina"));

// ---------- Mensajes (alertas de Bootstrap) ----------
const tiposMensaje = { error: "danger", ok: "success", info: "info", aviso: "warning" };

// Los errores y avisos quedan dentro de la página, junto a lo que hay que corregir.
// Las confirmaciones («ok») salen como aviso flotante que se cierra solo.
function mostrarMensaje(elemento, texto, tipo = "error") {
  if (typeof elemento === "string") elemento = document.getElementById(elemento);
  if (!elemento) return;
  if (tipo === "ok" && texto) {
    mostrarMensaje(elemento, "");
    notificar(texto, "ok");
    return;
  }
  if (!texto) {
    elemento.className = "alert d-none";
    elemento.textContent = "";
    return;
  }
  elemento.className = `alert alert-${tiposMensaje[tipo] ?? tipo} py-2`;
  elemento.textContent = texto;
}

// ---------- Avisos flotantes (toasts de Bootstrap) ----------
const DURACION_AVISO_MS = 5000;
const ESTILOS_AVISO = {
  ok: { icono: "hecho", titulo: "Listo", clase: "aviso-ok" },
  info: { icono: "info", titulo: "Información", clase: "aviso-info" },
  aviso: { icono: "alerta", titulo: "Atención", clase: "aviso-atencion" },
  error: { icono: "alerta", titulo: "No se pudo completar", clase: "aviso-error" },
  proceso: { titulo: "En proceso", clase: "aviso-proceso" }
};

function contenedorAvisos() {
  let contenedor = document.getElementById("contenedorAvisos");
  if (!contenedor) {
    contenedor = document.createElement("div");
    contenedor.id = "contenedorAvisos";
    contenedor.className = "toast-container position-fixed bottom-0 end-0 p-3 contenedor-avisos";
    contenedor.setAttribute("aria-live", "polite");
    document.body.append(contenedor);
  }
  return contenedor;
}

function pintarAviso(aviso, texto, tipo, titulo) {
  const estilo = ESTILOS_AVISO[tipo] ?? ESTILOS_AVISO.info;
  aviso.className = `toast aviso ${estilo.clase}`;
  aviso.innerHTML = `
    <div class="d-flex align-items-start gap-3 p-3">
      <span class="aviso-icono">${tipo === "proceso"
        ? `<span class="spinner-border spinner-border-sm" aria-hidden="true"></span>` : svgIcono(estilo.icono)}</span>
      <div class="min-w-0 flex-grow-1">
        <div class="aviso-titulo">${escapar(titulo ?? estilo.titulo)}</div>
        <div class="aviso-texto">${escapar(texto)}</div>
      </div>
      ${tipo === "proceso" ? "" : `<button type="button" class="btn-close btn-close-sm" data-bs-dismiss="toast" aria-label="Cerrar"></button>`}
    </div>
    ${tipo === "proceso" ? "" : `<div class="aviso-tiempo"></div>`}`;
  // Por CSSOM y no con style="" en el HTML, para respetar la CSP.
  const tiempo = aviso.querySelector(".aviso-tiempo");
  if (tiempo) tiempo.style.animationDuration = `${DURACION_AVISO_MS}ms`;
}

// Muestra un aviso flotante. Se cierra solo; al pasar el mouse se pausa.
function notificar(texto, tipo = "ok", titulo) {
  const aviso = document.createElement("div");
  aviso.setAttribute("role", tipo === "error" ? "alert" : "status");
  pintarAviso(aviso, texto, tipo, titulo);
  contenedorAvisos().append(aviso);
  aviso.addEventListener("hidden.bs.toast", () => aviso.remove());
  bootstrap.Toast.getOrCreateInstance(aviso, { delay: DURACION_AVISO_MS }).show();
  return aviso;
}

// Aviso de un proceso en curso («Guardando…»): al terminar se transforma en el resultado, sin abrir otro.
function procesando(texto) {
  const aviso = document.createElement("div");
  aviso.setAttribute("role", "status");
  pintarAviso(aviso, texto, "proceso");
  contenedorAvisos().append(aviso);
  aviso.addEventListener("hidden.bs.toast", () => aviso.remove());
  const toast = bootstrap.Toast.getOrCreateInstance(aviso, { autohide: false });
  toast.show();
  const terminar = (resultado, tipo, titulo) => {
    pintarAviso(aviso, resultado, tipo, titulo);
    aviso.classList.add("show");
    setTimeout(() => toast.hide(), DURACION_AVISO_MS);
  };
  return {
    exito: (resultado, titulo) => terminar(resultado, "ok", titulo),
    fallo: resultado => terminar(resultado, "error"),
    cerrar: () => toast.hide()
  };
}

// Aviso que dejó el servidor para esta página tras un formulario (guardar y redirigir): <body data-aviso>.
document.addEventListener("DOMContentLoaded", () => {
  if (document.body.dataset.aviso) notificar(document.body.dataset.aviso, "ok");
});

// ---------- Acciones contra el servidor ----------
// Ejecuta una acción; si falla, el error queda en la alerta de la página (o en la indicada).
function intentar(accion, idMensaje = "mensaje") {
  return accion().catch(error => mostrarMensaje(idMensaje, error.message));
}

// Envía un cambio con el botón deshabilitado mientras tanto (evita el doble clic). Si falla, alFallar(error) puede
// reaccionar antes de que el error se muestre en idMensaje.
async function enviando(boton, accion, { mensaje = "mensaje", alFallar } = {}) {
  boton.disabled = true;
  try {
    await accion();
  } catch (error) {
    alFallar?.(error);
    mostrarMensaje(mensaje, error.message);
  } finally {
    boton.disabled = false;
  }
}

// ---------- Pestañas (nav con [data-pestana] y secciones con [data-seccion]) ----------
// La pestaña abierta queda en la dirección (#nombre), así se puede enlazar y sobrevive a recargar.
function iniciarPestanas(nav) {
  const nombres = [...nav.querySelectorAll("[data-pestana]")].map(p => p.dataset.pestana);
  const abrir = nombre => {
    if (!nombres.includes(nombre)) nombre = nombres[0];
    nav.querySelectorAll("[data-pestana]").forEach(p => {
      const activa = p.dataset.pestana === nombre;
      p.classList.toggle("active", activa);
      p.setAttribute("aria-current", activa ? "page" : "false");
    });
    document.querySelectorAll("[data-seccion]").forEach(s => { s.hidden = s.dataset.seccion !== nombre; });
    history.replaceState(null, "", `#${nombre}`);
  };
  nav.addEventListener("click", e => {
    const pestana = e.target.closest("[data-pestana]");
    if (pestana) abrir(pestana.dataset.pestana);
  });
  abrir(location.hash.slice(1));
}

// ---------- Paginación (una sola para todas las listas) ----------
// El servidor pinta la página pedida y su paginador (parcial _Paginacion, botones [data-pagina]). paginar() escucha los
// clics dentro del contenedor y llama a cargar(pagina, boton). paginarParcial() es el caso común: poner esa página en el
// contenedor; devuelve la función que vuelve a cargar la página actual (para refrescar tras un cambio).
function paginar(contenedor, cargar, idMensaje = "mensaje") {
  contenedor.addEventListener("click", e => {
    const boton = e.target.closest("[data-pagina]");
    if (boton) intentar(() => cargar(Number(boton.dataset.pagina), boton), idMensaje);
  });
}

function paginarParcial(contenedor, ruta, idMensaje = "mensaje") {
  let actual = 1;
  const cargar = async (pagina = actual) => {
    actual = pagina;
    contenedor.innerHTML = await html(ruta(pagina));
  };
  paginar(contenedor, cargar, idMensaje);
  return () => cargar();
}

// ---------- Validación de formularios (una sola para todos) ----------
// Cada campo declara su regla en el HTML (required, min, maxlength, pattern…) y su mensaje en data-error.
// Los campos dentro de algo oculto (hidden) no se revisan. reglasExtra: funciones que devuelven el texto del error
// para lo que no es un campo (ej. la foto de la cámara), o nada si está bien.
function validar(formulario, mensaje, reglasExtra = []) {
  for (const campo of formulario.elements) {
    if (!campo.willValidate || campo.closest("[hidden]")) continue;
    const vacio = campo.required && typeof campo.value === "string" && campo.value.trim() === "" && campo.type !== "file";
    if (campo.checkValidity() && !vacio) continue;
    // Un mensaje propio puesto con setCustomValidity (ej. requisitos de la contraseña) gana sobre data-error.
    mostrarMensaje(mensaje, campo.validity.customError ? campo.validationMessage : campo.dataset.error || campo.validationMessage);
    campo.focus();
    return false;
  }
  const error = reglasExtra.map(regla => regla()).find(Boolean);
  if (error) {
    mostrarMensaje(mensaje, error);
    return false;
  }
  mostrarMensaje(mensaje, "");
  return true;
}

// Reglas que no son de un campo (ej. «tómate la foto»), por formulario: devuelven el texto del error o nada.
const reglasDeFormularios = new WeakMap();
function agregarRegla(formulario, regla) {
  reglasDeFormularios.set(formulario, [...(reglasDeFormularios.get(formulario) ?? []), regla]);
}

// Todo formulario con data-validar se revisa antes de enviarse, sea al servidor o por JS: si falta algo, no se envía
// y el error queda en su alerta (data-validar="idAlerta", o la primera [role=alert] del formulario).
// Va en fase de captura para correr antes que el submit propio de cada página.
document.addEventListener("submit", e => {
  const formulario = e.target;
  if (!formulario.hasAttribute("data-validar")) return;
  const alerta = formulario.dataset.validar ? el(formulario.dataset.validar) : formulario.querySelector('[role="alert"]');
  if (validar(formulario, alerta, reglasDeFormularios.get(formulario))) return;
  e.preventDefault();
  e.stopImmediatePropagation();
}, true);

// ---------- Ventanas (una sola forma de abrirlas) ----------
// Limpia el formulario de la ventana y su error anterior, deja que la página la prepare y la muestra.
// Al terminar de abrirse, enfoca el campo marcado con data-enfocar o el primer campo de texto visible.
function abrirVentana(id, preparar) {
  const ventana = el(id);
  ventana.querySelector("form.modal-content")?.reset();
  ventana.querySelectorAll('[role="alert"]').forEach(alerta => mostrarMensaje(alerta, ""));
  preparar?.(ventana);
  ventana.addEventListener("shown.bs.modal", () => {
    const visibles = [...ventana.querySelectorAll("[data-enfocar], input:not([type=radio]):not([type=checkbox]):not([type=hidden]), select, textarea")]
      .filter(c => !c.closest("[hidden]") && !c.disabled);
    (visibles.find(c => c.hasAttribute("data-enfocar")) ?? visibles[0])?.focus();
  }, { once: true });
  dialogo(id).show();
}

// ---------- Pregunta de confirmación (reemplaza a confirm()) ----------
// peligro: true para acciones que quitan algo (eliminar, desactivar); el botón sale en rojo.
function preguntar({ titulo, texto, confirmar = "Aceptar", cancelar = "Cancelar", peligro = false }) {
  const ventana = document.createElement("div");
  ventana.className = "modal fade dialogo-pregunta";
  ventana.tabIndex = -1;
  ventana.setAttribute("aria-hidden", "true");
  ventana.dataset.bsBackdrop = "static";
  ventana.innerHTML = `
    <div class="modal-dialog modal-dialog-centered modal-sm">
      <div class="modal-content text-center p-4" role="alertdialog" aria-labelledby="preguntaTitulo" aria-describedby="preguntaTexto">
        <span class="pregunta-icono ${peligro ? "pregunta-peligro" : ""} mx-auto mb-3">${svgIcono(peligro ? "papelera" : "pregunta")}</span>
        <h2 class="h6 fw-semibold mb-2" id="preguntaTitulo">${escapar(titulo)}</h2>
        <p class="small text-body-secondary mb-4" id="preguntaTexto">${escapar(texto)}</p>
        <div class="d-flex gap-2">
          <button type="button" class="btn btn-sm btn-light border flex-fill" data-respuesta="no">${escapar(cancelar)}</button>
          <button type="button" class="btn btn-sm ${peligro ? "btn-danger" : "btn-primary"} flex-fill" data-respuesta="si">${escapar(confirmar)}</button>
        </div>
      </div>
    </div>`;
  document.body.append(ventana);
  const modal = bootstrap.Modal.getOrCreateInstance(ventana);
  return new Promise(resolver => {
    let respuesta = false;
    ventana.addEventListener("click", e => {
      const boton = e.target.closest("[data-respuesta]");
      if (!boton) return;
      respuesta = boton.dataset.respuesta === "si";
      modal.hide();
    });
    // Foco en «Cancelar»: Enter por accidente no confirma nada.
    ventana.addEventListener("shown.bs.modal", () => ventana.querySelector('[data-respuesta="no"]').focus());
    ventana.addEventListener("hidden.bs.modal", () => { ventana.remove(); resolver(respuesta); });
    modal.show();
  });
}

// ---------- Ventanas modales de Bootstrap ----------
function dialogo(id) {
  return bootstrap.Modal.getOrCreateInstance(document.getElementById(id));
}

// ---------- Filas que se agregan y quitan (proveedores de un insumo, insumos de una receta…) ----------
// Las filas salen de una <template> que pinta el servidor y son hijas directas del contenedor. Sus campos se llaman
// Lista[i].Campo y sus id empiezan por «nombre<i>-»: al agregar o quitar se renumeran para que lleguen en orden.
// El botón .quitar-fila quita la suya; vacio se muestra cuando no queda ninguna; alCambiar corre tras cada cambio.
function filasRepetibles({ contenedor, plantilla, agregar, vacio, alCambiar }) {
  const renumerar = () => {
    [...contenedor.children].forEach((fila, i) => {
      fila.querySelectorAll("[name]").forEach(c => { c.name = c.name.replace(/\[\d+\]/, `[${i}]`); });
      fila.querySelectorAll("[id]").forEach(c => { c.id = c.id.replace(/^(\D+)\d+-/, `$1${i}-`); });
      fila.querySelectorAll("label[for]").forEach(l => { l.htmlFor = l.htmlFor.replace(/^(\D+)\d+-/, `$1${i}-`); });
    });
    vacio.hidden = contenedor.children.length > 0;
    alCambiar?.();
  };
  agregar.addEventListener("click", () => {
    contenedor.append(plantilla.content.cloneNode(true));
    renumerar();
    contenedor.lastElementChild.querySelector("select, input")?.focus();
  });
  contenedor.addEventListener("click", e => {
    const quitar = e.target.closest(".quitar-fila");
    if (!quitar) return;
    [...contenedor.children].find(fila => fila.contains(quitar)).remove();
    renumerar();
  });
}

// ---------- Precio por unidad ↔ valor total (pedir, comprar) ----------
// Se llena el que dijo el proveedor y el otro sale solo: total = precio × cantidad, precio = total ÷ cantidad.
// Al cambiar la cantidad manda el precio. Devuelve recalcular() para cuando la cantidad cambia por código (− / +).
function enlazarPrecioTotal({ cantidad, precio, total }) {
  const centavos = n => Math.round(n * 100) / 100;
  const unidades = () => Number(cantidad.value) || 0;
  const recalcular = () => {
    if (precio.value !== "") total.value = centavos(Number(precio.value) * unidades());
  };
  precio.addEventListener("input", () => { if (precio.value === "") total.value = ""; else recalcular(); });
  total.addEventListener("input", () => {
    precio.value = total.value === "" || !unidades() ? "" : centavos(Number(total.value) / unidades());
  });
  cantidad.addEventListener("input", recalcular);
  return recalcular;
}

// ---------- Buscador de insumos con sugerencias (input + ul.dropdown-menu) ----------
// Pide al servidor pocas coincidencias mientras se escribe (sirve aunque haya miles de insumos);
// se elige con clic o con flechas + Enter. buscar(texto) devuelve { elementos: [{ id, nombre, codigo, unidadMedida }], total }.
const ESPERA_BUSQUEDA_MS = 250;
function crearBuscadorInsumos({ entrada, lista, buscar, alElegir, alSalir, elegidoId = () => null, alFallar }) {
  let espera;
  let activa = -1;

  const abrir = abierta => {
    lista.classList.toggle("show", abierta);
    entrada.setAttribute("aria-expanded", abierta);
    if (!abierta) activa = -1;
  };
  const elegir = boton => {
    abrir(false);
    alElegir({ id: Number(boton.dataset.id), nombre: boton.dataset.nombre, unidadMedida: boton.dataset.unidad });
  };
  const mostrar = async () => {
    const { elementos, total } = await buscar(entrada.value.trim());
    activa = -1;
    lista.innerHTML = elementos.length
      ? elementos.map(p => `
          <li><button class="dropdown-item d-flex justify-content-between gap-3 ${p.id === elegidoId() ? "active" : ""}" type="button"
                      role="option" data-id="${p.id}" data-nombre="${escapar(p.nombre)}" data-unidad="${escapar(p.unidadMedida)}">
            <span class="text-truncate">${escapar(p.nombre)}</span><small class="text-body-secondary">${escapar(p.codigo)}</small>
          </button></li>`).join("") +
        (total > elementos.length
          ? `<li><span class="dropdown-item-text small text-body-secondary">Escribe más para afinar: hay ${total} coincidencias.</span></li>` : "")
      : `<li><span class="dropdown-item-text small text-body-secondary">Sin coincidencias.</span></li>`;
    abrir(true);
  };

  entrada.addEventListener("focus", () => { entrada.select(); mostrar().catch(alFallar); });
  entrada.addEventListener("input", () => {
    clearTimeout(espera);
    espera = setTimeout(() => mostrar().catch(alFallar), ESPERA_BUSQUEDA_MS);
  });
  entrada.addEventListener("keydown", e => {
    const opciones = [...lista.querySelectorAll("[data-id]")];
    if (e.key === "ArrowDown" || e.key === "ArrowUp") {
      e.preventDefault();
      if (!opciones.length) return;
      activa = (activa + (e.key === "ArrowDown" ? 1 : -1) + opciones.length) % opciones.length;
      opciones.forEach((o, i) => o.classList.toggle("active", i === activa));
      opciones[activa].scrollIntoView({ block: "nearest" });
    } else if (e.key === "Enter" && activa >= 0) {
      e.preventDefault();
      elegir(opciones[activa]);
    } else if (e.key === "Escape") {
      abrir(false);
    }
  });
  // Al salir sin elegir se cierra; quien lo usa decide qué texto vuelve a mostrar.
  entrada.addEventListener("blur", () => setTimeout(() => { abrir(false); alSalir(); }, 150));
  lista.addEventListener("mousedown", e => e.preventDefault());
  lista.addEventListener("click", e => {
    const boton = e.target.closest("[data-id]");
    if (boton) elegir(boton);
  });
}

const PAGINA_INGRESO = "/autenticacion/login";
// Marca las peticiones de vistas parciales: sin sesión, el servidor responde 401 en lugar de redirigir.
const CABECERA_PARCIAL = { "X-Vista-Parcial": "1" };

async function pedir(ruta, opciones) {
  try {
    return await fetch(ruta, opciones);
  } catch {
    throw new Error("No se pudo conectar con el servidor. Revisa que Alimia esté en ejecución y tu conexión a la red.");
  }
}

// Sesión vencida o cerrada en otro lado: de vuelta al ingreso (excepto en el propio ingreso).
function sesionVencida(respuesta, ruta) {
  if (respuesta.status !== 401 || ruta.startsWith("/api/auth")) return false;
  location.href = `${PAGINA_INGRESO}?motivo=sesion`;
  return true;
}

// Datos de la API (JSON).
async function api(ruta, opciones = {}) {
  const respuesta = await pedir(ruta, { headers: { "Content-Type": "application/json" }, ...opciones });
  if (respuesta.status === 204) return null;
  if (sesionVencida(respuesta, ruta)) return new Promise(() => { });

  const datos = await respuesta.json().catch(() => null);
  if (!respuesta.ok) {
    const error = new Error(mensajeDeError(datos, respuesta.status));
    error.estado = respuesta.status;
    error.codigo = datos?.codigo;
    throw error;
  }
  return datos;
}

// Parte de una página que pinta el servidor (vista parcial de Razor), lista para poner en innerHTML.
async function html(ruta) {
  const respuesta = await pedir(ruta, { headers: CABECERA_PARCIAL });
  if (sesionVencida(respuesta, ruta)) return new Promise(() => { });
  if (!respuesta.ok) throw new Error(mensajeDeError(await respuesta.json().catch(() => null), respuesta.status));
  return respuesta.text();
}

// Una vista parcial con varias partes (<template data-parte="…">): cada parte va a su lugar en la página.
function repartirPartes(texto, destinos) {
  const contenedor = document.createElement("div");
  contenedor.innerHTML = texto;
  contenedor.querySelectorAll("template[data-parte]").forEach(parte =>
    destinos[parte.dataset.parte]?.replaceChildren(parte.content.cloneNode(true)));
}

function base64UrlABuffer(texto) {
  const base64 = texto.replace(/-/g, "+").replace(/_/g, "/").padEnd(Math.ceil(texto.length / 4) * 4, "=");
  return Uint8Array.from(atob(base64), c => c.charCodeAt(0)).buffer;
}

function bufferABase64Url(buffer) {
  return btoa(String.fromCharCode(...new Uint8Array(buffer)))
    .replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
}

// Qué puede usar este equipo para passkeys. Se consulta al navegador sin pedir permisos ni enviar nada.
//   hello: Windows Hello (PIN, huella o rostro) · celular: el navegador sabe usar el celular por QR
//   bluetooth: hay Bluetooth disponible · null significa «el navegador no lo informa»
async function capacidadesPasskey() {
  const r = { soportado: passkeysDisponibles(), hello: false, celular: null, bluetooth: null };
  if (!r.soportado) return r;
  try { r.hello = await PublicKeyCredential.isUserVerifyingPlatformAuthenticatorAvailable(); } catch { }
  try {
    const c = await PublicKeyCredential.getClientCapabilities?.();
    if (c && "hybridTransport" in c) r.celular = !!c.hybridTransport;
  } catch { }
  try { if (navigator.bluetooth?.getAvailability) r.bluetooth = await navigator.bluetooth.getAvailability(); } catch { }
  return r;
}

function puedeUsarCelular(c) {
  return c.celular !== false && c.bluetooth !== false;
}

// Traduce los errores del navegador al usar passkeys a algo que el usuario entienda.
function explicarErrorPasskey(error, momento) {
  const respaldo = momento === "ingreso" ? " Puedes usar el código de la app autenticadora." : "";
  switch (error?.name) {
    case "NotAllowedError":
      return "Se canceló o se agotó el tiempo antes de confirmar con tu huella, PIN o celular." + respaldo;
    case "InvalidStateError":
      return "Ese dispositivo ya tiene una passkey registrada en tu cuenta.";
    case "NotSupportedError":
      return "Este dispositivo no admite el tipo de passkey elegido. Prueba con otra opción." + respaldo;
    case "SecurityError":
      return "La dirección del sitio no coincide con el dominio de las passkeys. Entra por la dirección oficial de Alimia." + respaldo;
    default:
      return (momento === "ingreso" ? "No se completó la passkey." : "No se completó el registro en el dispositivo.") + respaldo;
  }
}

function passkeysDisponibles() {
  return !!(window.PublicKeyCredential && navigator.credentials);
}

function hora(valor) {
  return valor ? new Date(valor).toLocaleTimeString("es-CO", { timeStyle: "short" }) : "—";
}

function mensajeDeError(datos, estado) {
  // El servidor respondió, pero sin detalle: suele pasar si la página es más nueva que el servidor.
  if (!datos) return `El servidor no pudo atender la solicitud (código ${estado}). Si Alimia se actualizó hace poco, reinicia la aplicación e inténtalo de nuevo.`;
  if (datos.errors) return Object.values(datos.errors).flat().join(" ");
  return datos.detail || datos.title || "Ocurrió un error.";
}

const formatoPesos = new Intl.NumberFormat("es-CO", { style: "currency", currency: "COP", maximumFractionDigits: 0 });
const formatoNumero = new Intl.NumberFormat("es-CO", { maximumFractionDigits: 2 });

function pesos(valor) { return formatoPesos.format(valor); }
function numero(valor) { return formatoNumero.format(valor); }

// ---------- Campos de plata (data-pesos) ----------
// Al escribir se pone el punto de miles (50.000), como se muestran los valores en toda la app, y el cursor sigue en su
// sitio. Solo pesos enteros. data-minimo: el menor valor válido (min no aplica a un campo de texto); su error, data-error.
const formatoMiles = new Intl.NumberFormat("es-CO", { maximumFractionDigits: 0, useGrouping: "always" });

function valorPesos(campo) {
  const digitos = campo.value.replace(/\D/g, "");
  return digitos === "" ? null : Number(digitos);
}

function ponerPesos(campo, valor) {
  campo.value = valor === null || valor === undefined || valor === "" ? "" : formatoMiles.format(Math.round(Number(valor)));
  revisarMinimo(campo);
}

function revisarMinimo(campo) {
  const valor = valorPesos(campo);
  const minimo = Number(campo.dataset.minimo);
  campo.setCustomValidity(campo.dataset.minimo && valor !== null && valor < minimo ? campo.dataset.error || "" : "");
}

document.addEventListener("input", e => {
  const campo = e.target;
  if (!campo.matches("[data-pesos]")) return;
  const digitosAntes = campo.value.slice(0, campo.selectionStart).replace(/\D/g, "").length;
  ponerPesos(campo, valorPesos(campo));
  let posicion = 0;
  for (let vistos = 0; posicion < campo.value.length && vistos < digitosAntes; posicion++)
    if (/\d/.test(campo.value[posicion])) vistos++;
  campo.setSelectionRange(posicion, posicion);
}, true);

function escapar(texto) {
  const div = document.createElement("div");
  div.textContent = texto ?? "";
  return div.innerHTML;
}
