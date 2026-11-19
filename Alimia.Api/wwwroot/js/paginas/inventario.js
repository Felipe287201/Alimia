// Inventario: el servidor pinta alertas, tabla, consumo, pedidos y proveedores (vistas parciales de ProductosController);
// aquí se piden de nuevo al filtrar o al cambiar algo, y se manejan pestañas, selección, ventanas y gestos.
iniciarPestanas(el("pestanas"));

const filtro = { pagina: 1, tamanoPagina: Number(el("tamanoPagina").value), buscar: "", categoriaId: "", estado: "", descendente: false };
const seleccionados = new Set();

// ---------------------------------------------------------------- Tabla de insumos
async function cargarTabla() {
  const parametros = new URLSearchParams({ pagina: filtro.pagina, tamanoPagina: filtro.tamanoPagina });
  if (filtro.buscar) parametros.set("buscar", filtro.buscar);
  if (filtro.categoriaId) parametros.set("categoriaId", filtro.categoriaId);
  if (filtro.estado) parametros.set("estado", filtro.estado);
  if (filtro.descendente) parametros.set("descendente", "true");

  repartirPartes(await html(`/productos/tabla?${parametros}`), { filas: el("filas"), resumen: el("resumen"), paginacion: el("paginacion") });
  // El servidor no sabe qué hay seleccionado: se vuelve a marcar aquí.
  document.querySelectorAll(".casilla").forEach(c => marcarFila(c, seleccionados.has(Number(c.dataset.id))));
  actualizarSeleccion();
}

const cargarAlertas = async () => { el("alertas").innerHTML = await html("/productos/alertas"); };

function recargarDesdeInicio() {
  filtro.pagina = 1;
  intentar(cargarTabla);
}

paginar(el("paginacion"), pagina => {
  filtro.pagina = pagina;
  return cargarTabla();
});

function marcarFila(casilla, marcada) {
  casilla.checked = marcada;
  casilla.closest("tr").classList.toggle("table-active", marcada);
}

function actualizarSeleccion() {
  const casillas = [...document.querySelectorAll(".casilla")];
  const marcadas = casillas.filter(c => c.checked).length;
  for (const todos of [el("seleccionarTodos"), el("seleccionarTodosMovil")]) {
    todos.checked = casillas.length > 0 && marcadas === casillas.length;
    todos.indeterminate = marcadas > 0 && marcadas < casillas.length;
  }
  const n = seleccionados.size;
  el("barraSeleccion").hidden = n === 0;
  el("textoSeleccion").textContent = `${n} insumo${n === 1 ? "" : "s"} seleccionado${n === 1 ? "" : "s"}`;
}

el("filas").addEventListener("change", e => {
  if (!e.target.classList.contains("casilla")) return;
  const id = Number(e.target.dataset.id);
  e.target.checked ? seleccionados.add(id) : seleccionados.delete(id);
  marcarFila(e.target, e.target.checked);
  actualizarSeleccion();
});

function seleccionarTodos(marcar) {
  document.querySelectorAll(".casilla").forEach(c => {
    marcar ? seleccionados.add(Number(c.dataset.id)) : seleccionados.delete(Number(c.dataset.id));
    marcarFila(c, marcar);
  });
  actualizarSeleccion();
}

el("seleccionarTodos").addEventListener("change", e => seleccionarTodos(e.target.checked));
el("seleccionarTodosMovil").addEventListener("change", e => seleccionarTodos(e.target.checked));

el("filas").addEventListener("click", async e => {
  const boton = e.target.closest(".boton-borrar");
  if (!boton) return;
  if (!await preguntar({ titulo: `¿Desactivar «${boton.dataset.nombre}»?`, texto: "Dejará de aparecer en el inventario.",
    confirmar: "Desactivar", peligro: true })) return;
  await desactivar([Number(boton.dataset.id)]);
});

el("desactivarSeleccion").addEventListener("click", async () => {
  const n = seleccionados.size;
  if (!await preguntar({ titulo: `¿Desactivar ${n} insumo${n === 1 ? "" : "s"}?`, texto: "Dejarán de aparecer en el inventario.",
    confirmar: "Desactivar", peligro: true })) return;
  await desactivar([...seleccionados]);
});

async function desactivar(ids) {
  await intentar(async () => {
    for (const id of ids) {
      await api(`/api/productos/${id}`, { method: "DELETE" });
      seleccionados.delete(id);
    }
  });
  await intentar(() => Promise.all([cargarTabla(), cargarAlertas()]));
}

const ESPERA_FILTRO_MS = 300;
let espera;
el("buscar").addEventListener("input", e => {
  clearTimeout(espera);
  espera = setTimeout(() => { filtro.buscar = e.target.value.trim(); recargarDesdeInicio(); }, ESPERA_FILTRO_MS);
});

el("categoria").addEventListener("change", e => {
  filtro.categoriaId = e.target.value;
  recargarDesdeInicio();
});

el("tamanoPagina").addEventListener("change", e => {
  filtro.tamanoPagina = Number(e.target.value);
  recargarDesdeInicio();
});

el("ordenNombre").addEventListener("click", e => {
  filtro.descendente = !filtro.descendente;
  e.currentTarget.classList.toggle("descendente", filtro.descendente);
  recargarDesdeInicio();
});

function aplicarEstado(valor) {
  filtro.estado = valor;
  document.querySelectorAll("#chipsEstado .chip").forEach(c => {
    const activo = c.dataset.estado === valor;
    c.classList.toggle("btn-primary", activo);
    c.classList.toggle("btn-outline-secondary", !activo);
    c.setAttribute("aria-pressed", activo);
  });
  el("contadorFiltros").textContent = valor ? "1" : "";
  recargarDesdeInicio();
}

el("chipsEstado").addEventListener("click", e => {
  const chip = e.target.closest(".chip");
  if (chip) aplicarEstado(chip.dataset.estado);
});

// ---------------------------------------------------------------- Alertas: «Ver todos» y «Pedir»
// La cantidad va en la presentación del proveedor elegido (bultos…); la sugerida viene en la unidad de medida.
const cantidad = el("pedirCantidad");
const recalcularTotal = enlazarPrecioTotal({ cantidad, precio: el("pedirPrecio"), total: el("pedirValor") });
let pedido = null;
const proveedorPedido = () => el("pedirProveedores").querySelector('input[name="proveedor"]:checked');

function actualizarCantidad() {
  const n = Math.max(1, Math.round(Number(cantidad.value) || 1));
  cantidad.value = n;
  const { unidad, factor } = proveedorPedido().dataset;
  el("pedirCantidadTexto").textContent = `${numero(n)} ${unidad}`;
  el("pedirEquivale").textContent = unidad === pedido.unidad ? "" : `= ${numero(n * Number(factor))} ${pedido.unidad}`;
  recalcularTotal();
}

// Al elegir proveedor: su presentación, su precio y la sugerida convertida (redondeada hacia arriba).
function elegirProveedorPedido() {
  const { unidad, factor, precio } = proveedorPedido().dataset;
  el("pedirUnidad").textContent = unidad;
  el("pedirPrecio").value = precio;
  cantidad.value = Math.ceil(pedido.sugerida / Number(factor));
  el("pedirDetalle").hidden = false;
  actualizarCantidad();
}

async function abrirPedir(boton) {
  pedido = { id: boton.dataset.id, unidad: boton.dataset.unidad, sugerida: Number(boton.dataset.sugerida) };
  abrirVentana("modalPedir", () => {
    el("pedirTitulo").textContent = boton.dataset.titulo;
    el("pedirExplicacion").textContent = boton.dataset.explicacion;
    el("pedirDetalle").hidden = true;
    el("pedirProveedores").innerHTML = `<div class="small text-body-secondary">Cargando proveedores…</div>`;
  });
  el("pedirProveedores").innerHTML = await html(`/productos/proveedores?productoId=${pedido.id}`);
  el("pedirGuardar").disabled = !el("pedirProveedores").querySelector('input[name="proveedor"]');
  if (proveedorPedido()) elegirProveedorPedido();
}

el("pedirProveedores").addEventListener("change", e => { if (e.target.name === "proveedor") elegirProveedorPedido(); });

el("alertas").addEventListener("click", e => {
  const pedir = e.target.closest(".boton-pedir");
  if (pedir) intentar(() => abrirPedir(pedir), "pedirMensaje");

  const verTodos = e.target.closest(".ver-todos");
  if (!verTodos) return;
  bootstrap.Collapse.getOrCreateInstance(el("panelFiltros"), { toggle: false }).show();
  aplicarEstado(verTodos.dataset.estado);
  el("tablaInsumos").scrollIntoView({ behavior: "smooth" });
});

cantidad.addEventListener("change", actualizarCantidad);
el("pedirMenos").addEventListener("click", () => { cantidad.value = Number(cantidad.value) - 1; actualizarCantidad(); });
el("pedirMas").addEventListener("click", () => { cantidad.value = Number(cantidad.value) + 1; actualizarCantidad(); });

el("formPedir").addEventListener("submit", async e => {
  e.preventDefault();
  const proveedor = document.querySelector('input[name="proveedor"]:checked');
  await enviando(el("pedirGuardar"), async () => {
    await api("/api/pedidos", {
      method: "POST",
      body: JSON.stringify({
        productoId: Number(pedido.id), proveedorId: Number(proveedor.value), cantidad: Number(cantidad.value),
        precioUnitario: Number(el("pedirPrecio").value), valorTotal: Number(el("pedirValor").value)
      })
    });
    dialogo("modalPedir").hide();
    notificar(`${el("pedirCantidadTexto").textContent} a ${proveedor.dataset.nombre} por ${pesos(Number(el("pedirValor").value))}. Confírmalo cuando llegue.`,
      "ok", "Pedido registrado");
    await cargarPedidos();
  }, { mensaje: "pedirMensaje" });
});

// ---------------------------------------------------------------- Pedidos por confirmar (de 2 en 2)
const cargarPedidos = paginarParcial(el("pedidos"), pagina => `/productos/pedidos?pagina=${pagina}`);

el("pedidos").addEventListener("click", async e => {
  const boton = e.target.closest(".boton-confirmar");
  if (!boton || !await preguntar({ titulo: "¿Llegó el pedido?", texto: `${boton.dataset.texto} se sumarán a las existencias.`,
    confirmar: "Confirmar llegada" })) return;
  boton.disabled = true;
  const proceso = procesando("Confirmando la llegada…");
  try {
    await api(`/api/pedidos/${boton.dataset.id}/confirmar`, { method: "POST" });
    proceso.exito(`${boton.dataset.texto} sumados al inventario.`, "Llegada confirmada");
    await Promise.all([cargarPedidos(), cargarTabla(), cargarAlertas()]);
  } catch (error) {
    proceso.fallo(error.message);
    boton.disabled = false;
  }
});

// En celular: deslizar el dedo a la izquierda muestra los siguientes; a la derecha, los anteriores.
const DESLIZAMIENTO_MINIMO = 40;
const PROPORCION_HORIZONTAL = 1.5;
let inicioToque = null;
el("pedidos").addEventListener("touchstart", e => {
  inicioToque = { x: e.touches[0].clientX, y: e.touches[0].clientY };
}, { passive: true });
el("pedidos").addEventListener("touchend", e => {
  if (!inicioToque) return;
  const dx = e.changedTouches[0].clientX - inicioToque.x;
  const dy = e.changedTouches[0].clientY - inicioToque.y;
  inicioToque = null;
  // Solo cuenta si el gesto es claramente horizontal (para no estorbar al desplazar la página).
  if (Math.abs(dx) < DESLIZAMIENTO_MINIMO || Math.abs(dx) <= Math.abs(dy) * PROPORCION_HORIZONTAL) return;
  // Los botones del paginador son ‹ y ›, en ese orden.
  const [anterior, siguiente] = el("pedidos").querySelectorAll("[data-pagina]");
  const destino = dx < 0 ? siguiente : anterior;
  if (destino && !destino.disabled) destino.click();
}, { passive: true });

// ---------------------------------------------------------------- Consumo
const consumo = () => el("consumo").firstElementChild.dataset;
const periodoConsumo = () => document.querySelector('input[name="periodoConsumo"]:checked').value;

async function cargarConsumo(productoId = consumo().productoId) {
  el("consumo").innerHTML = await html(`/productos/consumo?${new URLSearchParams({ productoId, periodo: periodoConsumo() })}`);
  if (document.activeElement !== buscadorInsumo) buscadorInsumo.value = consumo().producto;
}

document.querySelectorAll('input[name="periodoConsumo"]').forEach(r => r.addEventListener("change", () => intentar(cargarConsumo)));

// Buscador de insumo de la gráfica: sin texto (o con el insumo actual) muestra los primeros.
const SUGERENCIAS_MAXIMAS = 8;
const buscadorInsumo = el("consumoBuscar");
crearBuscadorInsumos({
  entrada: buscadorInsumo,
  lista: el("consumoSugerencias"),
  buscar: async texto => {
    const parametros = new URLSearchParams({ pagina: 1, tamanoPagina: SUGERENCIAS_MAXIMAS });
    if (texto && texto !== consumo().producto) parametros.set("buscar", texto);
    const r = await api(`/api/productos?${parametros}`);
    return { elementos: r.elementos, total: r.totalRegistros };
  },
  alElegir: insumo => {
    buscadorInsumo.value = insumo.nombre;
    intentar(() => cargarConsumo(insumo.id));
  },
  // Al salir sin elegir, vuelve a mostrar el insumo de la gráfica.
  alSalir: () => { buscadorInsumo.value = consumo().producto; },
  elegidoId: () => Number(consumo().productoId),
  alFallar: error => mostrarMensaje("mensaje", error.message)
});

// ---------------------------------------------------------------- Registrar salida
let salida = null;

el("filas").addEventListener("click", e => {
  const boton = e.target.closest(".boton-salida");
  if (!boton) return;
  salida = { id: Number(boton.dataset.id), nombre: boton.dataset.nombre, unidad: boton.dataset.unidad };
  el("salidaTitulo").textContent = `Registrar salida · ${salida.nombre}`;
  el("salidaDetalle").textContent = `Existencias actuales: ${boton.dataset.existencias} ${salida.unidad}.`;
  el("salidaUnidad").textContent = salida.unidad;
  abrirVentana("modalSalida");
});

el("formSalida").addEventListener("submit", async e => {
  e.preventDefault();
  const cantidadSalida = Number(el("salidaCantidad").value);
  await enviando(el("salidaGuardar"), async () => {
    const motivo = el("salidaMotivo").selectedOptions[0];
    await api("/api/registro/salidas", {
      method: "POST", body: JSON.stringify({ productoId: salida.id, cantidad: cantidadSalida, motivo: motivo.value })
    });
    dialogo("modalSalida").hide();
    notificar(`${numero(cantidadSalida)} ${salida.unidad} de ${salida.nombre} · ${motivo.textContent}.`, "ok", "Salida registrada");
    await Promise.all([cargarTabla(), cargarAlertas(), cargarConsumo(salida.id)]);
  }, { mensaje: "salidaMensaje" });
});

// ---------------------------------------------------------------- Pestaña Proveedores
const cargarProveedores = async () => { el("filasProveedores").innerHTML = await html("/productos/lista-proveedores"); };

// El mismo formulario sirve para crear (sin id) y para editar: el servidor lo trae ya lleno.
async function abrirProveedor(id) {
  el("camposProveedor").innerHTML = await html(`/productos/proveedor${id ? `?id=${id}` : ""}`);
  const campos = el("camposProveedor").firstElementChild.dataset;
  el("tituloProveedor").textContent = campos.titulo;
  el("proveedorBoton").textContent = campos.boton;
  abrirVentana("modalProveedor");
}

el("nuevoProveedor").addEventListener("click", () => intentar(() => abrirProveedor(null)));

el("filasProveedores").addEventListener("click", async e => {
  const editar = e.target.closest(".editar-proveedor");
  if (editar) return intentar(() => abrirProveedor(editar.dataset.id));
  const desactivar = e.target.closest(".desactivar-proveedor");
  if (!desactivar || !await preguntar({ titulo: `¿Desactivar «${desactivar.dataset.nombre}»?`,
    texto: "Ya no aparecerá para pedir ni en las listas de los insumos. Sus pedidos y compras quedan en el historial.",
    confirmar: "Desactivar", peligro: true })) return;
  await intentar(async () => {
    await api(`/api/proveedores/${desactivar.dataset.id}`, { method: "DELETE" });
    notificar(`${desactivar.dataset.nombre} desactivado.`, "ok", "Proveedor desactivado");
    await cargarProveedores();
  });
});

el("formProveedor").addEventListener("submit", async e => {
  e.preventDefault();
  const valor = id => el(id).value.trim() || null;
  const { id } = el("camposProveedor").firstElementChild.dataset;
  const datos = {
    nombre: valor("prNombre"), nit: valor("prNit"), nombreContacto: valor("prContacto"),
    telefono: valor("prTelefono"), correoElectronico: valor("prCorreo"), direccion: valor("prDireccion")
  };
  await enviando(el("proveedorBoton"), async () => {
    await api(id ? `/api/proveedores/${id}` : "/api/proveedores", { method: id ? "PUT" : "POST", body: JSON.stringify(datos) });
    dialogo("modalProveedor").hide();
    notificar(`${datos.nombre}.`, "ok", id ? "Proveedor actualizado" : "Proveedor creado");
    await cargarProveedores();
  }, { mensaje: "proveedorMensaje" });
});

// ---------------------------------------------------------------- Pestaña Referencias (crear y editar son páginas aparte)
el("filasReferencias").addEventListener("click", async e => {
  const boton = e.target.closest(".desactivar-referencia");
  if (!boton || !await preguntar({ titulo: `¿Desactivar «${boton.dataset.nombre}»?`,
    texto: "Dejará de aparecer en las referencias.", confirmar: "Desactivar", peligro: true })) return;
  await intentar(async () => {
    await api(`/api/referencias/${boton.dataset.id}`, { method: "DELETE" });
    notificar(`${boton.dataset.nombre} desactivada.`, "ok", "Referencia desactivada");
    el("filasReferencias").innerHTML = await html("/productos/referencias/lista");
  });
});
