// Caja: el servidor pinta las cajas con su saldo, los movimientos del día, las categorías y cada formulario (vistas
// parciales de CajaController); aquí se piden de nuevo al cambiar algo y se guarda por la API. Crear cajas y categorías
// es del administrador: a los demás la página no les trae esos botones ni ventanas.
iniciarPestanas(el("pestanas"));

const texto = id => el(id).value.trim() || null;
const datosDe = contenedor => el(contenedor).firstElementChild.dataset;

const cargarCajas = async () => { el("filasCajas").innerHTML = await html("/caja/cajas"); };
const cargarMovimientos = paginarParcial(el("movimientos"), pagina =>
  `/caja/movimientos?fecha=${el("fechaMovimientos").value}&pagina=${pagina}${el("cajaMovimientos").value ? `&cajaId=${el("cajaMovimientos").value}` : ""}`);
// Lo que cambia el saldo: las cajas y los movimientos.
const recargarSaldos = () => Promise.all([cargarCajas(), cargarMovimientos(1)]);

// El formulario lo trae el servidor (vacío o lleno); el título y el botón vienen en sus data-.
async function abrirFormulario({ ruta, campos, ventana, titulo, boton }) {
  el(campos).innerHTML = await html(ruta);
  const datos = datosDe(campos);
  if (titulo && datos.titulo) el(titulo).textContent = datos.titulo;
  if (boton && datos.boton) el(boton).textContent = datos.boton;
  abrirVentana(ventana);
}

async function desactivar({ boton, ruta, pregunta, texto, hecho, recargar }) {
  if (!await preguntar({ titulo: pregunta, texto, confirmar: "Desactivar", peligro: true })) return;
  await intentar(async () => {
    await api(ruta, { method: "DELETE" });
    notificar(`${boton.dataset.nombre}.`, "ok", hecho);
    await recargar();
  });
}

// ---------------------------------------------------------------- Movimientos
el("cajaMovimientos").addEventListener("change", () => intentar(() => cargarMovimientos(1)));
el("fechaMovimientos").addEventListener("change", () => { if (el("fechaMovimientos").value) intentar(() => cargarMovimientos(1)); });

el("nuevoMovimiento").addEventListener("click", () => intentar(() =>
  abrirFormulario({ ruta: "/caja/movimiento", campos: "camposMovimiento", ventana: "modalMovimiento" })));

// «Entra» usa categorías de ingreso; «Sale», de costo o gasto: se muestra solo su lista (la oculta no se valida).
const tipoMovimiento = () => el("camposMovimiento").querySelector('input[name="movTipo"]:checked').value;
el("camposMovimiento").addEventListener("change", e => {
  if (e.target.name !== "movTipo") return;
  el("camposMovimiento").querySelectorAll("[data-categorias]").forEach(grupo => { grupo.hidden = grupo.dataset.categorias !== tipoMovimiento(); });
});

el("formMovimiento").addEventListener("submit", async e => {
  e.preventDefault();
  const tipo = tipoMovimiento();
  const categoria = el("camposMovimiento").querySelector(`[data-categorias="${tipo}"] select`).value;
  const datos = {
    cajaId: Number(el("movCaja").value), tipo, categoriaCajaId: Number(categoria), valor: Number(el("movValor").value),
    fecha: el("movFecha").value, descripcion: texto("movDetalle")
  };
  await enviando(el("movimientoBoton"), async () => {
    await api("/api/caja/movimientos", { method: "POST", body: JSON.stringify(datos) });
    dialogo("modalMovimiento").hide();
    notificar(`${pesos(datos.valor)}.`, "ok", "Movimiento anotado");
    await recargarSaldos();
  }, { mensaje: "movimientoMensaje" });
});

// ---------------------------------------------------------------- Transferir
el("nuevaTransferencia").addEventListener("click", () => intentar(() =>
  abrirFormulario({ ruta: "/caja/transferencia", campos: "camposTransferencia", ventana: "modalTransferencia" })));

el("formTransferencia").addEventListener("submit", async e => {
  e.preventDefault();
  const datos = {
    cajaOrigenId: Number(el("trOrigen").value), cajaDestinoId: Number(el("trDestino").value),
    valor: Number(el("trValor").value), descripcion: texto("trDetalle")
  };
  await enviando(el("transferenciaBoton"), async () => {
    await api("/api/caja/transferencias", { method: "POST", body: JSON.stringify(datos) });
    dialogo("modalTransferencia").hide();
    notificar(`${pesos(datos.valor)} de ${el("trOrigen").selectedOptions[0].text.split(" · ")[0]} a ${el("trDestino").selectedOptions[0].text}.`,
      "ok", "Transferencia hecha");
    await recargarSaldos();
  }, { mensaje: "transferenciaMensaje" });
});

// ---------------------------------------------------------------- Por cobrar y por pagar
const cargarPorCobrar = paginarParcial(el("porCobrar"), pagina => `/caja/por-cobrar?pagina=${pagina}`);
const cargarPorPagar = paginarParcial(el("porPagar"), pagina => `/caja/por-pagar?pagina=${pagina}`);
let recargarCuenta = null;

// Abonar y pagar usan la misma ventana: el servidor trae lo que se debe, las cajas y a dónde se envía.
function abrirPago(ruta, recargar) {
  recargarCuenta = recargar;
  return intentar(() => abrirFormulario({ ruta, campos: "camposPago", ventana: "modalPago", titulo: "tituloPago", boton: "pagoBoton" }));
}

el("porCobrar").addEventListener("click", e => {
  const boton = e.target.closest(".abonar");
  if (boton) abrirPago(`/caja/abono/${boton.dataset.id}`, cargarPorCobrar);
});
el("porPagar").addEventListener("click", e => {
  const boton = e.target.closest(".pagar");
  if (boton) abrirPago(`/caja/pago/${boton.dataset.id}`, cargarPorPagar);
});

el("formPago").addEventListener("submit", async e => {
  e.preventDefault();
  const { ruta, titulo } = datosDe("camposPago");
  const datos = { cajaId: Number(el("pgCaja").value), valor: Number(el("pgValor").value), descripcion: texto("pgDetalle") };
  await enviando(el("pagoBoton"), async () => {
    const r = await api(ruta, { method: "POST", body: JSON.stringify(datos) });
    dialogo("modalPago").hide();
    notificar(r.mensaje, "ok", `${titulo}: ${pesos(datos.valor)}`);
    await Promise.all([recargarCuenta(), recargarSaldos()]);
  }, { mensaje: "pagoMensaje" });
});

// ---------------------------------------------------------------- Cajas (cuadrar; editar y desactivar, el administrador)
el("filasCajas").addEventListener("click", e => {
  const cuadrar = e.target.closest(".cuadrar-caja");
  if (cuadrar) return intentar(() => abrirFormulario({
    ruta: `/caja/cuadre/${cuadrar.dataset.id}`, campos: "camposCuadre", ventana: "modalCuadre", titulo: "tituloCuadre"
  }));
  const editar = e.target.closest(".editar-caja");
  if (editar) return intentar(() => abrirCaja(editar.dataset.id));
  const boton = e.target.closest(".desactivar-caja");
  if (boton) desactivar({
    boton, ruta: `/api/caja/${boton.dataset.id}`, pregunta: `¿Desactivar «${boton.dataset.nombre}»?`,
    texto: "Ya no se podrá usar. Sus movimientos quedan en el historial.", hecho: "Caja desactivada", recargar: recargarCajas
  });
});

// Diferencia mientras se escribe: positivo sobra, negativo falta.
el("camposCuadre").addEventListener("input", e => {
  if (e.target.id !== "cuSaldo") return;
  const aviso = el("cuDiferencia");
  if (e.target.value === "") { aviso.textContent = "Cuenta la plata y escribe el total."; return; }
  const diferencia = Number(e.target.value) - Number(datosDe("camposCuadre").saldo);
  aviso.textContent = diferencia === 0 ? "Cuadra." : diferencia > 0 ? `Sobran ${pesos(diferencia)}.` : `Faltan ${pesos(-diferencia)}.`;
});

el("formCuadre").addEventListener("submit", async e => {
  e.preventDefault();
  const { id } = datosDe("camposCuadre");
  const datos = { saldoContado: Number(el("cuSaldo").value), observacion: texto("cuObservacion") };
  await enviando(el("cuadreBoton"), async () => {
    const r = await api(`/api/caja/${id}/cuadre`, { method: "POST", body: JSON.stringify(datos) });
    dialogo("modalCuadre").hide();
    notificar(r.mensaje, "ok", "Cuadre guardado");
    await recargarSaldos();
  }, { mensaje: "cuadreMensaje" });
});

// Crear o quitar una caja cambia también el filtro de movimientos.
async function recargarCajas() {
  const elegida = el("cajaMovimientos").value;
  await cargarCajas();
  el("cajaMovimientos").innerHTML = await html("/caja/opciones");
  el("cajaMovimientos").value = [...el("cajaMovimientos").options].some(o => o.value === elegida) ? elegida : "";
}

const abrirCaja = id => abrirFormulario({
  ruta: `/caja/caja${id ? `?id=${id}` : ""}`, campos: "camposCaja", ventana: "modalCaja", titulo: "tituloCaja", boton: "cajaBoton"
});

if (el("modalCaja")) {
  el("nuevaCaja").addEventListener("click", () => intentar(() => abrirCaja(null)));

  // Vale: adelanto al vendedor, se descuenta de su quincena (Ventas › Quincena).
  el("nuevoVale").addEventListener("click", () => intentar(() =>
    abrirFormulario({ ruta: "/caja/vale", campos: "camposVale", ventana: "modalVale" })));

  el("formVale").addEventListener("submit", async e => {
    e.preventDefault();
    const datos = {
      cajaId: Number(el("vlCaja").value), usuarioVendedorId: Number(el("vlVendedor").value),
      valor: Number(el("vlValor").value), descripcion: texto("vlDetalle")
    };
    await enviando(el("valeBoton"), async () => {
      await api("/api/caja/vales", { method: "POST", body: JSON.stringify(datos) });
      dialogo("modalVale").hide();
      notificar(`${pesos(datos.valor)} a ${el("vlVendedor").selectedOptions[0].text}. Se descuenta de su quincena.`, "ok", "Vale dado");
      await recargarSaldos();
    }, { mensaje: "valeMensaje" });
  });

  el("formCaja").addEventListener("submit", async e => {
    e.preventDefault();
    const { id } = datosDe("camposCaja");
    const datos = {
      nombre: texto("cjNombre"), tipo: el("cjTipo").value, principal: el("cjPrincipal").checked,
      usuarioResponsableId: el("cjResponsable").value ? Number(el("cjResponsable").value) : null,
      saldoInicial: el("cjSaldo") ? Number(el("cjSaldo").value) || 0 : 0
    };
    await enviando(el("cajaBoton"), async () => {
      await api(id ? `/api/caja/${id}` : "/api/caja", { method: id ? "PUT" : "POST", body: JSON.stringify(datos) });
      dialogo("modalCaja").hide();
      notificar(`${datos.nombre}.`, "ok", id ? "Caja actualizada" : "Caja creada");
      await Promise.all([recargarCajas(), cargarMovimientos(1)]);
    }, { mensaje: "cajaMensaje" });
  });
}

// ---------------------------------------------------------------- Categorías (el administrador)
if (el("modalCategoria")) {
  const cargarCategorias = async () => { el("filasCategorias").innerHTML = await html("/caja/categorias"); };
  const abrirCategoria = id => abrirFormulario({
    ruta: `/caja/categoria${id ? `?id=${id}` : ""}`, campos: "camposCategoria", ventana: "modalCategoria",
    titulo: "tituloCategoria", boton: "categoriaBoton"
  });

  el("nuevaCategoria").addEventListener("click", () => intentar(() => abrirCategoria(null)));

  el("filasCategorias").addEventListener("click", e => {
    const editar = e.target.closest(".editar-categoria");
    if (editar) return intentar(() => abrirCategoria(editar.dataset.id));
    const boton = e.target.closest(".desactivar-categoria");
    if (boton) desactivar({
      boton, ruta: `/api/caja/categorias/${boton.dataset.id}`, pregunta: `¿Desactivar «${boton.dataset.nombre}»?`,
      texto: "Ya no se podrá elegir. Los movimientos que la usan la conservan.", hecho: "Categoría desactivada",
      recargar: cargarCategorias
    });
  });

  el("formCategoria").addEventListener("submit", async e => {
    e.preventDefault();
    const { id } = datosDe("camposCategoria");
    const datos = { nombre: texto("ctNombre"), clasificacion: el("ctClasificacion").value, area: el("ctArea").value };
    await enviando(el("categoriaBoton"), async () => {
      await api(id ? `/api/caja/categorias/${id}` : "/api/caja/categorias", { method: id ? "PUT" : "POST", body: JSON.stringify(datos) });
      dialogo("modalCategoria").hide();
      notificar(`${datos.nombre}.`, "ok", id ? "Categoría actualizada" : "Categoría creada");
      await cargarCategorias();
    }, { mensaje: "categoriaMensaje" });
  });
}
