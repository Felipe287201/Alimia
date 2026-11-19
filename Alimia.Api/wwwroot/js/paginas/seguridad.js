let accionPendiente = null;
// El servidor da 3 minutos tras confirmar con la app; aquí se lleva la cuenta (con margen) para no pedir otro código.
const RECONFIRMACION_VIGENTE_MS = 2.5 * 60 * 1000;
let reconfirmadoHasta = 0;

function mostrar(tipo, texto) {
  mostrarMensaje("mensaje", texto, tipo);
}

function avisarModal(texto, tipo = "error") {
  mostrarMensaje("confirmarMensaje", texto, tipo);
}

// Si Alimia permite passkeys pero este navegador no las admite, se avisa y no se ofrece agregar.
function revisarNavegador() {
  if (el("avisoPasskeys").dataset.habilitadas !== "1" || passkeysDisponibles()) return;
  el("avisoPasskeys").textContent = "Este navegador no admite passkeys.";
  el("agregarPasskey").hidden = true;
}

// La lista (y el aviso de por qué no hay passkeys) la pinta el servidor.
async function cargarPasskeys() {
  el("passkeys").innerHTML = await html("/seguridad/passkeys");
  revisarNavegador();
}

// Cada destino le dice al navegador qué tipo de autenticador ofrecer, para no mostrar opciones que no aplican.
const destinos = {
  equipo: { adjunto: "platform", pista: "client-device", nombre: "Mi computador",
            espera: "Windows abrirá su ventana: confirma con tu PIN, huella o rostro." },
  celular: { adjunto: "cross-platform", pista: "hybrid", nombre: "Mi celular",
             espera: "Windows mostrará un QR: escanéalo con la cámara del celular y confirma en el celular con tu huella o bloqueo de pantalla." },
  usb: { adjunto: "cross-platform", pista: "security-key", nombre: "Llave USB",
         espera: "Conecta tu llave USB y tócala cuando parpadee." }
};
// Lo que tiene este equipo; se revisa antes de ofrecer opciones, para no proponer algo que no existe.
let equipo = { soportado: false, hello: false, celular: null, bluetooth: null };

const estado = (ok, texto, siNo, desconocido = "No se pudo comprobar") => {
  const [clase, signo, valor] = ok === true ? ["text-success", "✔", "sí"] : ok === false ? ["text-warning", "✖", siNo] : ["text-body-secondary", "?", desconocido];
  return `<li class="${clase}">${signo} ${texto}: <b>${valor}</b></li>`;
};

function pintarDiagnostico() {
  el("diagnosticoEquipo").innerHTML = `
    <div class="card-body py-2 small">
      <strong>Tu equipo</strong>
      <ul class="list-unstyled mb-0 mt-1 d-grid gap-1">
        ${estado(equipo.hello, "Windows Hello (PIN, huella o rostro)", "no, solo contraseña")}
        ${estado(equipo.bluetooth, "Bluetooth para usar el celular", "no disponible")}
        ${estado(null, "Llave USB de seguridad", "", "el navegador no puede saberlo")}
      </ul>
    </div>`;
  el("diagnosticoEquipo").hidden = false;
}

async function revisarEquipo() {
  equipo = await capacidadesPasskey();
  pintarDiagnostico();
}

function prepararOpciones() {
  const celular = puedeUsarCelular(equipo);
  document.querySelector('[data-destino="equipo"]').hidden = !equipo.hello;
  document.querySelector('[data-destino="celular"]').hidden = !celular;
  el("avisoHello").hidden = equipo.hello;
  el("avisoSinOpciones").hidden = equipo.hello || celular;
  el("masOpciones").open = !equipo.hello && !celular;
  const preferido = equipo.hello ? "equipo" : celular ? "celular" : null;
  document.querySelectorAll('input[name="destino"]').forEach(r => { r.checked = r.value === preferido; });
  el("nombrePasskey").value = preferido ? destinos[preferido].nombre : "";
}

function destinoElegido() {
  return document.querySelector('input[name="destino"]:checked')?.value ?? null;
}

document.querySelectorAll('input[name="destino"]').forEach(r => r.addEventListener("change", () => {
  const nombre = el("nombrePasskey");
  if (!destinoElegido()) return;
  if (!nombre.value || Object.values(destinos).some(d => d.nombre === nombre.value)) nombre.value = destinos[destinoElegido()].nombre;
}));

// Agregar pide dónde guardarla y su nombre; eliminar, solo el código (si no se confirmó hace poco).
function abrirModal(titulo, conNombre, accion) {
  accionPendiente = accion;
  abrirVentana("modalConfirmar", () => {
    el("confirmarTitulo").textContent = titulo;
    el("campoDestino").hidden = !conNombre;
    el("avisoHello").hidden = true;
    el("avisoSinOpciones").hidden = true;
    el("campoNombre").hidden = !conNombre;
    el("campoCodigo").hidden = Date.now() < reconfirmadoHasta;
    if (conNombre) prepararOpciones();
  });
}

async function reconfirmarSiHaceFalta() {
  if (Date.now() < reconfirmadoHasta) return;
  const codigo = el("codigoConfirmar").value.replace(/\s/g, "");
  await api("/api/seguridad/reconfirmar", { method: "POST", body: JSON.stringify({ codigo }) });
  reconfirmadoHasta = Date.now() + RECONFIRMACION_VIGENTE_MS;
}

async function agregarPasskey() {
  const nombre = el("nombrePasskey").value.trim();
  const destino = destinos[destinoElegido()];
  await reconfirmarSiHaceFalta();

  const o = await api("/api/seguridad/passkeys/opciones", { method: "POST" });
  el("campoCodigo").hidden = true;
  avisarModal("Código correcto. " + destino.espera, "info");
  let credencial;
  try {
    credencial = await navigator.credentials.create({
      publicKey: {
        challenge: base64UrlABuffer(o.reto),
        rp: { id: o.rpId, name: o.rpNombre },
        user: { id: base64UrlABuffer(o.usuarioId), name: o.usuarioNombre, displayName: o.usuarioNombreVisible },
        pubKeyCredParams: [{ type: "public-key", alg: -7 }, { type: "public-key", alg: -257 }],
        authenticatorSelection: { authenticatorAttachment: destino.adjunto, residentKey: "preferred", userVerification: "required" },
        hints: [destino.pista],
        excludeCredentials: o.excluir.map(id => ({ type: "public-key", id: base64UrlABuffer(id) })),
        attestation: "none",
        timeout: o.tiempoLimite
      }
    });
  } catch (error) {
    throw new Error(explicarErrorPasskey(error, "registro"));
  }

  await api("/api/seguridad/passkeys", {
    method: "POST",
    body: JSON.stringify({
      nombre,
      id: bufferABase64Url(credencial.rawId),
      clientDataJson: bufferABase64Url(credencial.response.clientDataJSON),
      attestationObject: bufferABase64Url(credencial.response.attestationObject)
    })
  });
  mostrar("ok", `Passkey «${nombre}» agregada. La próxima vez pulsa «Usar passkey» al entrar.`);
}

async function eliminarPasskey(id, nombre) {
  await reconfirmarSiHaceFalta();
  await api(`/api/seguridad/passkeys/${id}`, { method: "DELETE" });
  mostrar("ok", `Passkey «${nombre}» eliminada.`);
}

el("formConfirmar").addEventListener("submit", async e => {
  e.preventDefault();
  await enviando(el("confirmarBoton"), async () => {
    await accionPendiente();
    dialogo("modalConfirmar").hide();
    await cargarPasskeys();
  }, {
    mensaje: "confirmarMensaje",
    // El código de la app venció: se vuelve a pedir.
    alFallar: error => {
      if (error.estado !== 403) return;
      reconfirmadoHasta = 0;
      el("campoCodigo").hidden = false;
    }
  });
});

el("agregarPasskey").addEventListener("click", () => abrirModal("Agregar passkey", true, agregarPasskey));

el("passkeys").addEventListener("click", e => {
  const boton = e.target.closest(".boton-eliminar");
  if (!boton) return;
  abrirModal(`Eliminar «${boton.dataset.nombre}»`, false, () => eliminarPasskey(boton.dataset.id, boton.dataset.nombre));
});

revisarNavegador();
revisarEquipo().then(() => {
  if (new URLSearchParams(location.search).has("agregar") && !el("agregarPasskey").hidden) el("agregarPasskey").click();
}).catch(error => mostrar("error", error.message));
