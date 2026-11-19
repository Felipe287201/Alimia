// Asistencia: el servidor pinta «Mi asistencia», el plano y la lista de hoy y las tablets (vistas parciales de
// AsistenciaController). Aquí se marca con la cámara, se cambia de pestaña, de sede y de vista, y se refresca.
const REFRESCO_MS = 60_000;

// ---------------------------------------------------------------- Mi asistencia (empleado, desde el celular)
function iniciarMiAsistencia() {
  const camara = crearCamara(el("camaraEntrada"));
  const enTurno = () => el("miAsistencia").querySelector("[data-en-turno]").dataset.enTurno === "1";
  const cargarMiEstado = async () => { el("miAsistencia").innerHTML = await html("/asistencia/mia"); };

  async function marcar(datos) {
    // headers vacío: el navegador pone el tipo multipart con su separador.
    const r = await api("/api/asistencia/mia", { method: "POST", body: datos, headers: {} });
    notificar(`${r.nombre} · ${hora(r.fecha)}`, "ok", r.tipo === "Entrada" ? "Ingreso registrado" : "Salida registrada");
    await cargarMiEstado();
  }

  // Sin turno abierto pide la foto de ingreso; con turno abierto, confirma la salida.
  el("miAsistencia").addEventListener("click", e => {
    if (!e.target.closest("#marcarMia")) return;
    intentar(async () => {
      if (!enTurno()) {
        abrirVentana("modalEntrada");
        return;
      }
      if (!await preguntar({ titulo: "¿Marcar tu salida?", texto: "Se registra con la hora actual y se borra la foto de tu ingreso.",
        confirmar: "Marcar salida" })) return;
      await marcar(new FormData());
    });
  });

  el("modalEntrada").addEventListener("shown.bs.modal", () => camara.abrir());
  el("modalEntrada").addEventListener("hidden.bs.modal", () => camara.cerrar());

  el("formEntrada").addEventListener("submit", async e => {
    e.preventDefault();
    const datos = new FormData();
    datos.append("foto", await camara.obtenerFoto(), "entrada.jpg");
    await enviando(el("confirmarEntrada"), async () => {
      await marcar(datos);
      dialogo("modalEntrada").hide();
    }, { mensaje: "entradaMensaje" });
  });

  // El tiempo en turno avanza solo mientras la página está a la vista.
  setInterval(() => { if (enTurno() && !document.hidden) cargarMiEstado().catch(() => { }); }, REFRESCO_MS);
}

// ---------------------------------------------------------------- Supervisión (Administrador)
function iniciarSupervision() {
  // Pestañas: Hoy y Tablets de marcación (el servidor también exige ser Administrador).
  iniciarPestanas(el("pestanas"));

  // ---------- Hoy: sedes, plano y lista
  // Con muchas sedes se ve una a la vez (o todas); la elección se recuerda en este equipo.
  const TODAS_LAS_SEDES = "";
  const CLAVE_SEDE_ELEGIDA = "asistencia.sede";
  let sedeElegida = TODAS_LAS_SEDES;
  try { sedeElegida = localStorage.getItem(CLAVE_SEDE_ELEGIDA) ?? TODAS_LAS_SEDES; } catch { }

  // Cada sede de la lista se pagina por separado (el servidor pinta su página y su paginador).
  paginar(el("tablaLista"), async (pagina, boton) => {
    const grupo = boton.closest("tbody[data-sede]");
    grupo.innerHTML = await html(`/asistencia/hoy/sede?${new URLSearchParams({ sede: grupo.dataset.sede, pagina })}`);
    grupo.dataset.paginaActual = pagina;
  });

  // Plano y Lista muestran las mismas sedes: todas o la elegida.
  function mostrarSedes() {
    const botones = [...el("filtroSedes").querySelectorAll("[data-sede]")];
    if (!botones.some(b => b.dataset.sede === sedeElegida)) sedeElegida = TODAS_LAS_SEDES;
    el("filtroSedes").hidden = botones.length === 0;
    botones.forEach(b => {
      const activa = b.dataset.sede === sedeElegida;
      b.classList.toggle("active", activa);
      b.setAttribute("aria-pressed", activa);
    });
    document.querySelectorAll("#plano [data-sede], #tablaLista tbody[data-sede]").forEach(s => {
      s.hidden = sedeElegida !== TODAS_LAS_SEDES && s.dataset.sede !== sedeElegida;
    });
  }

  // Al refrescar, cada sede de la lista sigue en la página en que estaba.
  async function cargarHoy() {
    const paginas = new URLSearchParams();
    el("tablaLista").querySelectorAll("tbody[data-sede]").forEach(g => {
      paginas.append("sede", g.dataset.sede);
      paginas.append("pagina", g.dataset.paginaActual);
    });
    repartirPartes(await html(`/asistencia/hoy?${paginas}`), { enVivo: el("enVivo"), sedes: el("filtroSedes"), plano: el("plano"), lista: el("tablaLista") });
    mostrarSedes();
  }

  el("filtroSedes").addEventListener("click", e => {
    const boton = e.target.closest("[data-sede]");
    if (!boton) return;
    sedeElegida = boton.dataset.sede;
    try { localStorage.setItem(CLAVE_SEDE_ELEGIDA, sedeElegida); } catch { }
    mostrarSedes();
  });

  el("seccionHoy").addEventListener("change", e => {
    if (e.target.name !== "vistaHoy") return;
    document.querySelectorAll("#seccionHoy [data-vista]").forEach(v => { v.hidden = v.dataset.vista !== e.target.value; });
  });

  // «En vivo»: se actualiza sola mientras la pestaña Hoy está a la vista y nadie tiene abierta una ficha.
  setInterval(() => {
    if (document.hidden || el("seccionHoy").hidden || el("seccionHoy").querySelector(".dropdown-menu.show")) return;
    cargarHoy().catch(() => { });
  }, REFRESCO_MS);

  el("seccionHoy").addEventListener("click", e => {
    const boton = e.target.closest("[data-foto]");
    if (!boton) return;
    el("tituloFoto").textContent = `Entrada de ${boton.dataset.nombre}`;
    el("fotoEntrada").src = `/api/asistencia/${boton.dataset.foto}/foto`;
    abrirVentana("modalFoto");
  });

  // Si el turno terminó mientras la lista estaba abierta, la foto ya se borró.
  el("fotoEntrada").addEventListener("error", () => {
    dialogo("modalFoto").hide();
    mostrarMensaje("mensaje", "La foto ya no está disponible: se borra al terminar el turno.", "info");
    intentar(cargarHoy);
  });
  el("modalFoto").addEventListener("hidden.bs.modal", () => el("fotoEntrada").removeAttribute("src"));

  // ---------- Tablets de marcación
  const cargarTablets = paginarParcial(el("tablets"), pagina => `/asistencia/tablets?pagina=${pagina}`);

  el("tablets").addEventListener("click", e => intentar(async () => {
    const boton = e.target.closest("[data-desactivar]");
    if (!boton) return;
    if (!await preguntar({ titulo: `¿Desactivar «${boton.dataset.nombre}»?`, texto: "Esa tablet ya no podrá marcar asistencia.",
      confirmar: "Desactivar", peligro: true })) return;
    await api(`/api/asistencia/tablets/${boton.dataset.desactivar}/desactivar`, { method: "POST" });
    notificar(`«${boton.dataset.nombre}» ya no puede marcar asistencia.`, "ok", "Tablet desactivada");
    await cargarTablets();
  }));

  el("autorizarEquipo").addEventListener("click", () => abrirVentana("modalTablet"));

  el("formTablet").addEventListener("submit", async e => {
    e.preventDefault();
    const nombre = el("nombreTablet").value.trim();
    await enviando(el("tabletBoton"), async () => {
      await api("/api/asistencia/tablets", { method: "POST", body: JSON.stringify({ nombre }) });
      dialogo("modalTablet").hide();
      notificar("Abre «Abrir marcación» y cierra tu sesión en este equipo.", "ok", `«${nombre}» autorizada`);
      await cargarTablets();
    }, { mensaje: "tabletMensaje" });
  });

  mostrarSedes();
}

// El empleado solo marca su asistencia; el Administrador solo supervisa (la vista trae una parte u otra).
if (el("miAsistencia")) iniciarMiAsistencia();
if (el("pestanas")) iniciarSupervision();
