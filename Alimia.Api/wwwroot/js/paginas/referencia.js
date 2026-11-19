// Formulario de referencia: lo procesa el servidor. Aquí las filas de la receta (filasRepetibles) y el costo mientras
// se escribe: cada insumo trae su costo de hoy por unidad de medida (data-costo); el servidor lo recalcula en la lista.
const filasReceta = el("filasReceta");
const PORCIENTO = 100;

function calcularCosto() {
  let costoReceta = 0;
  filasReceta.querySelectorAll(".fila-receta").forEach(fila => {
    const insumo = fila.querySelector(".insumo-receta").selectedOptions[0];
    const cantidad = Number(fila.querySelector(".cantidad-receta").value) || 0;
    const costo = insumo?.value ? Number(insumo.dataset.costo) * cantidad : 0;
    fila.querySelector(".unidad-receta").textContent = insumo?.value ? insumo.dataset.unidad : "—";
    fila.querySelector(".costo-receta").textContent = insumo?.value && cantidad ? pesos(costo) : "—";
    costoReceta += costo;
  });
  const rinde = Number(el("rendimiento").value) || 0;
  const costoUnidad = rinde ? costoReceta / rinde : 0;
  const precio = Number(el("precioVenta").value) || 0;
  const ganancia = precio - costoUnidad;
  el("costoReceta").textContent = pesos(costoReceta);
  el("costoUnidad").textContent = rinde ? pesos(costoUnidad) : "—";
  el("precioUnidad").textContent = pesos(precio);
  el("gananciaUnidad").textContent = precio
    ? `${pesos(ganancia)} (${numero(Math.round(ganancia / precio * PORCIENTO))} %)` : pesos(ganancia);
  el("gananciaUnidad").classList.toggle("text-danger", ganancia < 0);
}

filasRepetibles({
  contenedor: filasReceta, plantilla: el("plantillaReceta"), agregar: el("agregarInsumo"),
  vacio: el("sinInsumos"), alCambiar: calcularCosto
});
filasReceta.addEventListener("input", calcularCosto);
filasReceta.addEventListener("change", calcularCosto);
["rendimiento", "precioVenta"].forEach(id => el(id).addEventListener("input", calcularCosto));

// Solo llega aquí si pasó la validación: un solo envío (evita guardar dos veces con doble clic).
el("formulario").addEventListener("submit", () => { el("guardar").disabled = true; });

calcularCosto();
