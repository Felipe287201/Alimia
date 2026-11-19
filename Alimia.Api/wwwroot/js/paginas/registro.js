// Registro: el formulario lo procesa el servidor. Aquí lo que se ve según Entrada, Salida o Conteo (y a dónde se
// envía), el buscador de insumos (deja el elegido en campos ocultos), el proveedor de una compra y la ventana para
// recibir pedidos.
const tipoElegido = () => document.querySelector('input[name="tipo"]:checked');
const esCompra = () => tipoElegido() === el("tipoEntrada") && el("motivoEntrada").value === "Compra";

// Un grupo oculto tampoco se envía: sus campos se desactivan (así los dos «Motivo» no chocan).
function mostrar(id, visible) {
  el(id).hidden = !visible;
  el(id).querySelectorAll("input, select").forEach(c => { c.disabled = !visible; });
}

function pintarTipo() {
  const tipo = tipoElegido();
  const esEntrada = tipo === el("tipoEntrada");
  const esConteo = tipo === el("tipoConteo");
  el("formRegistro").action = tipo.dataset.destino;
  el("explicacionRegistro").textContent = tipo.dataset.explicacion;
  el("registrar").textContent = tipo.dataset.boton;
  mostrar("grupoMotivoEntrada", esEntrada);
  mostrar("grupoMotivoSalida", tipo === el("tipoSalida"));
  mostrar("grupoCantidad", !esConteo);
  mostrar("grupoConteo", esConteo);
  mostrar("grupoVencimiento", esEntrada);
  el("columnaPedidos").hidden = !esEntrada;
  pintarCompra();
}

// Solo una compra lleva proveedor y valor. Con proveedor, la cantidad va en su presentación (bultos…).
const proveedorCompra = () => el("proveedorCompra").selectedOptions[0]?.dataset ?? {};
function pintarCompra() {
  mostrar("grupoProveedor", esCompra());
  mostrar("grupoValor", esCompra());
  const unidadMedida = insumoElegido?.unidadMedida || "—";
  const { unidad, factor } = esCompra() ? proveedorCompra() : {};
  el("unidadCantidad").textContent = unidad ?? unidadMedida;
  el("unidadPrecio").textContent = unidad ?? unidadMedida;
  const cantidad = Number(el("cantidad").value) || 0;
  el("equivaleCompra").textContent = unidad && unidad !== unidadMedida && cantidad
    ? `= ${numero(cantidad * Number(factor))} ${unidadMedida}` : "";
}

const recalcularValor = enlazarPrecioTotal({ cantidad: el("cantidad"), precio: el("precioCompra"), total: el("valorPagado") });

// Al cambiar de proveedor: su precio de lista (el valor se recalcula con la cantidad).
function elegirProveedor() {
  el("precioCompra").value = proveedorCompra().precio ?? "";
  recalcularValor();
  pintarCompra();
}

// Las opciones de «Proveedor» las pinta el servidor (con presentación y precio de cada uno).
async function cargarProveedores(elegido = "") {
  const parametros = new URLSearchParams({ productoId: insumoElegido.id });
  if (elegido) parametros.set("elegido", elegido);
  el("proveedorCompra").innerHTML = await html(`/registro/proveedores?${parametros}`);
  // Si ya había un valor escrito (formulario devuelto con errores), el precio sale de él; si no, el de la lista.
  if (el("valorPagado").value) el("valorPagado").dispatchEvent(new Event("input"));
  else elegirProveedor();
  pintarCompra();
}

let insumoElegido = el("productoId").value
  ? { id: Number(el("productoId").value), nombre: el("insumoBuscar").value, unidadMedida: el("unidadInsumo").value }
  : null;

function elegirInsumo(insumo) {
  insumoElegido = insumo;
  el("insumoBuscar").value = insumo.nombre;
  el("productoId").value = insumo.id;
  el("unidadInsumo").value = insumo.unidadMedida;
  document.querySelectorAll(".unidad-insumo").forEach(s => { s.textContent = insumo.unidadMedida || "—"; });
  el("precioCompra").value = "";
  el("valorPagado").value = "";
  el("insumoBuscar").setCustomValidity("");
  intentar(() => cargarProveedores());
}

// Lo escrito en el buscador solo vale si es el insumo elegido de la lista (el validador común lo revisa al enviar).
el("insumoBuscar").addEventListener("input", () =>
  el("insumoBuscar").setCustomValidity(el("insumoBuscar").value === insumoElegido?.nombre ? "" : "Elige el insumo de la lista."));

crearBuscadorInsumos({
  entrada: el("insumoBuscar"),
  lista: el("insumoSugerencias"),
  buscar: async texto => {
    const parametros = new URLSearchParams();
    if (texto && texto !== insumoElegido?.nombre) parametros.set("buscar", texto);
    const r = await api(`/api/registro/insumos?${parametros}`);
    return { elementos: r.elementos, total: r.totalCoincidencias };
  },
  alElegir: insumo => {
    elegirInsumo(insumo);
    el(tipoElegido() === el("tipoConteo") ? "cantidadContada" : "cantidad").focus();
  },
  // Al salir sin elegir, vuelve a mostrar el insumo elegido (o queda vacío).
  alSalir: () => {
    el("insumoBuscar").value = insumoElegido?.nombre ?? "";
    el("insumoBuscar").setCustomValidity("");
  },
  elegidoId: () => insumoElegido?.id,
  alFallar: error => mostrarMensaje("mensaje", error.message)
});

document.querySelectorAll('input[name="tipo"]').forEach(r => r.addEventListener("change", pintarTipo));
el("motivoEntrada").addEventListener("change", pintarCompra);
el("proveedorCompra").addEventListener("change", elegirProveedor);
el("cantidad").addEventListener("input", pintarCompra);

// Solo llega aquí si pasó la validación: un solo envío (evita registrar dos veces con doble clic).
el("formRegistro").addEventListener("submit", () => { el("registrar").disabled = true; });

// ---------------------------------------------------------------- Pedidos por recibir (solo en Entrada)
let pedidoARecibir = null;
const cargarPedidos = paginarParcial(el("pedidos"), pagina => `/registro/pedidos?pagina=${pagina}`);

el("pedidos").addEventListener("click", e => {
  const boton = e.target.closest("[data-recibir]");
  if (!boton) return;
  pedidoARecibir = boton.dataset;
  abrirVentana("modalRecibir", () => {
    el("tituloRecibir").textContent = `Recibir ${pedidoARecibir.producto}`;
    el("detalleRecibir").textContent = pedidoARecibir.detalle;
    el("valorPedido").value = pedidoARecibir.valor ?? "";
  });
});

el("formRecibir").addEventListener("submit", async e => {
  e.preventDefault();
  await enviando(el("confirmarRecibir"), async () => {
    await api(`/api/registro/pedidos/${pedidoARecibir.recibir}/recibir`, {
      method: "POST",
      body: JSON.stringify({
        fechaVencimiento: el("vencimientoPedido").value || null,
        valorTotal: el("valorPedido").value === "" ? null : Number(el("valorPedido").value)
      })
    });
    dialogo("modalRecibir").hide();
    notificar(pedidoARecibir.aviso, "ok", "Pedido recibido");
    await cargarPedidos();
  }, { mensaje: "recibirMensaje" });
});

pintarTipo();
// Si el servidor devolvió el formulario con errores, vuelve a traer los proveedores con el que estaba elegido.
if (insumoElegido) intentar(() => cargarProveedores(el("proveedorCompra").dataset.elegido));
