const camara = crearCamara(el("camara"));
const PASOS = ["pasoNoAutorizado", "pasoCedula", "pasoEntrada", "pasoSalida", "pasoListo"];
// Tras marcar, la pantalla vuelve sola a pedir la cédula; si alguien se va a mitad del proceso, también.
const ESPERA_TRAS_MARCAR_MS = 4000;
const ESPERA_SIN_USO_MS = 60000;
const INTERVALO_RELOJ_MS = 1000;
let cedulaEnCurso = "";
let temporizador = null;

function mostrarPaso(paso, esperaMs) {
  PASOS.forEach(p => { el(p).hidden = p !== paso; });
  if (paso !== "pasoEntrada") camara.cerrar();
  clearTimeout(temporizador);
  if (esperaMs) temporizador = setTimeout(reiniciar, esperaMs);
}

function reiniciar() {
  cedulaEnCurso = "";
  el("pasoCedula").reset();
  mostrarMensaje("mensaje", "");
  mostrarPaso("pasoCedula");
  el("cedula").focus();
}

function enviar(boton, accion) {
  mostrarMensaje("mensaje", "");
  // Si desactivaron la tablet mientras estaba abierta, se deja de pedir la cédula.
  return enviando(boton, accion, { alFallar: error => { if (error.estado === 403) mostrarPaso("pasoNoAutorizado"); } });
}

el("pasoCedula").addEventListener("submit", e => {
  e.preventDefault();
  const cedula = el("cedula").value.trim();
  enviar(el("continuar"), async () => {
    const estado = await api("/api/asistencia/tablet/consultar", { method: "POST", body: JSON.stringify({ cedula }) });
    cedulaEnCurso = cedula;
    if (estado.enTurno) {
      el("salidaNombre").textContent = estado.nombre;
      el("salidaDetalle").textContent = `${estado.cargo} · En turno desde las ${hora(estado.fechaEntrada)}. Marca tu salida.`;
      mostrarPaso("pasoSalida", ESPERA_SIN_USO_MS);
    } else {
      el("entradaNombre").textContent = estado.nombre;
      mostrarPaso("pasoEntrada", ESPERA_SIN_USO_MS);
      await camara.abrir();
    }
  });
});

async function marcar(foto) {
  const datos = new FormData();
  datos.append("cedula", cedulaEnCurso);
  if (foto) datos.append("foto", foto, "entrada.jpg");
  // headers vacío: el navegador pone el tipo multipart con su separador.
  const r = await api("/api/asistencia/tablet/marcar", { method: "POST", body: datos, headers: {} });
  el("listoTitulo").textContent = `${r.tipo === "Entrada" ? "Entrada" : "Salida"} registrada · ${hora(r.fecha)}`;
  el("listoDetalle").textContent = r.tipo === "Entrada" ? `¡Buen turno, ${r.nombre}!` : `¡Hasta pronto, ${r.nombre}!`;
  mostrarPaso("pasoListo", ESPERA_TRAS_MARCAR_MS);
}

el("pasoEntrada").addEventListener("submit", e => {
  e.preventDefault();
  enviar(el("marcarEntrada"), async () => marcar(await camara.obtenerFoto()));
});

el("marcarSalida").addEventListener("click", () => enviar(el("marcarSalida"), () => marcar(null)));

document.querySelectorAll("[data-cancelar]").forEach(b => b.addEventListener("click", reiniciar));

function pintarReloj() {
  el("reloj").textContent = hora(new Date());
}

pintarReloj();
setInterval(pintarReloj, INTERVALO_RELOJ_MS);
