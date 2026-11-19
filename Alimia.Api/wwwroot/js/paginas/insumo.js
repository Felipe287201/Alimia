// Formulario de insumo: lo procesa el servidor. Aquí solo la vista previa (nombre, costo e imagen),
// la revisión de la imagen antes de subirla, los botones − / + de la cantidad inicial y las filas de proveedores.

// Imagen subida desde el equipo: PNG o JPG livianos (el servidor vuelve a validarlo por su contenido).
const TAMANO_MAXIMO_IMAGEN = 1024 * 1024;
const TIPOS_IMAGEN = ["image/png", "image/jpeg"];
const urlImagenGuardada = el("vistaImagen").dataset.urlGuardada || null;

function urlImagenVista() {
  const archivo = el("archivoImagen").files[0];
  if (archivo) return URL.createObjectURL(archivo);
  return el("quitarImagenGuardada").value === "true" ? null : urlImagenGuardada;
}

function actualizarVista() {
  el("vistaNombre").textContent = el("nombre").value || "Nuevo producto";
  el("vistaPrecio").textContent = pesos(Number(el("precioCompra").value) || 0);
  const url = urlImagenVista();
  el("quitarImagen").hidden = !url;
  const vista = el("vistaImagen");
  vista.textContent = "📦";
  if (!url) return;
  const imagen = document.createElement("img");
  imagen.alt = "";
  imagen.className = "w-100 h-100 object-fit-cover";
  imagen.src = url;
  imagen.addEventListener("error", () => { vista.textContent = "📦"; });
  vista.replaceChildren(imagen);
}
["nombre", "precioCompra"].forEach(id => el(id).addEventListener("input", actualizarVista));

el("archivoImagen").addEventListener("change", () => {
  const archivo = el("archivoImagen").files[0];
  const problema = !archivo ? "" : !TIPOS_IMAGEN.includes(archivo.type) ? "La imagen debe ser PNG o JPG."
    : archivo.size > TAMANO_MAXIMO_IMAGEN ? "La imagen supera 1 MB. Elige una más liviana." : "";
  mostrarMensaje("mensaje", problema);
  if (problema) el("archivoImagen").value = "";
  actualizarVista();
});

el("quitarImagen").addEventListener("click", () => {
  el("archivoImagen").value = "";
  el("quitarImagenGuardada").value = String(!!urlImagenGuardada);
  actualizarVista();
});

// Cantidad en existencia (solo al crear): botones − / + y la unidad elegida al lado.
if (el("cantidadInicial")) {
  const cambiarCantidad = paso => {
    el("cantidadInicial").value = Math.max(0, (Number(el("cantidadInicial").value) || 0) + paso);
  };
  const mostrarUnidad = () => {
    const unidad = el("unidadMedidaId");
    el("cantidadUnidad").textContent = unidad.value ? unidad.selectedOptions[0].textContent : "";
    el("cantidadUnidad").hidden = !unidad.value;
  };
  el("cantidadMenos").addEventListener("click", () => cambiarCantidad(-1));
  el("cantidadMas").addEventListener("click", () => cambiarCantidad(1));
  el("unidadMedidaId").addEventListener("change", mostrarUnidad);
  mostrarUnidad();
}

// ---------------------------------------------------------------- Proveedores y precios
// «Trae» va en la unidad de medida; si lo vende en esa misma unidad, trae 1 (y no se puede cambiar).
const filasProveedores = el("filasProveedores");

function pintarFactores() {
  const medida = el("unidadMedidaId");
  const texto = medida.value ? medida.selectedOptions[0].textContent : "—";
  filasProveedores.querySelectorAll(".fila-proveedor").forEach(fila => {
    fila.querySelector(".unidad-medida-insumo").textContent = texto;
    const factor = fila.querySelector(".factor-compra");
    const mismaUnidad = !!medida.value && fila.querySelector(".unidad-compra").value === medida.value;
    if (mismaUnidad) factor.value = 1;
    factor.readOnly = mismaUnidad;
  });
}

filasRepetibles({
  contenedor: filasProveedores, plantilla: el("plantillaProveedor"), agregar: el("agregarProveedor"),
  vacio: el("sinProveedores"), alCambiar: pintarFactores
});
filasProveedores.addEventListener("change", e => { if (e.target.classList.contains("unidad-compra")) pintarFactores(); });
el("unidadMedidaId").addEventListener("change", pintarFactores);
pintarFactores();

// Solo llega aquí si pasó la validación: un solo envío (evita registrar el insumo dos veces con doble clic).
el("formulario").addEventListener("submit", () => { el("guardar").disabled = true; });

actualizarVista();
