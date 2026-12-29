// Punto de venta: la pistola escribe el código y pulsa Enter en el lector del modo abierto. El servidor pinta la prenda
// (vistas parciales de PuntoVentaController); aquí se arma la venta, se cobra, se registran devoluciones y cambios, y se
// abren el tiquete y las etiquetas. Solo «Vender» viene siempre: lo de cada otra pestaña corre si la página la trae
// (las vistas que tiene la empresa y puede ver la persona).
const EFECTIVO = "Efectivo";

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

Object.entries(destinos).filter(([, id]) => el(id)).forEach(([modo, id]) => el(id).addEventListener("click", e => {
  const escoger = e.target.closest("[data-escoger]");
  if (escoger) intentar(() => leer(modo, escoger.dataset.escoger));
}));

// ---------------------------------------------------------------- Vender
const lineas = () => [...el("lineasVenta").querySelectorAll("tr[data-id]")];
const cantidadDe = fila => Number(fila.querySelector(".cantidad-linea").value) || 0;
// El precio del inventario (data-precio) o, en la ventana Cobrar, el que se le pone a la prenda solo para esta venta.
const precioInventario = fila => Number(fila.dataset.precio);
const precioCobroDe = fila => el("preciosCobrar").querySelector(`[data-id="${fila.dataset.id}"]`);
const precioCobrado = fila => valorPesos(precioCobroDe(fila).querySelector(".precio-linea")) ?? 0;
const totalVenta = (precio = precioInventario) => lineas().reduce((suma, fila) => suma + cantidadDe(fila) * precio(fila), 0);

// Cambio pendiente (de Entrada › Devoluciones): { ventaId, lineas, valor }. Se descuenta del total y se guarda al cobrar.
let cambio = null;
// Identifica este cobro: si se cae la red y se vuelve a cobrar, el servidor sabe que es el mismo y no guarda otra venta.
let claveCobro = crypto.randomUUID();
// Lo que paga el cliente. En un cambio, negativo: aún no se lleva lo que vale lo devuelto (no se puede cobrar).
const aCobrar = (precio = precioInventario) => totalVenta(precio) - (cambio?.valor ?? 0);
const textoACobrar = () => aCobrar() < 0 ? "Falta para igualar el cambio" : cambio ? "A cobrar" : "Total";

function recalcular() {
  lineas().forEach(fila => { fila.querySelector(".valor-linea").textContent = pesos(cantidadDe(fila) * precioInventario(fila)); });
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
    el("preciosCobrar").append(nueva.querySelector("template").content.cloneNode(true));
  }
  mostrarMensaje("mensaje", "");
  recalcular();
}

el("lineasVenta").addEventListener("input", e => { if (e.target.matches(".cantidad-linea")) recalcular(); });
el("lineasVenta").addEventListener("click", e => {
  const quitar = e.target.closest(".quitar-linea");
  if (!quitar) return;
  const fila = quitar.closest("tr");
  precioCobroDe(fila).remove();
  fila.remove();
  recalcular();
  lectorAbierto()?.focus();
});

// Deja Vender como recién abierto, para el próximo cliente.
function empezarVenta() {
  el("lineasVenta").innerHTML = "";
  el("preciosCobrar").innerHTML = "";
  cambio = null;
  claveCobro = crypto.randomUUID();
  recalcular();
}

el("vaciarVenta").addEventListener("click", async () => {
  const texto = cambio ? "Se quitan todas las prendas escaneadas y el cambio." : "Se quitan todas las prendas escaneadas.";
  if (!await preguntar({ titulo: "¿Vaciar la venta?", texto, confirmar: "Vaciar", peligro: true })) return;
  empezarVenta();
  lectorAbierto()?.focus();
});

el("quitarCambio").addEventListener("click", () => {
  cambio = null;
  recalcular();
  lectorAbierto()?.focus();
});

// ---------------------------------------------------------------- Cobrar
// Se pueden marcar varias formas de pago: cada una tiene su fila (.parte-pago) con cuánto se pagó y a qué cuenta llegó.
const partesPago = [...document.querySelectorAll(".parte-pago")];
const formasMarcadas = () => [...document.querySelectorAll("input[name=formaPago]:checked")].map(opcion => opcion.value);
const partesMarcadas = () => partesPago.filter(parte => formasMarcadas().includes(parte.dataset.forma));
const valorParte = parte => parte.querySelector("[data-pesos]");
const cuentaParte = parte => Number(parte.querySelector("select")?.value) || null;

// En la ventana de cobrar: el descuento (si se le rebaja) sale de lo que paga.
const descuento = () => valorPesos(el("descuento")) ?? 0;
const aPagar = () => aCobrar(precioCobrado) - descuento();

const pagoRepartido = () => formasMarcadas().length > 1 && aPagar() > 0;
const sumaPartes = () => partesMarcadas().reduce((suma, parte) => suma + (valorPesos(valorParte(parte)) ?? 0), 0);

// Lo que paga en efectivo: todo o, si pagó con varias formas, su parte.
function enEfectivo() {
  const parte = partesMarcadas().find(p => p.dataset.forma === EFECTIVO);
  if (!parte) return 0;
  return pagoRepartido() ? valorPesos(valorParte(parte)) ?? 0 : Math.max(aPagar(), 0);
}

// Con dos formas basta escribir una: la otra es lo que falta.
function completarParte(escrita) {
  const [otra, ...mas] = partesMarcadas().filter(parte => parte !== escrita);
  const valor = valorPesos(valorParte(escrita));
  if (otra && !mas.length && valor !== null) ponerPesos(valorParte(otra), Math.max(aPagar() - valor, 0));
}

function mostrarPago() {
  const marcadas = partesMarcadas();
  partesPago.forEach(parte => {
    const marcada = marcadas.includes(parte);
    parte.hidden = !marcada || (!pagoRepartido() && !parte.querySelector("select"));
    parte.querySelector(".parte-valor").hidden = !pagoRepartido();
    if (!marcada) ponerPesos(valorParte(parte), null);
  });
  if (pagoRepartido()) completarParte(marcadas[0]);
  el("grupoRecibido").hidden = !marcadas.some(parte => parte.dataset.forma === EFECTIVO) || aPagar() <= 0;
  el("cobrarTotal").textContent = pesos(Math.max(aPagar(), 0));
  mostrarVueltas();
}

// Las vueltas: lo que se le da al cliente de lo que entregó.
function mostrarVueltas() {
  const recibido = valorPesos(el("recibido")) ?? 0;
  const vueltas = recibido - enEfectivo();
  el("cambio").hidden = !recibido || vueltas < 0;
  el("valorCambio").textContent = pesos(vueltas);
}

document.querySelectorAll("input[name=formaPago]").forEach(opcion => opcion.addEventListener("change", mostrarPago));
partesPago.forEach(parte => valorParte(parte).addEventListener("input", () => {
  completarParte(parte);
  mostrarVueltas();
}));
el("descuento").addEventListener("input", mostrarPago);
el("preciosCobrar").addEventListener("input", mostrarPago);
el("recibido").addEventListener("input", mostrarVueltas);
// Billetes comunes: se tocan en vez de escribir con cuánto paga.
el("grupoRecibido").addEventListener("click", e => {
  const billete = e.target.closest(".billete");
  if (!billete) return;
  ponerPesos(el("recibido"), billete.dataset.valor);
  mostrarVueltas();
});
agregarRegla(el("formCobrar"), () => aPagar() < 0 ? `El descuento no puede pasar de ${pesos(aCobrar(precioCobrado))}.` : null);
agregarRegla(el("formCobrar"), () => formasMarcadas().length === 0 ? "Elige cómo pagó." : null);
agregarRegla(el("formCobrar"), () => pagoRepartido() && sumaPartes() !== aPagar()
  ? `Lo que pagó con cada forma suma ${pesos(sumaPartes())} y son ${pesos(aPagar())}.` : null);

// Al abrir, los precios vuelven al del inventario (el formulario se limpia): se revisa otra vez su mínimo.
el("cobrar").addEventListener("click", () => abrirVentana("modalCobrar", () => {
  el("preciosCobrar").querySelectorAll(".precio-linea").forEach(revisarMinimo);
  mostrarPago();
}));

el("formCobrar").addEventListener("submit", async e => {
  e.preventDefault();
  const partes = partesMarcadas();
  const recibido = enEfectivo() > 0 ? valorPesos(el("recibido")) ?? 0 : 0;
  if (recibido && recibido < enEfectivo()) {
    mostrarMensaje("cobrarMensaje", `Con ${pesos(recibido)} no alcanza: son ${pesos(enEfectivo())} en efectivo.`);
    return;
  }
  const datos = {
    formaPago: partes[0].dataset.forma,
    vendedorId: Number(el("vendedorVenta").value),
    cuentaId: cuentaParte(partes[0]),
    pagos: pagoRepartido()
      ? partes.map(parte => ({ formaPago: parte.dataset.forma, valor: valorPesos(valorParte(parte)), cuentaId: cuentaParte(parte) }))
      : [],
    lineas: lineas().map(fila => ({ productoId: Number(fila.dataset.id), cantidad: cantidadDe(fila), precio: precioCobrado(fila) })),
    cambio: cambio && { ventaId: cambio.ventaId, lineas: cambio.lineas },
    descuento: descuento(),
    clave: claveCobro
  };
  // Mientras se cobra, ninguno de los dos botones responde.
  const boton = e.submitter ?? el("cobrarBoton");
  const otro = boton === el("soloCobrarBoton") ? el("cobrarBoton") : el("soloCobrarBoton");
  otro.disabled = true;
  await enviando(boton, async () => {
    const venta = await api("/api/puntoventa/ventas", { method: "POST", body: JSON.stringify(datos) });
    if (boton === el("soloCobrarBoton")) {
      empezarVenta();
      el("modalCobrar").addEventListener("hidden.bs.modal", () => lectorAbierto()?.focus(), { once: true });
      dialogo("modalCobrar").hide();
      notificar(`Tiquete N.º ${venta.id}, sin imprimir.`, "ok", "Venta cobrada");
      return;
    }
    // El tiquete se imprime solo al abrir; su botón «Nueva venta» vuelve aquí con la venta vacía.
    location.href = `/puntoventa/tiquete/${venta.id}?volver=vender${recibido ? `&recibido=${recibido}` : ""}`;
  }, { mensaje: "cobrarMensaje" });
  otro.disabled = false;
});

// ---------------------------------------------------------------- Entrada › Devoluciones (ventana)
// Se busca el tiquete por su número y se escribe cuántas devuelve de cada prenda. «Devolver la plata» lo registra ya;
// «Hacer un cambio» lo pasa a Vender, donde se descuenta de lo que se lleva y se guarda al cobrar.
if (el("modalDevoluciones")) {
  const devueltas = () => [...el("ventaDevolucion").querySelectorAll(".cantidad-devolucion")]
    .map(campo => ({ productoId: Number(campo.dataset.id), cantidad: Number(campo.value) || 0, precio: Number(campo.dataset.precio) }))
    .filter(linea => linea.cantidad > 0);
  const valorDevuelto = lista => lista.reduce((suma, linea) => suma + linea.cantidad * linea.precio, 0);

  function limpiarDevolucion() {
    el("ventaDevolucion").innerHTML = "";
    el("tiqueteDevolver").value = "";
  }

  // Cierra la ventana y, cuando termina de cerrarse, hace lo que sigue (ej. pasar a Vender).
  function cerrarDevoluciones(despues) {
    if (despues) el("modalDevoluciones").addEventListener("hidden.bs.modal", despues, { once: true });
    dialogo("modalDevoluciones").hide();
  }

  el("abrirDevoluciones").addEventListener("click", () => abrirVentana("modalDevoluciones", limpiarDevolucion));

  el("buscarDevolucion").addEventListener("submit", e => {
    e.preventDefault();
    const numero = el("tiqueteDevolver").value.trim();
    if (!numero) return;
    intentar(async () => {
      el("ventaDevolucion").innerHTML = await html(`/puntoventa/devolucion?${new URLSearchParams({ ventaId: numero })}`);
      mostrarMensaje("devolucionMensaje", "");
      el("ventaDevolucion").querySelector(".cantidad-devolucion:not(:disabled)")?.focus();
    }, "devolucionMensaje");
  });

  el("ventaDevolucion").addEventListener("input", e => {
    if (e.target.matches(".cantidad-devolucion")) el("valorDevolucion").textContent = pesos(valorDevuelto(devueltas()));
  });

  el("ventaDevolucion").addEventListener("submit", async e => {
    e.preventDefault();
    const lista = devueltas();
    if (lista.length === 0) {
      mostrarMensaje("devolucionMensaje", "Escribe cuántas devuelve de al menos una prenda.");
      return;
    }
    const devolucion = { ventaId: Number(e.target.dataset.venta), lineas: lista.map(({ productoId, cantidad }) => ({ productoId, cantidad })) };
    const valor = valorDevuelto(lista);
    if (e.submitter.value === "cambio") {
      cambio = { ...devolucion, valor };
      recalcular();
      cerrarDevoluciones(() => el("pestanas").querySelector('[data-pestana="vender"]').click());
      return;
    }
    if (!await preguntar({ titulo: `¿Devolverle ${pesos(valor)} al cliente?`,
      texto: "Las prendas vuelven al inventario, dejan de contar como vendidas y la plata sale de la caja.", confirmar: "Devolver" })) return;
    await enviando(e.submitter, async () => {
      const r = await api("/api/puntoventa/devoluciones", { method: "POST", body: JSON.stringify(devolucion) });
      notificar(r.mensaje, "ok", "Devolución registrada");
      cerrarDevoluciones();
    }, { mensaje: "devolucionMensaje" });
  });
}

// ---------------------------------------------------------------- Caja
// El servidor pinta la caja de hoy (_Caja): quién la tiene, la base y lo vendido, que sale solo de las ventas. Se vuelve
// a pedir al abrir la pestaña (los cobros y devoluciones cambian sin recargar) y al guardar la base. Cerrar no pide
// valores: guarda la base y lo vendido hasta ahora e imprime el resumen.
if (el("cajaAbierta")) {
  const cargarCaja = async () => { el("cajaAbierta").innerHTML = await html("/puntoventa/caja"); };

  el("pestanas").addEventListener("click", e => {
    if (e.target.closest('[data-pestana="caja"]')) intentar(cargarCaja);
  });

  // El tiquete del cierre se imprime solo al abrir; su botón vuelve a esta pestaña con la caja al día.
  const imprimirCierre = cierre => { location.href = `/puntoventa/cierre/${cierre.id}?volver=caja`; };

  el("cajaAbierta").addEventListener("submit", async e => {
    e.preventDefault();
    if (!validar(e.target, "cajaMensaje")) return;
    if (e.target.id === "formCierrePendiente") {
      const turno = { dia: e.target.dataset.dia, encargadoId: Number(el("encargadoPendiente").value) };
      await enviando(el("cerrarPendiente"), async () =>
        imprimirCierre(await api("/api/puntoventa/caja/cierres/pendiente", { method: "POST", body: JSON.stringify(turno) })),
        { mensaje: "cajaMensaje" });
      return;
    }
    await enviando(el("guardarBaseCaja"), async () => {
      const base = { valor: valorPesos(el("baseCaja")), encargadoId: Number(el("encargadoCaja").value) };
      await api("/api/puntoventa/caja/base", { method: "PUT", body: JSON.stringify(base) });
      await cargarCaja();
      notificar("La base quedó en la caja.", "ok", "Base guardada");
    }, { mensaje: "cajaMensaje" });
  });

  // Retirar plata: queda quién la sacó y para qué, y se resta del efectivo o de las transferencias. Por transferencia
  // se elige la cuenta (si hay cuentas creadas). La ventana trae debajo lo ya retirado; el administrador anula ahí uno mal escrito.
  const cargarRetiros = async () => { el("listaRetiros").innerHTML = await html("/puntoventa/caja/retiros"); };

  const formaRetiro = () => el("formRetiro").querySelector('[name="formaRetiro"]:checked').value;
  const mostrarCuentaRetiro = () => {
    if (el("grupoCuentaRetiro")) el("grupoCuentaRetiro").hidden = formaRetiro() !== "Transferencia";
  };
  el("formRetiro").addEventListener("change", mostrarCuentaRetiro);

  el("retirarCaja").addEventListener("click", () => abrirVentana("modalRetiro", () => {
    el("formRetiro").reset();
    mostrarCuentaRetiro();
    el("listaRetiros").innerHTML = "";
    intentar(cargarRetiros, "retiroMensaje");
  }));
  el("listaRetiros").addEventListener("submit", async e => {
    e.preventDefault();
    const motivo = e.target.querySelector("input").value.trim();
    await enviando(e.submitter, async () => {
      await api(`/api/puntoventa/caja/retiros/${e.target.dataset.id}/anular`, { method: "POST", body: JSON.stringify({ motivo }) });
      await Promise.all([cargarRetiros(), cargarCaja()]);
      notificar("La plata vuelve a contar en la caja.", "ok", "Retiro anulado");
    }, { mensaje: "retiroMensaje" });
  });
  el("formRetiro").addEventListener("submit", async e => {
    e.preventDefault();
    const porTransferencia = formaRetiro() === "Transferencia";
    const retiro = {
      valor: valorPesos(el("valorRetiro")), formaPago: formaRetiro(), cuentaId: porTransferencia ? Number(el("cuentaRetiro")?.value) || null : null,
      personaId: Number(el("personaRetiro").value), motivo: el("motivoRetiro").value.trim()
    };
    await enviando(el("guardarRetiro"), async () => {
      await api("/api/puntoventa/caja/retiros", { method: "POST", body: JSON.stringify(retiro) });
      dialogo("modalRetiro").hide();
      await cargarCaja();
      notificar(`Se retiraron ${pesos(retiro.valor)} ${porTransferencia ? "por transferencia" : "en efectivo"}.`, "ok", "Retiro guardado");
    }, { mensaje: "retiroMensaje" });
  });

  el("cerrarCaja").addEventListener("click", async () => {
    if (!await preguntar({ titulo: "¿Cerrar la caja?", confirmar: "Cerrar e imprimir",
      texto: "Se imprime el resumen de lo vendido hasta ahora y la caja vuelve a empezar desde este momento." })) return;
    await enviando(el("cerrarCaja"), async () => {
      imprimirCierre(await api("/api/puntoventa/caja/cierres", { method: "POST" }));
    }, { mensaje: "cajaMensaje" });
  });
}

// ---------------------------------------------------------------- Ventas del día
// Un solo día a la vez (también al imprimir). La tabla se vuelve a pedir al cambiar el día y al abrir la pestaña (los
// cobros y devoluciones cambian sin recargar); «Imprimir» lleva el día escogido.
if (el("tablaVentasDia")) {
  const rutaVentasDia = (pagina = 1) => `/puntoventa/ventas-dia?${new URLSearchParams({ dia: el("diaVentas").value, pagina })}`;
  const recargarVentasDia = paginarParcial(el("tablaVentasDia"), rutaVentasDia);

  async function cargarVentasDia() {
    const dia = el("diaVentas").value;
    if (!dia) return;
    el("imprimirVentasDia").href = `/puntoventa/ventas-dia/imprimir?${new URLSearchParams({ dia, volver: "ventas-dia" })}`;
    el("tablaVentasDia").innerHTML = await html(rutaVentasDia());
  }

  el("diaVentas").addEventListener("change", () => intentar(cargarVentasDia));
  el("pestanas").addEventListener("click", e => {
    if (e.target.closest('[data-pestana="ventas-dia"]')) intentar(recargarVentasDia);
  });

  // Buscar por prenda: en qué fechas se vendió, por páginas. Cada página pide lo último que se buscó. «Desde» y «Hasta»
  // son opcionales: vacías, busca en todas las fechas; al cambiarlas se vuelve a buscar.
  let salidasBuscadas = {};
  const rutaSalidas = (pagina = 1) => `/puntoventa/ventas-dia/prenda?${new URLSearchParams({ ...salidasBuscadas, pagina })}`;
  paginarParcial(el("salidasPrenda"), rutaSalidas, "salidasPrendaMensaje");

  el("abrirSalidasPrenda").addEventListener("click", () => abrirVentana("modalSalidasPrenda", () => {
    el("buscarSalidasPrenda").reset();
    el("hastaSalidasPrenda").min = "";
    el("salidasPrenda").innerHTML = "";
  }));

  function buscarSalidas() {
    const texto = el("textoSalidasPrenda").value.trim();
    const desde = el("desdeSalidasPrenda").value, hasta = el("hastaSalidasPrenda").value;
    if (!texto) return;
    if (desde && hasta && hasta < desde) {
      notificar("La fecha «Hasta» no puede ser antes de «Desde».", "error");
      return;
    }
    salidasBuscadas = { texto, desde, hasta };
    intentar(async () => { el("salidasPrenda").innerHTML = await html(rutaSalidas()); }, "salidasPrendaMensaje");
  }

  el("buscarSalidasPrenda").addEventListener("submit", e => {
    e.preventDefault();
    buscarSalidas();
    el("textoSalidasPrenda").select();
  });

  el("fechasSalidasPrenda").addEventListener("change", () => {
    el("hastaSalidasPrenda").min = el("desdeSalidasPrenda").value;
    buscarSalidas();
  });

  // Eliminar una venta: la ventana solo está para quien puede. Se va el tiquete completo (para una sola prenda está
  // Devoluciones) y pide la observación. Si otra persona ya la quitó, se avisa y la lista se actualiza sola.
  if (el("formEliminarVenta")) {
    el("tablaVentasDia").addEventListener("click", e => {
      const boton = e.target.closest(".eliminar-venta");
      if (!boton) return;
      const { id, prendas } = boton.dataset;
      abrirVentana("modalEliminarVenta", () => {
        el("formEliminarVenta").dataset.id = id;
        el("tituloEliminarVenta").textContent = `Eliminar la venta del tiquete N.º ${id}`;
        el("eliminarVentaPrendas").textContent = prendas;
      });
    });

    el("formEliminarVenta").addEventListener("submit", async e => {
      e.preventDefault();
      if (!validar(e.target, "eliminarVentaMensaje")) return;
      const { id } = e.target.dataset;
      const motivo = el("eliminarVentaMotivo").value.trim();
      await enviando(el("eliminarVentaBoton"), async () => {
        await api(`/api/puntoventa/ventas/${id}/eliminar`, { method: "POST", body: JSON.stringify({ motivo }) });
        dialogo("modalEliminarVenta").hide();
        notificar(`El tiquete N.º ${id} ya no cuenta como vendido.`, "ok", "Venta eliminada");
        await recargarVentasDia();
      }, { mensaje: "eliminarVentaMensaje", alFallar: () => recargarVentasDia().catch(() => { }) });
    });
  }
}

// ---------------------------------------------------------------- Prenda nueva, sumar unidades y etiquetas
// Al terminar de imprimir se vuelve a la pestaña abierta (la de la dirección: #entrada, #consultar…).
const pestanaAbierta = () => location.hash.slice(1);
const etiquetas = (id, cantidad) => `/puntoventa/etiquetas/${id}?cantidad=${cantidad}&volver=${pestanaAbierta()}`;

// Cuántas etiquetas salen de lo que llegó, según lo escogido en la ventana (_ImprimirEtiquetas): una por prenda, una
// sola para todas (todas llevan el mismo código: esa se escanea al vender) o ninguna.
function etiquetasAImprimir(prefijo, cantidad) {
  const opcion = document.querySelector(`input[name=${prefijo}Etiquetas]:checked`).value;
  if (opcion === "ninguna" || cantidad <= 0) return 0;
  return opcion === "una" ? 1 : cantidad;
}

// Después de crear o sumar: se van a imprimir las etiquetas (devuelve true) o, sin etiquetas, se cierra con el aviso.
function terminarLlegada({ ventana, prefijo, id, cantidad, aviso, titulo }) {
  const cuantas = etiquetasAImprimir(prefijo, cantidad);
  if (cuantas > 0) {
    location.href = etiquetas(id, cuantas);
    return true;
  }
  dialogo(ventana).hide();
  notificar(aviso, "ok", titulo);
  return false;
}

const sumarUnidades = (id, datos) => api(`/api/puntoventa/prendas/${id}/unidades`, { method: "POST", body: JSON.stringify(datos) });
const avisoExistencias = r => `${r.nombre}: ahora hay ${numero(r.hay)}.`;

// La ventana «Sumar unidades»: el Inventario (+) la abre con la prenda y después vuelve a pedir su tabla; Entrada la abre
// sin prenda y se escoge ahí mismo.
let prendaASumar = null;
let alSumarUnidades = null;
function elegirPrendaASumar(prenda) {
  prendaASumar = prenda;
  el("sExistencias").hidden = !prenda;
  el("sHay").textContent = prenda?.hay ?? "";
}

function abrirSumarUnidades(prenda = null, alTerminar = null) {
  alSumarUnidades = alTerminar;
  abrirVentana("modalSumarUnidades", () => {
    elegirPrendaASumar(prenda);
    el("tituloSumarUnidades").textContent = prenda ? `Sumar a ${prenda.nombre}` : "Ingresar prenda existente";
    if (el("grupoExistente")) {
      el("grupoExistente").hidden = !!prenda;
      el("prendaExistente").disabled = !!prenda;
      el("prendaExistente").setCustomValidity("");
    }
  });
}

el("formSumarUnidades")?.addEventListener("submit", async e => {
  e.preventDefault();
  const { id } = prendaASumar;
  const cantidad = Number(el("sCantidad").value);
  await enviando(el("sumarUnidadesBoton"), async () => {
    const r = await sumarUnidades(id, { cantidad, costo: valorPesos(el("sCosto")) });
    if (!terminarLlegada({ ventana: "modalSumarUnidades", prefijo: "s", id, cantidad, aviso: avisoExistencias(r), titulo: "Unidades sumadas" }))
      await alSumarUnidades?.();
  }, { mensaje: "sumarUnidadesMensaje" });
});

if (el("formPrenda")) {
  el("nuevaPrenda").addEventListener("click", () => abrirVentana("modalPrenda"));

  // Ingresar prenda existente: lo escrito solo vale si es la prenda elegida de la lista (lo revisa el validador común).
  el("ingresarExistente").addEventListener("click", () => abrirSumarUnidades());
  const campoExistente = el("prendaExistente");
  campoExistente.addEventListener("input", () =>
    campoExistente.setCustomValidity(campoExistente.value === prendaASumar?.nombre ? "" : "Elige la prenda de la lista."));
  // La pistola termina en Enter: que no envíe el formulario antes de escoger.
  campoExistente.addEventListener("keydown", e => { if (e.key === "Enter") e.preventDefault(); });

  let prendasExistentes = [];
  const mostrarElegida = () => {
    campoExistente.value = prendaASumar?.nombre ?? "";
    campoExistente.setCustomValidity("");
  };
  crearBuscadorInsumos({
    entrada: campoExistente,
    lista: el("prendaExistenteLista"),
    buscar: async texto => {
      const r = await api(`/api/puntoventa/prendas?${new URLSearchParams({ buscar: texto === prendaASumar?.nombre ? "" : texto })}`);
      prendasExistentes = r.elementos;
      // Al lado del nombre, cuántas hay (en vez del código, que en las prendas es el de barras).
      return { elementos: r.elementos.map(p => ({ id: p.id, nombre: p.nombre, codigo: `Hay ${numero(p.hay)}`, unidadMedida: "" })), total: r.totalCoincidencias };
    },
    alElegir: ({ id, nombre }) => {
      elegirPrendaASumar({ id, nombre, hay: numero(prendasExistentes.find(p => p.id === id).hay) });
      mostrarElegida();
      el("sCantidad").focus();
    },
    alSalir: mostrarElegida,
    elegidoId: () => prendaASumar && Number(prendaASumar.id),
    alFallar: error => mostrarMensaje("sumarUnidadesMensaje", error.message)
  });

  // Si ya hay una prenda con ese nombre, color y talla, se pregunta y lo que llegó se le suma (mismo código, sin otra fila).
  async function sumarAExistente(existente, datos) {
    const precio = existente.precioVenta === datos.precioVenta ? "." : ` y su precio de venta queda en ${pesos(datos.precioVenta)}.`;
    const sumar = await preguntar({ titulo: `Ya existe «${existente.nombre}»`, confirmar: "Sumar",
      texto: `Hay ${numero(existente.hay)}. Se le suman las ${numero(datos.cantidad)} que llegaron, con su mismo código${precio}` });
    if (!sumar) {
      mostrarMensaje("prendaMensaje", "Si es otra prenda, cámbiale el nombre, el color o la talla.");
      return;
    }
    const r = await sumarUnidades(existente.id, { cantidad: datos.cantidad, costo: datos.costo, precioVenta: datos.precioVenta });
    terminarLlegada({ ventana: "modalPrenda", prefijo: "p", id: existente.id, cantidad: datos.cantidad, aviso: avisoExistencias(r),
      titulo: "Unidades sumadas" });
  }

  el("formPrenda").addEventListener("submit", async e => {
    e.preventDefault();
    const datos = {
      nombre: el("pNombre").value.trim(), color: el("pColor").value.trim(), talla: el("pTalla").value.trim(),
      categoria: el("pCategoria").value.trim(), seccion: document.querySelector("[name=pSeccion]:checked").value,
      precioVenta: valorPesos(el("pPrecio")), costo: valorPesos(el("pCosto")), cantidad: Number(el("pCantidad").value)
    };
    await enviando(el("prendaBoton"), async () => {
      const existente = await api(`/api/puntoventa/prendas/existente?${new URLSearchParams({ nombre: datos.nombre, color: datos.color, talla: datos.talla })}`);
      if (existente) {
        await sumarAExistente(existente, datos);
        return;
      }
      const prenda = await api("/api/puntoventa/prendas", { method: "POST", body: JSON.stringify(datos) });
      terminarLlegada({ ventana: "modalPrenda", prefijo: "p", id: prenda.id, cantidad: prenda.cantidad,
        aviso: `${datos.nombre}: ${datos.cantidad} en existencia.`, titulo: "Prenda creada" });
    }, { mensaje: "prendaMensaje" });
  });
}

// ---------------------------------------------------------------- Entrada › Colores de la tienda
// La lista va de a 5 por página. Al cambiar alguno se vuelve a pedir la página en que se está y las opciones de cada
// lista de colores (prenda nueva, editar y filtro).
if (el("listaColores")) {
  const recargarPaginaColores = paginarParcial(el("listaColores"), pagina => `/puntoventa/colores?pagina=${pagina}`, "coloresMensaje");

  async function cargarColores() {
    await recargarPaginaColores();
    const opciones = await html("/puntoventa/colores?opciones=true");
    document.querySelectorAll(".lista-colores").forEach(lista => {
      const escogido = lista.value;
      [...lista.options].slice(1).forEach(opcion => opcion.remove());
      lista.insertAdjacentHTML("beforeend", opciones);
      lista.value = escogido;
    });
  }

  async function cambiarColores(accion, boton) {
    await enviando(boton, async () => {
      await accion();
      await cargarColores();
    }, { mensaje: "coloresMensaje" });
  }

  const datosColor = formulario => ({ nombre: formulario.elements.nombre.value.trim(), tono: formulario.elements.tono.value });

  // El tono es un círculo de la paleta o «Otro»: al escogerlo en el selector del navegador queda marcada esa opción.
  el("nuevoColorTono").addEventListener("input", () => {
    el("tonoOtro").value = el("nuevoColorTono").value;
    el("tonoOtro").checked = true;
  });

  // data-validar ya exigió el tono y el nombre.
  el("formNuevoColor").addEventListener("submit", e => {
    e.preventDefault();
    const datos = { nombre: el("nuevoColorNombre").value.trim(), tono: el("formNuevoColor").elements.tonoNuevo.value };
    cambiarColores(async () => {
      await api("/api/puntoventa/colores", { method: "POST", body: JSON.stringify(datos) });
      el("formNuevoColor").reset();
      notificar(datos.nombre, "ok", "Color creado");
    }, el("crearColorBoton"));
  });

  el("listaColores").addEventListener("submit", e => {
    e.preventDefault();
    const formulario = e.target.closest("[data-color]");
    if (!validar(formulario, "coloresMensaje")) return;
    cambiarColores(async () => {
      await api(`/api/puntoventa/colores/${formulario.dataset.color}`, { method: "PUT", body: JSON.stringify(datosColor(formulario)) });
      notificar(datosColor(formulario).nombre, "ok", "Color guardado");
    }, formulario.querySelector("[type=submit]"));
  });

  el("listaColores").addEventListener("click", async e => {
    const boton = e.target.closest(".eliminar-color");
    if (!boton || !await preguntar({ titulo: `¿Eliminar «${boton.dataset.nombre}»?`, texto: "Deja de salir al crear o editar prendas.",
      confirmar: "Eliminar", peligro: true })) return;
    cambiarColores(() => api(`/api/puntoventa/colores/${boton.closest("[data-color]").dataset.color}`, { method: "DELETE" }), boton);
  });
}

el("prendaConsulta")?.addEventListener("click", e => {
  const enlace = e.target.closest("#reimprimir");
  if (!enlace) return;
  e.preventDefault();
  location.href = etiquetas(enlace.dataset.id, Number(el("cantidadEtiquetas").value) || 1);
});

// ---------------------------------------------------------------- Resumen (solo lo tiene el administrador)
// Cuánto se vendió, quién vende más y lo más vendido entre «Desde» y «Hasta» (incluidas; iguales: un día). El calendario de «Hasta» no
// deja días antes de «Desde»; si se escribe a mano, el aviso es flotante y nada cambia.
el("filtroResumen")?.addEventListener("change", () => {
  const desde = el("desdeResumen"), hasta = el("hastaResumen");
  hasta.min = desde.value;
  if (!desde.value || !hasta.value) return;
  if (hasta.value < desde.value) {
    notificar("La fecha «Hasta» no puede ser antes de «Desde».", "error");
    return;
  }
  html(`/puntoventa/resumen?${new URLSearchParams({ desde: desde.value, hasta: hasta.value })}`)
    .then(partes => repartirPartes(partes, { total: el("totalResumen"), periodo: el("resumenPeriodo") }))
    .catch(error => notificar(error.message, "error"));
});

// Prendas por comprar: se vuelven a pedir al abrir la pestaña (las ventas y entradas cambian sin recargar).
if (el("porComprar")) {
  const recargarPorComprar = paginarParcial(el("porComprar"), pagina => `/puntoventa/resumen/por-comprar?pagina=${pagina}`);
  el("pestanas").addEventListener("click", e => {
    if (e.target.closest('[data-pestana="resumen"]')) intentar(recargarPorComprar);
  });
}

// ---------------------------------------------------------------- Meta de vendedores (solo lo tiene el administrador)
// Lo que vendió cada vendedor frente a las metas, entre «Desde» y «Hasta» (incluidas; iguales: un día), siempre dentro
// de un mismo año. El calendario de «Hasta» solo deja días entre «Desde» y el fin de su año (sin pasar de hoy); si se
// escribe a mano algo por fuera, el aviso es flotante y la tabla no cambia.
async function cargarAvanceMetas() {
  const fechas = { desde: el("desdeVendedores").value, hasta: el("hastaVendedores").value };
  if (!fechas.desde || !fechas.hasta) return;
  if (fechas.hasta < fechas.desde) {
    notificar("La fecha «Hasta» no puede ser antes de «Desde».", "error");
    return;
  }
  if (anioDe(fechas.desde) !== anioDe(fechas.hasta)) {
    notificar("Consulta un año a la vez: «Desde» y «Hasta» deben ser del mismo año.", "error");
    return;
  }
  el("ventasVendedores").innerHTML = await html(`/puntoventa/metas?${new URLSearchParams(fechas)}`);
}

// El año de una fecha del campo (aaaa-mm-dd).
const anioDe = fecha => fecha.slice(0, 4);

el("filtroMetas")?.addEventListener("change", () => {
  const desde = el("desdeVendedores"), hasta = el("hastaVendedores");
  const finDelAnio = `${anioDe(desde.value)}-12-31`;
  hasta.min = desde.value;
  hasta.max = finDelAnio < desde.max ? finDelAnio : desde.max;
  cargarAvanceMetas().catch(error => notificar(error.message, "error"));
});

// Las metas de cada sección (varias filas: prendas y cuánto gana al llegar). Al guardar, la tabla se vuelve a calcular.
// Se ven de a METAS_POR_PAGINA: las demás filas siguen en el formulario (ocultas) y se guardan todas.
const METAS_POR_PAGINA = 3;

// Pagina las filas del contenedor con su paginador (Anterior · «1 de 2» · Siguiente). Devuelve alCambiar (tras agregar
// va a la última página, donde quedó la nueva; tras quitar se queda en la actual) y mostrarFila (abre la página de una fila).
function paginarFilas(contenedor, paginador) {
  const anterior = paginador.querySelector("[data-paso='-1']"), siguiente = paginador.querySelector("[data-paso='1']");
  let pagina = 1, filasAntes = contenedor.children.length;
  const mostrar = nueva => {
    const filas = [...contenedor.children];
    const total = Math.max(Math.ceil(filas.length / METAS_POR_PAGINA), 1);
    pagina = Math.min(Math.max(nueva, 1), total);
    filas.forEach((fila, i) => { fila.hidden = Math.floor(i / METAS_POR_PAGINA) + 1 !== pagina; });
    paginador.hidden = total === 1;
    paginador.querySelector("[data-pagina-texto]").textContent = `${pagina} de ${total}`;
    anterior.disabled = pagina === 1;
    siguiente.disabled = pagina === total;
    anterior.parentElement.classList.toggle("disabled", anterior.disabled);
    siguiente.parentElement.classList.toggle("disabled", siguiente.disabled);
  };
  paginador.addEventListener("click", e => {
    const boton = e.target.closest("[data-paso]");
    if (boton) mostrar(pagina + Number(boton.dataset.paso));
  });
  mostrar(1);
  return {
    alCambiar: () => {
      const filas = contenedor.children.length;
      mostrar(filas > filasAntes ? Infinity : pagina);
      filasAntes = filas;
    },
    mostrarFila: fila => mostrar(Math.floor([...contenedor.children].indexOf(fila) / METAS_POR_PAGINA) + 1)
  };
}

const paginasMetas = [...document.querySelectorAll("[data-metas-seccion]")].map(grupo => {
  const seccion = grupo.dataset.metasSeccion;
  const contenedor = el(`filasMetas-${seccion}`);
  const paginas = paginarFilas(contenedor, el(`paginasMetas-${seccion}`));
  filasRepetibles({ contenedor, plantilla: el(`plantillaMeta-${seccion}`), agregar: el(`agregarMeta-${seccion}`),
    vacio: el(`sinMetas-${seccion}`), alCambiar: paginas.alCambiar });
  return { contenedor, ...paginas };
});

// La validación de comun.js salta lo oculto: un campo mal en otra página abre esa página y se marca aquí.
if (el("formMetas")) agregarRegla(el("formMetas"), () => {
  for (const { contenedor, mostrarFila } of paginasMetas) {
    const campo = [...contenedor.querySelectorAll("input")].find(c => !c.checkValidity() || (c.required && c.value.trim() === ""));
    if (!campo) continue;
    mostrarFila(campo.closest(".fila-meta"));
    campo.focus();
    return campo.dataset.error;
  }
  return null;
});

el("formMetas")?.addEventListener("submit", e => {
  e.preventDefault();
  const metas = [...el("formMetas").querySelectorAll("[data-metas-seccion]")].flatMap(grupo =>
    [...grupo.querySelectorAll(".fila-meta")].map(fila => ({
      seccion: grupo.dataset.metasSeccion,
      prendas: Number(fila.querySelector("[data-campo=prendas]").value),
      valor: valorPesos(fila.querySelector("[data-campo=valor]"))
    })));
  enviando(el("guardarMetas"), async () => {
    await api("/api/puntoventa/metas", { method: "PUT", body: JSON.stringify(metas) });
    if (el("ventasVendedores")) await cargarAvanceMetas();
    notificar("Quedaron guardadas.", "ok", "Metas");
  }, { mensaje: "metasMensaje" });
});

// ---------------------------------------------------------------- Quitar unidades o eliminar la prenda (ventana)
// La abren el Inventario (🗑️) y Prendas ingresadas (Corregir, con las que entraron ya escritas). Quitar resta las que sobran
// como ajuste; eliminar toda la prenda la saca del inventario (sus ventas pasadas se conservan). Sin existencias, solo eliminar toda.
const quitaUnidades = () => el("eliminarUnidades").checked;

function mostrarCuantoEliminar() {
  el("grupoQuitar").hidden = !quitaUnidades();
  el("qCantidad").disabled = !quitaUnidades();
}

let prendaAEliminar = null;
function abrirEliminarPrenda({ id, nombre, quedan, cantidad = 1 }, alTerminar) {
  prendaAEliminar = { id, nombre, alTerminar };
  abrirVentana("modalEliminarPrenda", () => {
    el("tituloEliminarPrenda").textContent = `Eliminar ${nombre}`;
    el("eliminarHay").hidden = !quedan;
    el("qHay").textContent = quedan ?? "";
    el("qCantidad").value = cantidad;
    el("eliminarUnidades").disabled = !quedan;
    el(quedan ? "eliminarUnidades" : "eliminarToda").checked = true;
    mostrarCuantoEliminar();
  });
}

document.querySelectorAll("input[name=eliminarCuanto]").forEach(opcion => opcion.addEventListener("change", mostrarCuantoEliminar));

el("formEliminarPrenda")?.addEventListener("submit", async e => {
  e.preventDefault();
  const { id, nombre, alTerminar } = prendaAEliminar;
  await enviando(el("eliminarPrendaBoton"), async () => {
    if (quitaUnidades()) {
      const r = await api(`/api/puntoventa/prendas/${id}/unidades/quitar`, { method: "POST",
        body: JSON.stringify({ cantidad: Number(el("qCantidad").value) }) });
      notificar(avisoExistencias(r), "ok", "Unidades quitadas");
    } else {
      await api(`/api/puntoventa/prendas/${id}`, { method: "DELETE" });
      notificar(nombre, "ok", "Prenda eliminada");
    }
    dialogo("modalEliminarPrenda").hide();
    await alTerminar();
  }, { mensaje: "eliminarPrendaMensaje" });
});

// ---------------------------------------------------------------- Prendas ingresadas
// Lo que llegó entre dos fechas, por páginas. Se vuelve a pedir al cambiar las fechas, al corregir y al abrir la pestaña.
if (el("tablaIngresadas")) {
  let paginaIngresadas = 1;
  const cargarIngresadas = async (pagina = paginaIngresadas) => {
    const filtro = { desde: el("desdeIngresadas").value, hasta: el("hastaIngresadas").value, pagina };
    if (!filtro.desde || !filtro.hasta) return;
    paginaIngresadas = pagina;
    el("tablaIngresadas").innerHTML = await html(`/puntoventa/ingresadas?${new URLSearchParams(filtro)}`);
  };
  paginar(el("tablaIngresadas"), cargarIngresadas);

  el("filtroIngresadas").addEventListener("change", () => {
    // Al cambiar las fechas se empieza por la primera página; si están al revés, lo avisa el servidor.
    intentar(() => cargarIngresadas(1));
  });
  el("pestanas").addEventListener("click", e => {
    if (e.target.closest('[data-pestana="ingresadas"]')) intentar(() => cargarIngresadas());
  });
  el("tablaIngresadas").addEventListener("click", e => {
    const boton = e.target.closest(".corregir-ingreso");
    if (boton) abrirEliminarPrenda(boton.dataset, () => cargarIngresadas());
  });
}

// Inventario y categorías.
if (el("tablaInventario")) {
  // ---------------------------------------------------------------- Inventario (su hoja de cálculo)
  // El servidor pinta la tabla con el filtro y el orden; aquí se piden, se marcan prendas y se edita.
  const ordenInventario = { orden: "Prenda", descendente: false };

  function filtroInventario() {
    const filtro = { buscar: el("buscarInventario").value.trim(), categoriaId: el("categoriaInventario").value,
      talla: el("tallaInventario").value, color: el("colorInventario").value, pocas: el("pocasInventario").checked, ...ordenInventario };
    return new URLSearchParams(Object.entries(filtro).filter(([, valor]) => valor !== "" && valor !== false));
  }

  // Al corregir, sumar u ordenar, la tabla se vuelve a pedir: las categorías que estaban desplegadas siguen así.
  function dejarAbierta(id) {
    const boton = el("tablaInventario").querySelector(`[data-bs-target="#${id}"]`);
    if (!boton) return;
    boton.classList.remove("collapsed");
    boton.setAttribute("aria-expanded", "true");
    el(id).classList.add("show");
  }

  async function cargarInventario() {
    const parametros = filtroInventario();
    const abiertas = [...el("tablaInventario").querySelectorAll(".accordion-collapse.show")].map(c => c.id);
    el("tablaInventario").innerHTML = await html(`/puntoventa/inventario?${parametros}`);
    abiertas.forEach(dejarAbierta);
    el("descargarInventario").href = `/puntoventa/inventario/descargar?${parametros}`;
  }

  let esperaBusqueda;
  el("buscarInventario").addEventListener("input", () => {
    clearTimeout(esperaBusqueda);
    esperaBusqueda = setTimeout(() => intentar(cargarInventario), 300);
  });
  el("categoriaInventario").addEventListener("change", () => intentar(cargarInventario));
  el("tallaInventario").addEventListener("change", () => intentar(cargarInventario));
  el("colorInventario").addEventListener("change", () => intentar(cargarInventario));
  // Ventas, entradas y devoluciones cambian las existencias sin recargar: al abrir la pestaña se vuelve a pedir.
  el("pestanas").addEventListener("click", e => {
    if (e.target.closest('[data-pestana="inventario"]')) intentar(cargarInventario);
  });
  el("pocasInventario").addEventListener("change", () => intentar(cargarInventario));
  el("filtroInventario").addEventListener("submit", e => { e.preventDefault(); intentar(cargarInventario); });

  const marcadas = () => [...el("tablaInventario").querySelectorAll(".marcar-prenda:checked")].map(c => c.value);

  el("tablaInventario").addEventListener("change", e => {
    // «Marcar todas» es de todo lo que deja ver el filtro; la del encabezado, solo de su categoría.
    const grupo = e.target.id === "marcarTodas" ? el("tablaInventario") : e.target.closest(".marcar-categoria")?.closest("table");
    grupo?.querySelectorAll(".marcar-prenda, .marcar-categoria").forEach(c => { c.checked = e.target.checked; });
  });

  el("tablaInventario").addEventListener("click", e => {
    const orden = e.target.closest("[data-orden]");
    if (orden) {
      ordenInventario.orden = orden.dataset.orden;
      ordenInventario.descendente = orden.dataset.descendente === "true";
      intentar(cargarInventario);
      return;
    }
    const sumar = e.target.closest(".sumar-prenda");
    if (sumar) {
      abrirSumarUnidades(sumar.dataset, cargarInventario);
      return;
    }
    const editar = e.target.closest(".editar-prenda");
    if (editar) abrirVentana("modalEditarPrenda", () => {
      const d = editar.dataset;
      el("formEditarPrenda").dataset.id = d.id;
      el("tituloEditarPrenda").textContent = `Editar ${d.nombre}`;
      el("ePrendaNombre").value = d.nombre;
      el("ePrendaColor").value = d.color;
      el("ePrendaTalla").value = d.talla;
      el("ePrendaCategoria").value = d.categoria;
      ponerPesos(el("ePrendaPrecio"), d.precio);
      ponerPesos(el("ePrendaCosto"), Number(d.costo) > 0 ? d.costo : null);
    });
  });

  // El administrador corrige las unidades en la misma tabla: escribe cuántas hay de verdad y Enter (o sale del cuadro).
  el("tablaInventario").addEventListener("change", e => {
    const campo = e.target.closest(".corregir-hay");
    if (!campo) return;
    intentar(async () => {
      const r = await api(`/api/puntoventa/prendas/${campo.dataset.id}/existencias`, { method: "PUT",
        body: JSON.stringify({ hay: Number(campo.value) }) });
      notificar(avisoExistencias(r), "ok", "Existencias corregidas");
      await cargarInventario();
    });
  });
  el("tablaInventario").addEventListener("keydown", e => {
    if (e.key === "Enter" && e.target.closest(".corregir-hay")) e.target.blur();
  });

  el("formEditarPrenda").addEventListener("submit", async e => {
    e.preventDefault();
    const datos = { nombre: el("ePrendaNombre").value.trim(), color: el("ePrendaColor").value.trim(), talla: el("ePrendaTalla").value.trim(),
      categoria: el("ePrendaCategoria").value.trim(),
      precioVenta: valorPesos(el("ePrendaPrecio")), costo: valorPesos(el("ePrendaCosto")) };
    await enviando(el("editarPrendaBoton"), async () => {
      await api(`/api/puntoventa/prendas/${el("formEditarPrenda").dataset.id}`, { method: "PUT", body: JSON.stringify(datos) });
      dialogo("modalEditarPrenda").hide();
      notificar(datos.nombre, "ok", "Prenda actualizada");
      await cargarInventario();
    }, { mensaje: "editarPrendaMensaje" });
  });

  el("tablaInventario").addEventListener("click", e => {
    const boton = e.target.closest(".eliminar-prenda");
    if (boton) abrirEliminarPrenda(boton.dataset, cargarInventario);
  });

  // Varias a la vez: las marcadas en la tabla («Marcar todas» marca las de todas las categorías).
  el("eliminarMarcadas").addEventListener("click", async () => {
    const ids = marcadas().map(Number);
    if (ids.length === 0) {
      notificar("Marca en la tabla las prendas que quieres eliminar.", "aviso");
      return;
    }
    const cuantas = ids.length === 1 ? "1 prenda" : `${numero(ids.length)} prendas`;
    if (!await preguntar({ titulo: `¿Eliminar ${cuantas}?`, confirmar: "Eliminar", peligro: true,
      texto: "Salen del inventario con todas sus unidades y ya no se pueden vender. Sus ventas pasadas se conservan." })) return;
    await enviando(el("eliminarMarcadas"), async () => {
      await api("/api/puntoventa/prendas/eliminar", { method: "POST", body: JSON.stringify({ ids }) });
      notificar(`${cuantas} menos en el inventario.`, "ok", "Prendas eliminadas");
      await cargarInventario();
    });
  });

  el("etiquetasLote").addEventListener("click",() => abrirVentana("modalEtiquetasLote", () => {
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
    const unaPorPrenda = document.querySelector("input[name=etiquetasCuantas]:checked").value;
    location.href = `/puntoventa/etiquetas?${new URLSearchParams([...ids.map(id => ["ids", id]), ["hoja", enHoja], ["unaPorPrenda", unaPorPrenda], ["volver", "inventario"]])}`;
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
