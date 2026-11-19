// Cambiar contraseña: la lista de requisitos se marca mientras se escribe y lo que falte queda como error del campo
// (setCustomValidity), así el validador común no deja enviar el formulario. La validación definitiva (incluida la de
// filtraciones en Internet) la hace el servidor.
const requisitosClave = [
  ["Al menos 12 caracteres", c => c.length >= 12],
  ["Una mayúscula", c => /\p{Lu}/u.test(c)],
  ["Una minúscula", c => /\p{Ll}/u.test(c)],
  ["Un número", c => /\d/.test(c)],
  ["Un símbolo (! ? # $ % *…)", c => /[^\p{L}\p{N}]/u.test(c)]
];

function vigilarClaveNueva(campoClave, campoConfirmacion, contenedor) {
  const pintar = () => {
    campoClave.setCustomValidity(validarClaveNueva(campoClave.value, campoConfirmacion.value) ?? "");
    const clave = campoClave.value;
    const filas = requisitosClave.map(([texto, cumple]) =>
      `<li class="${cumple(clave) ? "cumple" : ""}">${texto}</li>`);
    if (campoConfirmacion.value) {
      filas.push(`<li class="${clave === campoConfirmacion.value ? "cumple" : ""}">Las dos contraseñas coinciden</li>`);
    }
    contenedor.innerHTML = filas.join("");
  };
  campoClave.addEventListener("input", pintar);
  campoConfirmacion.addEventListener("input", pintar);
  pintar();
}

function validarClaveNueva(clave, confirmacion) {
  const falta = requisitosClave.find(([, cumple]) => !cumple(clave));
  if (falta) return `La contraseña no cumple: ${falta[0].toLowerCase()}.`;
  if (clave !== confirmacion) return "Las dos contraseñas no coinciden.";
  return null;
}

vigilarClaveNueva(el("claveNueva"), el("confirmacion"), el("requisitos"));
