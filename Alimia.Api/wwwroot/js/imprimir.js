// Tiquete y etiquetas de la impresora POS. Antes de imprimir se le dice a Chrome el tamaño exacto de la hoja: el ancho
// del rollo y el alto de la etiqueta, o el largo del tiquete (así no sale papel en blanco). Sin márgenes, Chrome tampoco
// agrega su encabezado ni su pie de página. La ventana de impresión se abre al cargar; al cerrarla (imprimiera o no)
// se vuelve a la pestaña de donde se mandó a imprimir.
const MILIMETROS_POR_PIXEL = 25.4 / 96;
const MARGEN_FINAL_MM = 4;

function fijarHoja() {
  const { ancho, alto } = document.body.dataset;
  const contenido = document.querySelector("main");
  const largo = alto || Math.ceil(contenido.offsetHeight * MILIMETROS_POR_PIXEL) + MARGEN_FINAL_MM;
  let hoja = el("tamanoHoja");
  if (!hoja) {
    hoja = document.createElement("style");
    hoja.id = "tamanoHoja";
    document.head.append(hoja);
  }
  hoja.textContent = `@page { size: ${ancho}mm ${largo}mm; margin: 0; }`;
}

let volviendo = false;
function volver() {
  if (volviendo) return;
  volviendo = true;
  location.href = el("volver").href;
}

// Chrome deja la página quieta mientras su ventana de impresión está abierta: al seguir, ya se cerró. «afterprint»
// queda de respaldo para los navegadores que sí lo avisan.
function imprimir() {
  fijarHoja();
  window.print();
  volver();
}

el("imprimir").addEventListener("click", imprimir);
window.addEventListener("load", imprimir);
window.addEventListener("afterprint", volver);
