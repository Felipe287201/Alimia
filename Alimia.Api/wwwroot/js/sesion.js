// Páginas internas: notificaciones, aviso de passkey y cierre por inactividad.
// El menú, el encabezado y los avisos los pinta el servidor (_Layout y sus vistas parciales).
const MINUTO_MS = 60 * 1000;
const RENOVAR_SESION_MS = 5 * MINUTO_MS;
const REVISAR_INACTIVIDAD_MS = 15 * 1000;

async function abrirNotificaciones() {
  el("listaNotificaciones").innerHTML = await html("/seguridad/notificaciones");
  abrirVentana("modalNotificaciones");
}

el("abrirNotificaciones").addEventListener("click", () => abrirNotificaciones().catch(e => notificar(e.message, "error")));

el("marcarLeidas").addEventListener("click", async () => {
  await api("/api/seguridad/notificaciones/leidas", { method: "POST" });
  el("puntoNotificaciones").hidden = true;
  el("abrirNotificaciones").setAttribute("aria-label", "Notificaciones");
  document.querySelectorAll("#listaNotificaciones .sin-leer").forEach(n => n.classList.remove("sin-leer", "border-start", "border-primary", "border-3"));
});

// La invitación a crear una passkey solo se muestra si este equipo puede usarla (Windows Hello o el celular por Bluetooth).
async function mostrarAvisoPasskey() {
  const aviso = el("avisoPasskey");
  if (!aviso) return;
  const equipo = await capacidadesPasskey();
  aviso.hidden = !(equipo.hello || puedeUsarCelular(equipo));
  aviso.querySelectorAll("[data-accion]").forEach(b => b.addEventListener("click", async () => {
    aviso.remove();
    await api("/api/seguridad/aviso-passkey", { method: "POST", body: JSON.stringify({ accion: b.dataset.accion }) }).catch(() => { });
  }));
}

// Cierre por inactividad: sin tocar nada durante el tiempo de la sesión. Mientras haya actividad se renueva la del servidor.
function vigilarInactividad(minutos) {
  const limite = minutos * MINUTO_MS;
  let ultimaActividad = Date.now();
  let ultimaRenovacion = Date.now();

  ["mousemove", "keydown", "click", "scroll", "touchstart"].forEach(evento =>
    document.addEventListener(evento, () => { ultimaActividad = Date.now(); }, { passive: true }));

  setInterval(() => {
    const ahora = Date.now();
    if (ahora - ultimaActividad >= limite) {
      const salir = el("formSalir");
      salir.elements.motivo.value = "inactividad";
      salir.submit();
    } else if (ultimaActividad > ultimaRenovacion && ahora - ultimaRenovacion > RENOVAR_SESION_MS) {
      ultimaRenovacion = ahora;
      api("/api/seguridad/sesion").catch(() => { });
    }
  }, REVISAR_INACTIVIDAD_MS);
}

mostrarAvisoPasskey().catch(() => { });
vigilarInactividad(Number(document.body.dataset.minutosInactividad));
