// Tiquete y etiquetas de la impresora POS. Antes de imprimir se le dice a Chrome el tamaño exacto de la hoja: el ancho
// del rollo y el largo de lo que se imprime (así no sale papel en blanco ni se parte una etiqueta); o la hoja carta con
// su margen, si las etiquetas van juntas en hojas. Con márgenes propios, Chrome no agrega su encabezado ni su pie de página. La ventana de impresión se abre al cargar; al cerrarla (imprimiera o no)
// se vuelve a la pestaña de donde se mandó a imprimir.
// La hoja del rollo nunca es más corta que ancha: si lo fuera (una sola etiqueta: 58 × 34 mm), Chrome la toma como
// horizontal y la impresora la saca de lado.
const MILIMETROS_POR_PIXEL = 25.4 / 96;
// Papel de más al final: la barra de corte está más arriba que el cabezal; con menos, al cortar se parte la última línea.
const MARGEN_FINAL_MM = 15;
// Espacio de más en cada hoja cuando el contenido se reparte: un bloque que no cabe al final de una hoja pasa entero a la siguiente.
const HOLGURA_HOJA_MM = 20;

// Con largo máximo (Ventas del día), lo largo se reparte en hojas iguales que no pasan de ese largo: una hoja más
// larga que lo que acepta la impresora sale encogida.
function largoDeHoja(largoContenido, largoMaximo) {
  if (!largoMaximo || largoContenido <= largoMaximo) return largoContenido;
  const hojas = Math.ceil(largoContenido / largoMaximo);
  return Math.min(Math.ceil(largoContenido / hojas) + HOLGURA_HOJA_MM, largoMaximo);
}

function fijarHoja() {
  const { ancho, alto, margen, largoMaximo } = document.body.dataset;
  const contenido = document.querySelector("main");
  const largoContenido = Math.ceil(contenido.offsetHeight * MILIMETROS_POR_PIXEL) + MARGEN_FINAL_MM;
  const largo = alto || Math.max(largoDeHoja(largoContenido, Number(largoMaximo)), Number(ancho));
  let hoja = el("tamanoHoja");
  if (!hoja) {
    hoja = document.createElement("style");
    hoja.id = "tamanoHoja";
    document.head.append(hoja);
  }
  hoja.textContent = `@page { size: ${ancho}mm ${largo}mm; margin: ${margen}mm; }`;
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
