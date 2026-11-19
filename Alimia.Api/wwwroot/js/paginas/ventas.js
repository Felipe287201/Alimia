// Ventas: el servidor pinta las referencias con el precio del cliente, las ventas del día, el detalle, la planilla de
// ruta y la quincena (vistas parciales de VentasController). Aquí se piden de nuevo al cambiar de cliente, de dónde
// sale la venta (planta o ruta), día, vendedor o quincena, se suman los totales mientras se escribe y se registra,
// anula o maneja la planilla por la API. El precio lo pone el servidor, no este script.
iniciarPestanas(el("pestanas"));

const CREDITO = "Credito";
// Transferencia o tarjeta: se elige a qué cuenta llegó (si hay cuentas creadas en Caja).
const PAGOS_A_CUENTA = ["Transferencia", "Tarjeta"];
const cantidades = (contenedor = el("lineasVenta")) => [...contenedor.querySelectorAll(".cantidad-venta")];
const escritas = contenedor => cantidades(contenedor).filter(c => Number(c.value) > 0);
// Las referencias con cantidad escrita, como las espera la API.
const lineasCon = contenedor => escritas(contenedor).filter(c => c.dataset.referencia)
  .map(c => ({ referenciaId: Number(c.dataset.referencia), cantidad: Number(c.value) }));
// Los insumos con cantidad escrita (solo en Nueva venta, desde la planta).
const insumosCon = contenedor => escritas(contenedor).filter(c => c.dataset.producto)
  .map(c => ({ productoId: Number(c.dataset.producto), cantidad: Number(c.value) }));

// ---------------------------------------------------------------- Nueva venta
function pintarTotal() {
  const total = cantidades().reduce((suma, c) => suma + (Number(c.value) || 0) * Number(c.dataset.precio), 0);
  el("totalVenta").textContent = pesos(total);
}

// A crédito solo con cliente: sin cliente, la opción se apaga (el servidor también lo exige).
function permitirCredito() {
  const conCliente = el("clienteVenta").value !== "";
  const credito = el("formaPago").querySelector(`option[value="${CREDITO}"]`);
  credito.disabled = !conCliente;
  if (!conCliente && el("formaPago").value === CREDITO) el("formaPago").selectedIndex = 0;
  mostrarCuenta();
}

// La cuenta oculta no se valida ni se envía.
const mostrarCuenta = () => { if (el("grupoCuenta")) el("grupoCuenta").hidden = !PAGOS_A_CUENTA.includes(el("formaPago").value); };
const cuentaElegida = () => el("grupoCuenta") && !el("grupoCuenta").hidden ? Number(el("cuentaVenta").value) : null;
el("formaPago").addEventListener("change", mostrarCuenta);

// Solo existe si quien vende tiene su planilla de hoy abierta.
const desdeRuta = () => el("origenVenta")?.value === "ruta";

const cargarLineas = async () => {
  const consulta = new URLSearchParams();
  if (el("clienteVenta").value) consulta.set("clienteId", el("clienteVenta").value);
  if (desdeRuta()) consulta.set("ruta", "true");
  el("lineasVenta").innerHTML = await html(`/ventas/precios?${consulta}`);
  pintarTotal();
};

el("clienteVenta").addEventListener("change", () => {
  permitirCredito();
  intentar(cargarLineas, "ventaMensaje");
});
el("origenVenta")?.addEventListener("change", () => intentar(cargarLineas, "ventaMensaje"));
el("lineasVenta").addEventListener("input", e => { if (e.target.matches(".cantidad-venta")) pintarTotal(); });

el("formVenta").addEventListener("submit", async e => {
  e.preventDefault();
  const lineas = lineasCon(el("lineasVenta"));
  const insumos = insumosCon(el("lineasVenta"));
  if (lineas.length + insumos.length === 0)
    return mostrarMensaje("ventaMensaje", "Escribe cuánto vendiste de al menos una referencia o un insumo.");
  const cliente = el("clienteVenta").value;
  await enviando(el("registrarVenta"), async () => {
    const r = await api("/api/ventas", {
      method: "POST",
      body: JSON.stringify({
        clienteId: cliente ? Number(cliente) : null, formaPago: el("formaPago").value, cuentaId: cuentaElegida(),
        observacion: el("observacionVenta").value.trim() || null, desdeRuta: desdeRuta(), lineas, insumos
      })
    });
    notificar(r.mensaje, "ok", "Venta registrada");
    el("observacionVenta").value = "";
    await Promise.all([cargarLineas(), cargarDia(), cargarQuincena(), cargarPlanilla()]);
  }, { mensaje: "ventaMensaje" });
});

// ---------------------------------------------------------------- Ventas del día y detalle
const cargarDia = paginarParcial(el("ventasDia"), pagina => `/ventas/dia?fecha=${el("fechaVentas").value}&pagina=${pagina}`);
el("fechaVentas").addEventListener("change", () => { if (el("fechaVentas").value) intentar(cargarDia); });

el("ventasDia").addEventListener("click", e => {
  const boton = e.target.closest(".ver-venta");
  if (!boton) return;
  intentar(async () => {
    el("detalleVenta").innerHTML = await html(`/ventas/detalle/${boton.dataset.id}`);
    el("tituloVenta").textContent = el("detalleVenta").firstElementChild.dataset.titulo;
    abrirVentana("modalVenta");
  });
});

el("detalleVenta").addEventListener("click", async e => {
  const boton = e.target.closest("#anularVenta");
  if (!boton) return;
  const motivo = el("motivoAnulacion").value.trim();
  if (!motivo) return mostrarMensaje("detalleMensaje", "Escribe por qué se anula.");
  if (!await preguntar({ titulo: "¿Anular esta venta?", texto: `${boton.dataset.vuelve} No se puede deshacer.`,
    confirmar: "Anular", peligro: true })) return;
  await enviando(boton, async () => {
    await api(`/api/ventas/${boton.dataset.id}/anular`, { method: "POST", body: JSON.stringify({ motivo }) });
    dialogo("modalVenta").hide();
    notificar(`Venta #${boton.dataset.id} anulada. ${boton.dataset.vuelve}`, "ok", "Venta anulada");
    await Promise.all([cargarLineas(), cargarDia(), cargarQuincena(), cargarPlanilla()]);
  }, { mensaje: "detalleMensaje" });
});

// ---------------------------------------------------------------- Quincena
async function cargarQuincena() {
  const [anio, mes] = el("mesQuincena").value.split("-");
  if (!anio) return;
  el("quincena").innerHTML = await html(`/ventas/quincena?anio=${anio}&mes=${Number(mes)}&numero=${el("numeroQuincena").value}`);
}
el("mesQuincena").addEventListener("change", () => intentar(cargarQuincena));
el("numeroQuincena").addEventListener("change", () => intentar(cargarQuincena));

// Forma de pago y pago de la quincena: solo el administrador tiene estas ventanas.
const quincenaElegida = () => {
  const [anio, mes] = el("mesQuincena").value.split("-");
  return { anio: Number(anio), mes: Number(mes), numero: Number(el("numeroQuincena").value) };
};

async function abrirComision({ ruta, campos, ventana, titulo }) {
  el(campos).innerHTML = await html(ruta);
  el(titulo).textContent = el(campos).firstElementChild.dataset.titulo;
  abrirVentana(ventana);
}

if (el("modalComision")) {
  el("quincena").addEventListener("click", e => {
    const forma = e.target.closest(".forma-comision");
    if (forma) return intentar(async () => {
      await abrirComision({
        ruta: `/ventas/comision/${forma.dataset.id}`, campos: "camposComision", ventana: "modalComision", titulo: "tituloComision"
      });
      filasRepetibles({ contenedor: el("filasTramos"), plantilla: el("plantillaTramo"), agregar: el("agregarTramo"), vacio: el("sinTramos") });
    });
    const pagar = e.target.closest(".pagar-comision");
    if (!pagar) return;
    const { anio, mes, numero } = quincenaElegida();
    intentar(() => abrirComision({
      ruta: `/ventas/pago-comision?vendedorId=${pagar.dataset.id}&anio=${anio}&mes=${mes}&numero=${numero}`,
      campos: "camposPagoComision", ventana: "modalPagoComision", titulo: "tituloPagoComision"
    }));
  });

  el("formComision").addEventListener("submit", async e => {
    e.preventDefault();
    const { id } = el("camposComision").firstElementChild.dataset;
    const datos = {
      tipoFijo: el("cmTipoFijo").value, valorFijo: Number(el("cmValorFijo").value),
      porcentaje: Number(el("cmPorcentaje").value), basePorcentaje: el("cmBase").value,
      tramos: [...el("filasTramos").querySelectorAll(".fila-tramo")].map(fila => ({
        desde: Number(fila.querySelector('[data-campo="desde"]').value),
        porcentaje: Number(fila.querySelector('[data-campo="porcentaje"]').value)
      }))
    };
    await enviando(el("comisionBoton"), async () => {
      await api(`/api/ventas/comisiones/${id}`, { method: "PUT", body: JSON.stringify(datos) });
      dialogo("modalComision").hide();
      notificar("La quincena se recalculó con la nueva forma de pago.", "ok", "Forma de pago guardada");
      await cargarQuincena();
    }, { mensaje: "comisionMensaje" });
  });

  el("formPagoComision").addEventListener("submit", async e => {
    e.preventDefault();
    const { id, pagar } = el("camposPagoComision").firstElementChild.dataset;
    const datos = { vendedorId: Number(id), ...quincenaElegida(), cajaId: pagar === "true" ? Number(el("pcCaja").value) : null };
    await enviando(el("pagoComisionBoton"), async () => {
      const r = await api("/api/ventas/comisiones/pagar", { method: "POST", body: JSON.stringify(datos) });
      dialogo("modalPagoComision").hide();
      notificar(r.mensaje, "ok", "Quincena pagada");
      await cargarQuincena();
    }, { mensaje: "pagoComisionMensaje" });
  });
}

// ---------------------------------------------------------------- Planilla de ruta
async function cargarPlanilla() {
  const fecha = el("fechaPlanilla").value;
  if (!fecha) return;
  const vendedor = el("vendedorPlanilla")?.value;
  el("planilla").innerHTML = await html(`/ventas/planilla?fecha=${fecha}${vendedor ? `&vendedorId=${vendedor}` : ""}`);
}
el("fechaPlanilla").addEventListener("change", () => intentar(cargarPlanilla, "planillaMensaje"));
el("vendedorPlanilla")?.addEventListener("change", () => intentar(cargarPlanilla, "planillaMensaje"));

// Tras un cargue, un cierre o una reapertura cambia la planilla y lo que hay en la planta (Nueva venta).
const refrescarPlanilla = () => Promise.all([cargarPlanilla(), cargarLineas()]);

el("planilla").addEventListener("submit", async e => {
  if (e.target.id !== "formAbrirPlanilla") return;
  e.preventDefault();
  const vendedor = el("vendedorPlanilla")?.value;
  const lista = el("listaPlanilla").value;
  await enviando(el("abrirPlanilla"), async () => {
    const r = await api("/api/ventas/planillas", {
      method: "POST",
      body: JSON.stringify({
        vendedorId: vendedor ? Number(vendedor) : null, fecha: el("fechaPlanilla").value, listaPrecioId: lista ? Number(lista) : null
      })
    });
    notificar(r.mensaje, "ok", "Planilla abierta");
    await cargarPlanilla();
  }, { mensaje: "planillaMensaje" });
});

const accionesPlanilla = {
  cargarPlanilla: boton => intentar(async () => {
    el("lineasCargue").innerHTML = await html(`/ventas/planilla/${boton.dataset.id}/cargue`);
    el("formCargue").dataset.id = boton.dataset.id;
    el("tituloCargue").textContent = boton.textContent;
    abrirVentana("modalCargue");
  }, "planillaMensaje"),

  cerrarPlanilla: boton => intentar(async () => {
    el("lineasCierre").innerHTML = await html(`/ventas/planilla/${boton.dataset.id}/cierre`);
    el("formCierre").dataset.id = boton.dataset.id;
    prepararCierre();
    abrirVentana("modalCierre");
  }, "planillaMensaje"),

  reabrirPlanilla: async boton => {
    if (!await preguntar({ titulo: "¿Reabrir esta planilla?", texto: "Lo devuelto sale otra vez de la planta y se puede volver a cerrar.",
      confirmar: "Reabrir", peligro: true })) return;
    await enviando(boton, async () => {
      await api(`/api/ventas/planillas/${boton.dataset.id}/reabrir`, { method: "POST" });
      notificar("La planilla quedó abierta otra vez.", "ok", "Planilla reabierta");
      await refrescarPlanilla();
    }, { mensaje: "planillaMensaje" });
  },

  imprimirPlanilla: () => print()
};
el("planilla").addEventListener("click", e => {
  const boton = e.target.closest("button[id]");
  if (boton) accionesPlanilla[boton.id]?.(boton);
});

el("formCargue").addEventListener("submit", async e => {
  e.preventDefault();
  const lineas = lineasCon(el("lineasCargue"));
  if (lineas.length === 0) return mostrarMensaje("cargueMensaje", "Escribe cuánto cargas de al menos una referencia.");
  await enviando(el("registrarCargue"), async () => {
    const r = await api(`/api/ventas/planillas/${el("formCargue").dataset.id}/cargues`, { method: "POST", body: JSON.stringify({ lineas }) });
    dialogo("modalCargue").hide();
    notificar(r.mensaje, "ok", "Cargue registrado");
    await refrescarPlanilla();
  }, { mensaje: "cargueMensaje" });
});

// ---------------------------------------------------------------- Cierre: lo vendido y el dinero
const campo = (fila, nombre) => Number(fila.querySelector(`[data-campo="${nombre}"]`).value) || 0;
const filasDe = selector => [...el("lineasCierre").querySelectorAll(selector)];
const numeroDe = id => Number(el(id).value) || 0;

// Lo mismo que calcula el servidor al cerrar, para verlo mientras se escribe.
function calcularCierre() {
  const productos = filasDe(".fila-cierre").reduce((suma, fila) => suma + Number(fila.dataset.precio)
    * (Number(fila.dataset.porCerrar) - campo(fila, "devoluciones") - campo(fila, "cambios") - campo(fila, "queda")), 0);
  const total = productos + numeroDe("cierreDomicilios") * numeroDe("cierreValorDomicilio") - numeroDe("cierreDescuentos");
  const sale = [...filasDe(".fila-transferencia"), ...filasDe(".fila-gasto")].reduce((suma, fila) => suma + campo(fila, "valor"), 0);
  el("totalCierre").textContent = pesos(total);
  el("efectivoCierre").textContent = pesos(total - sale);
  el("efectivoCierre").classList.toggle("text-danger", total - sale < 0);
}

// Transferencias y gastos solo están si hay cuentas o categorías de gasto creadas en Caja.
function prepararCierre() {
  [["agregarTransferencia", "filasTransferencias", "plantillaTransferencia", "sinTransferencias"],
    ["agregarGasto", "filasGastos", "plantillaGasto", "sinGastos"]].forEach(([agregar, contenedor, plantilla, vacio]) => {
    if (el(agregar)) filasRepetibles({
      contenedor: el(contenedor), plantilla: el(plantilla), agregar: el(agregar), vacio: el(vacio), alCambiar: calcularCierre
    });
  });
  calcularCierre();
}
el("lineasCierre").addEventListener("input", calcularCierre);

el("formCierre").addEventListener("submit", async e => {
  e.preventDefault();
  const lineas = filasDe(".fila-cierre").map(fila => ({
    referenciaId: Number(fila.dataset.referencia),
    devoluciones: campo(fila, "devoluciones"), cambios: campo(fila, "cambios"), queda: campo(fila, "queda")
  }));
  const descuentos = numeroDe("cierreDescuentos");
  const motivoDescuentos = el("cierreMotivoDescuentos").value.trim();
  if (descuentos > 0 && !motivoDescuentos) {
    el("cierreMotivoDescuentos").focus();
    return mostrarMensaje("cierreMensaje", "Escribe el motivo de los descuentos.");
  }
  const datos = {
    lineas, cantidadDomicilios: numeroDe("cierreDomicilios"), valorDomicilio: numeroDe("cierreValorDomicilio"),
    descuentos, motivoDescuentos: motivoDescuentos || null,
    transferencias: filasDe(".fila-transferencia").map(fila => ({ cuentaId: campo(fila, "cuenta"), valor: campo(fila, "valor") })),
    gastos: filasDe(".fila-gasto").map(fila => ({
      categoriaCajaId: campo(fila, "categoria"), valor: campo(fila, "valor"),
      descripcion: fila.querySelector('[data-campo="detalle"]').value.trim() || null
    }))
  };
  if (!await preguntar({ titulo: "¿Cerrar la planilla?",
    texto: `Total ${el("totalCierre").textContent}; efectivo a entregar ${el("efectivoCierre").textContent}. Las devoluciones vuelven a la planta. Solo el administrador puede reabrirla.`,
    confirmar: "Cerrar planilla" })) return;
  await enviando(el("confirmarCierre"), async () => {
    const r = await api(`/api/ventas/planillas/${el("formCierre").dataset.id}/cerrar`, { method: "POST", body: JSON.stringify(datos) });
    dialogo("modalCierre").hide();
    notificar(r.mensaje, "ok", "Planilla cerrada");
    await refrescarPlanilla();
  }, { mensaje: "cierreMensaje" });
});
