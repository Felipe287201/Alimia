// Producción: el servidor pinta el plan del día y el producto terminado (vistas parciales de ProduccionController).
// Aquí se cambia de fecha, se suma lo planeado contra la capacidad mientras se escribe, se guarda el plan y se registran
// lo producido y los conteos por la API.
iniciarPestanas(el("pestanas"));

const PORCIENTO = 100;
const fechaPlan = () => el("fechaPlan").value;
const cargarPlan = async () => {
  el("plan").innerHTML = await html(`/produccion/plan?fecha=${fechaPlan()}`);
  pintarCapacidad();
};
const cargarTerminado = async () => { el("terminado").innerHTML = await html("/produccion/terminado"); };

// ---------------------------------------------------------------- Plan: planeado frente a la capacidad
function pintarCapacidad() {
  const total = [...el("plan").querySelectorAll(".cantidad-plan")].reduce((suma, c) => suma + (Number(c.value) || 0), 0);
  const capacidad = Number(el("capacidad").value) || 0;
  const porcentaje = capacidad ? total / capacidad * PORCIENTO : 0;
  const pasa = capacidad > 0 && total > capacidad;
  el("totalPlaneado").textContent = numero(total);
  el("barraCapacidad").style.width = `${Math.min(porcentaje, PORCIENTO)}%`;
  el("barraCapacidad").classList.toggle("bg-danger", pasa);
  el("avisoCapacidad").textContent = !capacidad ? "Escribe la capacidad del día"
    : pasa ? `Pasa la capacidad por ${numero(total - capacidad)}`
    : `Quedan ${numero(capacidad - total)} de ${numero(capacidad)}`;
  el("avisoCapacidad").classList.toggle("text-danger", pasa);
}

el("plan").addEventListener("input", e => { if (e.target.matches(".cantidad-plan, #capacidad")) pintarCapacidad(); });
el("fechaPlan").addEventListener("change", () => { if (fechaPlan()) intentar(cargarPlan); });

el("plan").addEventListener("submit", async e => {
  e.preventDefault();
  const lineas = [...el("plan").querySelectorAll(".cantidad-plan")]
    .map(c => ({ referenciaId: Number(c.dataset.referencia), cantidad: Number(c.value) || 0 }));
  await enviando(el("guardarPlan"), async () => {
    await api("/api/produccion/planes", {
      method: "PUT", body: JSON.stringify({ fecha: fechaPlan(), capacidad: Number(el("capacidad").value), lineas })
    });
    notificar("Ya puedes registrar lo que vaya saliendo.", "ok", "Plan guardado");
    await cargarPlan();
  }, { mensaje: "planMensaje" });
});

// ---------------------------------------------------------------- Registrar lo producido
let produccion = null;

el("plan").addEventListener("click", e => {
  const boton = e.target.closest(".registrar-producido");
  if (!boton) return;
  produccion = { planId: el("formPlan").dataset.planId, ...boton.dataset };
  abrirVentana("modalProducido", () => {
    el("tituloProducido").textContent = `Registrar lo producido · ${produccion.nombre}`;
    el("cantidadProducida").value = produccion.planeada;
  });
});

el("formProducido").addEventListener("submit", async e => {
  e.preventDefault();
  await enviando(el("guardarProducido"), async () => {
    const r = await api(`/api/produccion/planes/${produccion.planId}/referencias/${produccion.referencia}/producido`, {
      method: "POST", body: JSON.stringify({ cantidad: Number(el("cantidadProducida").value) })
    });
    dialogo("modalProducido").hide();
    notificar(r.mensaje, "ok", "Producción registrada");
    await Promise.all([cargarPlan(), cargarTerminado()]);
  }, { mensaje: "producidoMensaje" });
});

// ---------------------------------------------------------------- Producto terminado: conteo
let conteo = null;

el("terminado").addEventListener("click", e => {
  const boton = e.target.closest(".contar-terminado");
  if (!boton) return;
  conteo = boton.dataset;
  abrirVentana("modalContar", () => { el("tituloContar").textContent = `Contar · ${conteo.nombre}`; });
});

el("formContar").addEventListener("submit", async e => {
  e.preventDefault();
  await enviando(el("guardarConteo"), async () => {
    const r = await api("/api/produccion/conteos", {
      method: "POST", body: JSON.stringify({ referenciaId: Number(conteo.referencia), cantidadContada: Number(el("cantidadContada").value) })
    });
    dialogo("modalContar").hide();
    notificar(r.mensaje, "ok", "Conteo guardado");
    await cargarTerminado();
  }, { mensaje: "contarMensaje" });
});

pintarCapacidad();
