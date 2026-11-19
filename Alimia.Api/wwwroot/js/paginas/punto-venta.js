// Punto de venta: la pistola escribe el código y pulsa Enter en el lector del modo abierto. El servidor pinta la prenda
// (vistas parciales de PuntoVentaController); aquí se arma la venta, se cobra, se registran devoluciones y cambios, y se
// abren el tiquete y las etiquetas.
const PAGOS_A_CUENTA = ["Transferencia", "Tarjeta"];

iniciarPestanas(el("pestanas"));

// El lector del modo abierto siempre listo para la pistola (también al cambiar de pestaña).
const lectorAbierto = () => document.querySelector("[data-seccion]:not([hidden]) form[id^=lector] input");
el("pestanas").addEventListener("click", () => lectorAbierto()?.focus());
lectorAbierto()?.focus();

async function buscar(modo, texto) {
  return html(`/puntoventa/prenda?${new URLSearchParams({ texto, modo })}`);
}

// ---------------------------------------------------------------- Lectores
// Vender agrega la línea; Entrada y Consultar muestran la prenda. Si el nombre coincide con varias, se escoge una.
const destinos = { Vender: "coincidenciasVender", Entrada: "prendaEntrada", Consultar: "prendaConsulta" };

async function leer(modo, texto) {
  const parcial = await buscar(modo, texto);
  const esLinea = modo === "Vender" && parcial.trimStart().startsWith("<tr");
  if (esLinea) {
    el(destinos.Vender).innerHTML = "";
    agregarLinea(parcial);
  } else {
    el(destinos[modo]).innerHTML = parcial;
    el(destinos[modo]).querySelector("[data-enfocar]")?.focus();
  }
}

Object.keys(destinos).forEach(modo => {
  const formulario = el(`lector${modo}`);
  formulario.addEventListener("submit", e => {
    e.preventDefault();
    const entrada = formulario.querySelector("input");
    const texto = entrada.value.trim();
    entrada.value = "";
    if (texto) intentar(() => leer(modo, texto));
    entrada.focus();
  });
});

Object.entries(destinos).forEach(([modo, id]) => el(id).addEventListener("click", e => {
  const escoger = e.target.closest("[data-escoger]");
  if (escoger) intentar(() => leer(modo, escoger.dataset.escoger));
}));

// ---------------------------------------------------------------- Vender
const lineas = () => [...el("lineasVenta").querySelectorAll("tr[data-id]")];
const cantidadDe = fila => Number(fila.querySelector(".cantidad-linea").value) || 0;
const totalVenta = () => lineas().reduce((suma, fila) => suma + cantidadDe(fila) * Number(fila.dataset.precio), 0);

// Cambio pendiente (de la pestaña Devolver): { ventaId, lineas, valor }. Se descuenta del total y se guarda al cobrar.
let cambio = null;
// Lo que paga el cliente; negativo: se le devuelve la diferencia.
const aCobrar = () => totalVenta() - (cambio?.valor ?? 0);
const textoACobrar = () => aCobrar() < 0 ? "A devolver al cliente" : cambio ? "A cobrar" : "Total";

function recalcular() {
  lineas().forEach(fila => { fila.querySelector(".valor-linea").textContent = pesos(cantidadDe(fila) * Number(fila.dataset.precio)); });
  const hay = lineas().length > 0;
  el("cambioVenta").hidden = !cambio;
  if (cambio) {
    el("cambioTiquete").textContent = cambio.ventaId;
    el("cambioValor").textContent = pesos(cambio.valor);
  }
  el("etiquetaTotal").textContent = textoACobrar();
  el("totalVenta").textContent = pesos(Math.abs(aCobrar()));
  el("ventaVacia").hidden = hay;
  el("cobrar").disabled = !hay;
  el("vaciarVenta").disabled = !hay && !cambio;
}

// La misma prenda otra vez suma 1 en su línea, sin pasar de lo que hay.
function agregarLinea(parcial) {
  const plantilla = document.createElement("template");
  plantilla.innerHTML = parcial.trim();
  const nueva = plantilla.content.firstElementChild;
  const existente = lineas().find(fila => fila.dataset.id === nueva.dataset.id);
  if (existente) {
    const cantidad = existente.querySelector(".cantidad-linea");
    if (cantidadDe(existente) >= Number(existente.dataset.existencias)) {
      mostrarMensaje("mensaje", `Solo hay ${numero(Number(existente.dataset.existencias))} de esa prenda.`);
      return;
    }
    cantidad.value = cantidadDe(existente) + 1;
  } else {
    el("lineasVenta").prepend(nueva);
  }
  mostrarMensaje("mensaje", "");
  recalcular();
}

el("lineasVenta").addEventListener("input", e => { if (e.target.matches(".cantidad-linea")) recalcular(); });
el("lineasVenta").addEventListener("click", e => {
  const quitar = e.target.closest(".quitar-linea");
  if (!quitar) return;
  quitar.closest("tr").remove();
  recalcular();
  lectorAbierto()?.focus();
});

el("vaciarVenta").addEventListener("click", async () => {
  const texto = cambio ? "Se quitan todas las prendas escaneadas y el cambio." : "Se quitan todas las prendas escaneadas.";
  if (!await preguntar({ titulo: "¿Vaciar la venta?", texto, confirmar: "Vaciar", peligro: true })) return;
  el("lineasVenta").innerHTML = "";
  cambio = null;
  recalcular();
  lectorAbierto()?.focus();
});

el("quitarCambio").addEventListener("click", () => {
  cambio = null;
  recalcular();
  lectorAbierto()?.focus();
});

// ---------------------------------------------------------------- Cobrar
const formaPago = () => document.querySelector("input[name=formaPago]:checked").value;

function mostrarPago() {
  const aCuenta = PAGOS_A_CUENTA.includes(formaPago());
  if (el("grupoCuenta")) el("grupoCuenta").hidden = !aCuenta;
  el("grupoRecibido").hidden = aCuenta || aCobrar() <= 0;
  mostrarVueltas();
}

// Las vueltas: lo que se le da al cliente de lo que entregó.
function mostrarVueltas() {
  const recibido = Number(el("recibido").value);
  const vueltas = recibido - aCobrar();
  el("cambio").hidden = !recibido || vueltas < 0;
  el("valorCambio").textContent = pesos(vueltas);
}

document.querySelectorAll("input[name=formaPago]").forEach(opcion => opcion.addEventListener("change", mostrarPago));
el("recibido").addEventListener("input", mostrarVueltas);

el("cobrar").addEventListener("click", () => abrirVentana("modalCobrar", () => {
  el("cobrarEtiqueta").textContent = aCobrar() < 0 ? "A devolver al cliente" : "Total a cobrar";
  el("cobrarTotal").textContent = pesos(Math.abs(aCobrar()));
  mostrarPago();
}));

el("formCobrar").addEventListener("submit", async e => {
  e.preventDefault();
  const aCuenta = PAGOS_A_CUENTA.includes(formaPago());
  const recibido = aCobrar() > 0 ? Number(el("recibido").value) : 0;
  if (!aCuenta && recibido && recibido < aCobrar()) {
    mostrarMensaje("cobrarMensaje", `Con ${pesos(recibido)} no alcanza: son ${pesos(aCobrar())}.`);
    return;
  }
  const datos = {
    formaPago: formaPago(),
    cuentaId: aCuenta && el("grupoCuenta") ? Number(el("cuentaVenta").value) : null,
    lineas: lineas().map(fila => ({ productoId: Number(fila.dataset.id), cantidad: cantidadDe(fila) })),
    cambio: cambio && { ventaId: cambio.ventaId, lineas: cambio.lineas }
  };
  await enviando(el("cobrarBoton"), async () => {
    const venta = await api("/api/puntoventa/ventas", { method: "POST", body: JSON.stringify(datos) });
    // El tiquete se imprime solo al abrir; su botón «Nueva venta» vuelve aquí con la venta vacía.
    location.href = `/puntoventa/tiquete/${venta.id}?volver=vender${!aCuenta && recibido ? `&recibido=${recibido}` : ""}`;
  }, { mensaje: "cobrarMensaje" });
});

// ---------------------------------------------------------------- Devolver
// Se escanea el código del tiquete (o se escribe su número) y se escribe cuántas devuelve de cada prenda. «Devolver la plata» lo registra ya;
// «Hacer un cambio» lo pasa a Vender, donde se descuenta de lo que se lleva y se guarda al cobrar.
const devueltas = () => [...el("ventaDevolucion").querySelectorAll(".cantidad-devolucion")]
  .map(campo => ({ productoId: Number(campo.dataset.id), cantidad: Number(campo.value) || 0, precio: Number(campo.dataset.precio) }))
  .filter(linea => linea.cantidad > 0);
const valorDevuelto = lista => lista.reduce((suma, linea) => suma + linea.cantidad * linea.precio, 0);

function limpiarDevolucion() {
  el("ventaDevolucion").innerHTML = "";
  el("textoDevolver").value = "";
}

el("lectorDevolver").addEventListener("submit", e => {
  e.preventDefault();
  const tiquete = el("textoDevolver").value.trim();
  if (!tiquete) return;
  intentar(async () => {
    el("ventaDevolucion").innerHTML = await html(`/puntoventa/devolucion?${new URLSearchParams({ tiquete })}`);
    mostrarMensaje("mensaje", "");
    el("ventaDevolucion").querySelector(".cantidad-devolucion:not(:disabled)")?.focus();
  });
});

el("ventaDevolucion").addEventListener("input", e => {
  if (e.target.matches(".cantidad-devolucion")) el("valorDevolucion").textContent = pesos(valorDevuelto(devueltas()));
});

el("ventaDevolucion").addEventListener("submit", async e => {
  e.preventDefault();
  const lista = devueltas();
  if (lista.length === 0) {
    mostrarMensaje("mensaje", "Escribe cuántas devuelve de al menos una prenda.");
    return;
  }
  const devolucion = { ventaId: Number(e.target.dataset.venta), lineas: lista.map(({ productoId, cantidad }) => ({ productoId, cantidad })) };
  const valor = valorDevuelto(lista);
  if (e.submitter.value === "cambio") {
    cambio = { ...devolucion, valor };
    limpiarDevolucion();
    recalcular();
    el("pestanas").querySelector('[data-pestana="vender"]').click();
    return;
  }
  if (!await preguntar({ titulo: `¿Devolverle ${pesos(valor)} al cliente?`,
    texto: "Las prendas vuelven al inventario, dejan de contar como vendidas y la plata sale de la caja.", confirmar: "Devolver" })) return;
  await enviando(e.submitter, async () => {
    const r = await api("/api/puntoventa/devoluciones", { method: "POST", body: JSON.stringify(devolucion) });
    notificar(r.mensaje, "ok", "Devolución registrada");
    limpiarDevolucion();
    el("textoDevolver").focus();
  });
});

// ---------------------------------------------------------------- Entrada y etiquetas
// Al terminar de imprimir se vuelve a la pestaña abierta (la de la dirección: #entrada, #consultar…).
const pestanaAbierta = () => location.hash.slice(1);
const etiquetas = (id, cantidad) => `/puntoventa/etiquetas/${id}?cantidad=${cantidad}&volver=${pestanaAbierta()}`;

el("nuevaPrenda").addEventListener("click", () => abrirVentana("modalPrenda"));

el("formPrenda").addEventListener("submit", async e => {
  e.preventDefault();
  const costo = el("pCosto").value;
  const datos = {
    nombre: el("pNombre").value.trim(), categoria: el("pCategoria").value.trim(), precioVenta: Number(el("pPrecio").value),
    costo: costo === "" ? null : Number(costo), cantidad: Number(el("pCantidad").value)
  };
  await enviando(el("prendaBoton"), async () => {
    const prenda = await api("/api/puntoventa/prendas", { method: "POST", body: JSON.stringify(datos) });
    if (el("pImprimir").checked && prenda.cantidad > 0) {
      location.href = etiquetas(prenda.id, prenda.cantidad);
      return;
    }
    dialogo("modalPrenda").hide();
    notificar(`${datos.nombre}: ${datos.cantidad} en existencia.`, "ok", "Prenda creada");
  }, { mensaje: "prendaMensaje" });
});

el("prendaEntrada").addEventListener("submit", async e => {
  if (e.target.id !== "formEntradaPrenda") return;
  e.preventDefault();
  const formulario = e.target;
  const cantidad = Number(el("cantidadEntrada").value);
  const valor = el("valorEntrada").value;
  const datos = { productoId: Number(formulario.dataset.id), cantidad, valorPagado: valor === "" ? null : Number(valor) };
  await enviando(el("botonEntrada"), async () => {
    const r = await api("/api/puntoventa/entradas", { method: "POST", body: JSON.stringify(datos) });
    if (el("imprimirEntrada").checked) {
      location.href = etiquetas(datos.productoId, cantidad);
      return;
    }
    notificar(r.mensaje, "ok", "Entrada registrada");
    el("prendaEntrada").innerHTML = "";
    lectorAbierto()?.focus();
  });
});

el("prendaEntrada").addEventListener("click", e => {
  if (e.target.closest("#soloEtiquetas")) {
    const cantidad = Number(el("cantidadEntrada").value) || 1;
    location.href = etiquetas(el("formEntradaPrenda").dataset.id, cantidad);
  }
});

el("prendaConsulta").addEventListener("click", e => {
  const enlace = e.target.closest("#reimprimir");
  if (!enlace) return;
  e.preventDefault();
  location.href = etiquetas(enlace.dataset.id, Number(el("cantidadEtiquetas").value) || 1);
});

// ---------------------------------------------------------------- Inventario (su hoja de cálculo)
// El servidor pinta la tabla con el filtro y el orden; aquí se piden, se marcan prendas y se edita.
const ordenInventario = { orden: "Prenda", descendente: false };

function filtroInventario() {
  const filtro = { buscar: el("buscarInventario").value.trim(), categoriaId: el("categoriaInventario").value,
    pocas: el("pocasInventario").checked, ...ordenInventario };
  return new URLSearchParams(Object.entries(filtro).filter(([, valor]) => valor !== "" && valor !== false));
}

async function cargarInventario() {
  const parametros = filtroInventario();
  el("tablaInventario").innerHTML = await html(`/puntoventa/inventario?${parametros}`);
  el("descargarInventario").href = `/puntoventa/inventario/descargar?${parametros}`;
}

let esperaBusqueda;
el("buscarInventario").addEventListener("input", () => {
  clearTimeout(esperaBusqueda);
  esperaBusqueda = setTimeout(() => intentar(cargarInventario), 300);
});
el("categoriaInventario").addEventListener("change", () => intentar(cargarInventario));
// Ventas, entradas y devoluciones cambian las existencias sin recargar: al abrir la pestaña se vuelve a pedir.
el("pestanas").addEventListener("click", e => {
  if (e.target.closest('[data-pestana="inventario"]')) intentar(cargarInventario);
});
el("pocasInventario").addEventListener("change", () => intentar(cargarInventario));
el("filtroInventario").addEventListener("submit", e => { e.preventDefault(); intentar(cargarInventario); });

const marcadas = () => [...el("tablaInventario").querySelectorAll(".marcar-prenda:checked")].map(c => c.value);

el("tablaInventario").addEventListener("change", e => {
  if (e.target.id === "marcarTodas")
    el("tablaInventario").querySelectorAll(".marcar-prenda").forEach(c => { c.checked = e.target.checked; });
});

el("tablaInventario").addEventListener("click", e => {
  const orden = e.target.closest("[data-orden]");
  if (orden) {
    ordenInventario.orden = orden.dataset.orden;
    ordenInventario.descendente = orden.dataset.descendente === "true";
    intentar(cargarInventario);
    return;
  }
  const editar = e.target.closest(".editar-prenda");
  if (editar) abrirVentana("modalEditarPrenda", () => {
    const d = editar.dataset;
    el("formEditarPrenda").dataset.id = d.id;
    el("tituloEditarPrenda").textContent = `Editar ${d.nombre}`;
    el("ePrendaNombre").value = d.nombre;
    el("ePrendaCategoria").value = d.categoria;
    el("ePrendaPrecio").value = d.precio;
    el("ePrendaCosto").value = Number(d.costo) > 0 ? d.costo : "";
  });
});

el("formEditarPrenda").addEventListener("submit", async e => {
  e.preventDefault();
  const costo = el("ePrendaCosto").value;
  const datos = { nombre: el("ePrendaNombre").value.trim(), categoria: el("ePrendaCategoria").value.trim(),
    precioVenta: Number(el("ePrendaPrecio").value), costo: costo === "" ? null : Number(costo) };
  await enviando(el("editarPrendaBoton"), async () => {
    await api(`/api/puntoventa/prendas/${el("formEditarPrenda").dataset.id}`, { method: "PUT", body: JSON.stringify(datos) });
    dialogo("modalEditarPrenda").hide();
    notificar(datos.nombre, "ok", "Prenda actualizada");
    await cargarInventario();
  }, { mensaje: "editarPrendaMensaje" });
});

el("etiquetasLote").addEventListener("click", () => abrirVentana("modalEtiquetasLote", () => {
  const cuantas = marcadas().length;
  el("cuantasMarcadas").textContent = cuantas;
  el("etiquetasMarcadas").disabled = cuantas === 0;
  el(cuantas > 0 ? "etiquetasMarcadas" : "etiquetasTodas").checked = true;
}));

el("formEtiquetasLote").addEventListener("submit", e => {
  e.preventDefault();
  const soloMarcadas = document.querySelector("input[name=etiquetasCuales]:checked").value === "marcadas";
  const ids = soloMarcadas ? marcadas() : [];
  location.href = `/puntoventa/etiquetas?${new URLSearchParams([...ids.map(id => ["ids", id]), ["volver", "inventario"]])}`;
});

// ---------------------------------------------------------------- Categorías de la tienda
// Al cerrar, si algo cambió, la página se recarga para que el filtro y las sugerencias traigan las nuevas.
let categoriasCambiaron = false;
const cargarCategorias = async () => { el("listaCategorias").innerHTML = await html("/puntoventa/categorias"); };

async function cambiarCategorias(accion, boton) {
  await enviando(boton, async () => {
    await accion();
    categoriasCambiaron = true;
    await cargarCategorias();
  }, { mensaje: "categoriasMensaje" });
}

el("abrirCategorias").addEventListener("click", () => intentar(async () => {
  await cargarCategorias();
  abrirVentana("modalCategorias");
}));

el("formNuevaCategoria").addEventListener("submit", e => {
  e.preventDefault();
  const nombre = el("nuevaCategoria").value.trim();
  cambiarCategorias(async () => {
    await api("/api/puntoventa/categorias", { method: "POST", body: JSON.stringify({ nombre }) });
    el("nuevaCategoria").value = "";
  }, el("crearCategoriaBoton"));
});

el("listaCategorias").addEventListener("submit", e => {
  e.preventDefault();
  const formulario = e.target.closest("[data-categoria]");
  const nombre = formulario.querySelector("input").value.trim();
  if (!nombre) { mostrarMensaje("categoriasMensaje", "Escribe el nombre de la categoría."); return; }
  cambiarCategorias(() => api(`/api/puntoventa/categorias/${formulario.dataset.categoria}`, { method: "PUT", body: JSON.stringify({ nombre }) }),
    formulario.querySelector("[type=submit]"));
});

el("listaCategorias").addEventListener("click", async e => {
  const boton = e.target.closest(".desactivar-categoria");
  if (!boton || !await preguntar({ titulo: `¿Desactivar «${boton.dataset.nombre}»?`, texto: "Deja de salir al crear o editar prendas.",
    confirmar: "Desactivar", peligro: true })) return;
  cambiarCategorias(() => api(`/api/puntoventa/categorias/${boton.closest("[data-categoria]").dataset.categoria}`, { method: "DELETE" }), boton);
});

el("modalCategorias").addEventListener("hidden.bs.modal", () => { if (categoriasCambiaron) location.reload(); });
