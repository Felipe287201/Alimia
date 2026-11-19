const pasos = ["pasoClave", "pasoCodigo", "pasoConfigurar", "pasoSolicitud", "pasoSolicitudEnviada", "pasoOfertaPasskey"];

// Paso del indicador superior: 1 = contraseña, 2 = verificación, 3 = terminado.
const numeroPaso = { pasoClave: 1, pasoCodigo: 2, pasoConfigurar: 2, pasoSolicitud: 2, pasoSolicitudEnviada: 3, pasoOfertaPasskey: 3 };

function mostrarPaso(id, texto, tipo = "error") {
  pasos.forEach(p => { el(p).hidden = p !== id; });
  el("pasosIngreso").querySelectorAll("li").forEach((li, i) => {
    li.classList.toggle("activo", i + 1 === numeroPaso[id]);
    li.classList.toggle("hecho", i + 1 < numeroPaso[id]);
  });
  const mensaje = el(id).querySelector("[data-mensaje]");
  if (mensaje) mostrarMensaje(mensaje, texto, tipo);
  el(id).querySelector("input")?.focus();
}

function avisar(id, texto, tipo = "error") {
  mostrarMensaje(el(id).querySelector("[data-mensaje]"), texto, tipo);
}

async function enviar(formulario, accion) {
  const botones = formulario.querySelectorAll("button");
  botones.forEach(b => { b.disabled = true; });
  formulario.setAttribute("aria-busy", "true");
  try {
    await accion();
  } catch (error) {
    if (error.codigo === "ingreso-vencido") {
      el("clave").value = "";
      mostrarPaso("pasoClave", error.message);
    } else {
      avisar(formulario.id, error.message);
    }
  } finally {
    botones.forEach(b => { b.disabled = false; });
    formulario.removeAttribute("aria-busy");
  }
}

function terminar(respuesta) {
  if (respuesta.debeCambiarClave) location.href = "/autenticacion/cambiar-clave";
  else if (respuesta.ofrecerPasskey && passkeysDisponibles()) mostrarPaso("pasoOfertaPasskey");
  else location.href = "/inicio";
}

// Paso 1
el("pasoClave").addEventListener("submit", e => {
  e.preventDefault();
  const cedula = el("cedula").value.trim();
  const clave = el("clave").value;

  enviar(e.target, async () => {
    const r = await api("/api/auth/ingresar", { method: "POST", body: JSON.stringify({ cedula, clave }) });
    el("clave").value = "";
    if (r.paso === "listo") return terminar(r);
    if (r.paso === "configurar") return iniciarConfiguracion();
    el("opcionPasskey").hidden = !(r.passkeyDisponible && passkeysDisponibles());
    el("codigo").value = "";
    mostrarPaso("pasoCodigo");
  });
});

// Paso 2: código
el("pasoCodigo").addEventListener("submit", e => {
  e.preventDefault();
  const codigo = el("codigo").value.replace(/\s/g, "");
  enviar(e.target, async () => {
    try {
      terminar(await api("/api/auth/totp/verificar", { method: "POST", body: JSON.stringify({ codigo }) }));
    } finally {
      el("codigo").value = "";
    }
  });
});

// Paso 2: passkey
el("usarPasskey").addEventListener("click", () => enviar(el("pasoCodigo"), async () => {
  const o = await api("/api/auth/passkey/opciones", { method: "POST" });
  let credencial;
  try {
    credencial = await navigator.credentials.get({
      publicKey: {
        challenge: base64UrlABuffer(o.reto),
        rpId: o.rpId,
        allowCredentials: o.credenciales.map(id => ({ type: "public-key", id: base64UrlABuffer(id) })),
        userVerification: "required",
        timeout: o.tiempoLimite
      }
    });
  } catch (error) {
    throw new Error(explicarErrorPasskey(error, "ingreso"));
  }
  terminar(await api("/api/auth/passkey/verificar", {
    method: "POST",
    body: JSON.stringify({
      id: bufferABase64Url(credencial.rawId),
      clientDataJson: bufferABase64Url(credencial.response.clientDataJSON),
      authenticatorData: bufferABase64Url(credencial.response.authenticatorData),
      signature: bufferABase64Url(credencial.response.signature)
    })
  }));
}));

// Primera vez: configurar la app
async function iniciarConfiguracion() {
  const c = await api("/api/auth/totp/configuracion");
  el("imagenQr").src = c.imagenQr;
  el("claveManual").textContent = c.claveManual;
  el("codigoNuevo").value = "";
  mostrarPaso("pasoConfigurar");
}

el("pasoConfigurar").addEventListener("submit", e => {
  e.preventDefault();
  const codigo = el("codigoNuevo").value.replace(/\s/g, "");
  enviar(e.target, async () => {
    try {
      terminar(await api("/api/auth/totp/configurar", { method: "POST", body: JSON.stringify({ codigo }) }));
    } finally {
      el("codigoNuevo").value = "";
    }
  });
});

// Perdí mis métodos
el("irSolicitud").addEventListener("click", e => { e.preventDefault(); mostrarPaso("pasoSolicitud"); });
el("volverCodigo").addEventListener("click", e => { e.preventDefault(); mostrarPaso("pasoCodigo"); });

el("pasoSolicitud").addEventListener("submit", e => {
  e.preventDefault();
  const telefono = el("telefonoSolicitud").value.trim();
  enviar(e.target, async () => {
    await api("/api/auth/solicitar-reinicio", {
      method: "POST",
      body: JSON.stringify({ telefono, mensaje: el("mensajeSolicitud").value.trim() || null })
    });
    mostrarPaso("pasoSolicitudEnviada");
  });
});

document.querySelectorAll("[data-volver]").forEach(a => a.addEventListener("click", async e => {
  e.preventDefault();
  await api("/api/auth/salir", { method: "POST" }).catch(() => { });
  mostrarPaso("pasoClave");
}));
