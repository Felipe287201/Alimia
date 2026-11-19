// Pantallas de acceso: botón para ver la contraseña y aviso de Bloq Mayús en los campos de clave
// (la vista parcial _CampoAcceso los pinta; aquí solo se les da vida).
document.querySelectorAll("[data-ver-clave]").forEach(boton => {
  const campo = document.getElementById(boton.dataset.verClave);
  const mostrar = visible => {
    campo.type = visible ? "text" : "password";
    boton.innerHTML = svgIcono(visible ? "ojo-tachado" : "ojo");
    boton.setAttribute("aria-label", visible ? "Ocultar contraseña" : "Mostrar contraseña");
  };
  boton.addEventListener("click", () => {
    mostrar(campo.type === "password");
    campo.focus();
  });
  // Al enviar el formulario la contraseña vuelve a ocultarse.
  campo.form?.addEventListener("submit", () => mostrar(false));
});

document.querySelectorAll("[data-bloq-mayus]").forEach(aviso => {
  const campo = document.getElementById(aviso.dataset.bloqMayus);
  const revisar = e => { if (e.getModifierState) aviso.hidden = !e.getModifierState("CapsLock"); };
  campo.addEventListener("keydown", revisar);
  campo.addEventListener("keyup", revisar);
  campo.addEventListener("blur", () => { aviso.hidden = true; });
});
