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
// Vender agrega la línea; Consultar muestra la prenda. Si el nombre coincide con varias, se escoge una.
const destinos = { Vender: "coincidenciasVender", Consultar: "prendaConsulta" };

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

document.querySelectorAll("form[data-modo]").forEach(formulario => {
  formulario.addEventListener("submit", e => {
    e.preventDefault();
    const entrada = formulario.querySelector("input");
    const texto = entrada.value.trim();
    entrada.value = "";
    if (texto) intentar(() => leer(formulario.dataset.modo, texto));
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

// Cambio pendiente (de Entrada › Devolución de un cliente): { ventaId, lineas, valor }. Se descuenta del total y se guarda al cobrar.
let cambio = null;
// Lo que paga el cliente. En un cambio, negativo: aún no se lleva lo que vale lo devuelto (no se puede cobrar).
const aCobrar = () => totalVenta() - (cambio?.valor ?? 0);
const textoACobrar = () => aCobrar() < 0 ? "Falta para igualar el cambio" : cambio ? "A cobrar" : "Total";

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
  el("cobrar").disabled = !hay || aCobrar() < 0;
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

// En la ventana de cobrar: el descuento (si se le rebaja) sale de lo que paga.
const descuento = () => valorPesos(el("descuento")) ?? 0;
const aPagar = () => aCobrar() - descuento();

function mostrarPago() {
  const aCuenta = PAGOS_A_CUENTA.includes(formaPago());
  if (el("grupoCuenta")) el("grupoCuenta").hidden = !aCuenta;
  el("grupoRecibido").hidden = aCuenta || aPagar() <= 0;
  el("cobrarTotal").textContent = pesos(Math.max(aPagar(), 0));
  mostrarVueltas();
}

// Las vueltas: lo que se le da al cliente de lo que entregó.
function mostrarVueltas() {
  const recibido = valorPesos(el("recibido")) ?? 0;
  const vueltas = recibido - aPagar();
  el("cambio").hidden = !recibido || vueltas < 0;
  el("valorCambio").textContent = pesos(vueltas);
}

document.querySelectorAll("input[name=formaPago]").forEach(opcion => opcion.addEventListener("change", mostrarPago));
el("descuento").addEventListener("input", mostrarPago);
el("recibido").addEventListener("input", mostrarVueltas);
// Billetes comunes: se tocan en vez de escribir con cuánto paga.
el("grupoRecibido").addEventListener("click", e => {
  const billete = e.target.closest(".billete");
  if (!billete) return;
  ponerPesos(el("recibido"), billete.dataset.valor);
  mostrarVueltas();
});
agregarRegla(el("formCobrar"), () => aPagar() < 0 ? `El descuento no puede pasar de ${pesos(aCobrar())}.` : null);

el("cobrar").addEventListener("click", () => abrirVentana("modalCobrar", mostrarPago));

el("formCobrar").addEventListener("submit", async e => {
  e.preventDefault();
  const aCuenta = PAGOS_A_CUENTA.includes(formaPago());
  const recibido = aPagar() > 0 ? valorPesos(el("recibido")) ?? 0 : 0;
  if (!aCuenta && recibido && recibido < aPagar()) {
    mostrarMensaje("cobrarMensaje", `Con ${pesos(recibido)} no alcanza: son ${pesos(aPagar())}.`);
    return;
  }
  const datos = {
    formaPago: formaPago(),
    vendedorId: Number(el("vendedorVenta").value),
    cuentaId: aCuenta && el("grupoCuenta") ? Number(el("cuentaVenta").value) : null,
    lineas: lineas().map(fila => ({ productoId: Number(fila.dataset.id), cantidad: cantidadDe(fila) })),
    cambio: cambio && { ventaId: cambio.ventaId, lineas: cambio.lineas },
    descuento: descuento()
  };
  await enviando(el("cobrarBoton"), async () => {
    const venta = await api("/api/puntoventa/ventas", { method: "POST", body: JSON.stringify(datos) });
    // El tiquete se imprime solo al abrir; su botón «Nueva venta» vuelve aquí con la venta vacía.
    location.href = `/puntoventa/tiquete/${venta.id}?volver=vender${!aCuenta && recibido ? `&recibido=${recibido}` : ""}`;
  }, { mensaje: "cobrarMensaje" });
});

// ---------------------------------------------------------------- Entrada › Devolución de un cliente
// Se busca el tiquete por su número y se escribe cuántas devuelve de cada prenda. «Devolver la plata» lo registra ya;
// «Hacer un cambio» lo pasa a Vender, donde se descuenta de lo que se lleva y se guarda al cobrar.
const devueltas = () => [...el("ventaDevolucion").querySelectorAll(".cantidad-devolucion")]
  .map(campo => ({ productoId: Number(campo.dataset.id), cantidad: Number(campo.value) || 0, precio: Number(campo.dataset.precio) }))
  .filter(linea => linea.cantidad > 0);
const valorDevuelto = lista => lista.reduce((suma, linea) => suma + linea.cantidad * linea.precio, 0);

function limpiarDevolucion() {
  el("ventaDevolucion").innerHTML = "";
  el("tiqueteDevolver").value = "";
}

el("lectorDevolver").addEventListener("submit", e => {
  e.preventDefault();
  const numero = el("tiqueteDevolver").value.trim();
  if (!numero) return;
  intentar(async () => {
    el("ventaDevolucion").innerHTML = await html(`/puntoventa/devolucion?${new URLSearchParams({ ventaId: numero })}`);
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
    el("tiqueteDevolver").focus();
  });
});

// ---------------------------------------------------------------- Prenda nueva y etiquetas
// Al terminar de imprimir se vuelve a la pestaña abierta (la de la dirección: #entrada, #consultar…).
const pestanaAbierta = () => location.hash.slice(1);
const etiquetas = (id, cantidad) => `/puntoventa/etiquetas/${id}?cantidad=${cantidad}&volver=${pestanaAbierta()}`;

el("nuevaPrenda").addEventListener("click", () => abrirVentana("modalPrenda"));

el("formPrenda").addEventListener("submit", async e => {
  e.preventDefault();
  const datos = {
    nombre: el("pNombre").value.trim(), talla: el("pTalla").value.trim(), categoria: el("pCategoria").value.trim(),
    precioVenta: valorPesos(el("pPrecio")), costo: valorPesos(el("pCosto")), cantidad: Number(el("pCantidad").value)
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

el("prendaConsulta").addEventListener("click", e => {
  const enlace = e.target.closest("#reimprimir");
  if (!enlace) return;
  e.preventDefault();
  location.href = etiquetas(enlace.dataset.id, Number(el("cantidadEtiquetas").value) || 1);
});

// ---------------------------------------------------------------- Resumen: ventas por vendedor del día escogido
// (solo lo tiene el administrador)
el("diaVendedores")?.addEventListener("change", () => {
  const dia = el("diaVendedores").value;
  if (dia) intentar(async () => { el("ventasVendedores").innerHTML = await html(`/puntoventa/vendedores?${new URLSearchParams({ dia })}`); });
});

// Inventario y categorías: solo si la persona puede verlos (si no, la vista no trae la pestaña).
if (el("tablaInventario")) {
  // ---------------------------------------------------------------- Inventario (su hoja de cálculo)
  // El servidor pinta la tabla con el filtro y el orden; aquí se piden, se marcan prendas y se edita.
  const ordenInventario = { orden: "Prenda", descendente: false };

  function filtroInventario() {
    const filtro = { buscar: el("buscarInventario").value.trim(), categoriaId: el("categoriaInventario").value,
      talla: el("tallaInventario").value, pocas: el("pocasInventario").checked, ...ordenInventario };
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
  el("tallaInventario").addEventListener("change", () => intentar(cargarInventario));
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
      el("ePrendaTalla").value = d.talla;
      el("ePrendaCategoria").value = d.categoria;
      ponerPesos(el("ePrendaPrecio"), d.precio);
      ponerPesos(el("ePrendaCosto"), Number(d.costo) > 0 ? d.costo : null);
    });
  });

  el("formEditarPrenda").addEventListener("submit", async e => {
    e.preventDefault();
    const datos = { nombre: el("ePrendaNombre").value.trim(), talla: el("ePrendaTalla").value.trim(), categoria: el("ePrendaCategoria").value.trim(),
      precioVenta: valorPesos(el("ePrendaPrecio")), costo: valorPesos(el("ePrendaCosto")) };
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
    const enHoja = document.querySelector("input[name=etiquetasFormato]:checked").value;
    location.href = `/puntoventa/etiquetas?${new URLSearchParams([...ids.map(id => ["ids", id]), ["hoja", enHoja], ["volver", "inventario"]])}`;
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
}
