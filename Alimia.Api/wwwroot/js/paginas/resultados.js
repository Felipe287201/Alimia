// Resultados: el servidor pinta el estado de resultados y el inventario valorizado (vistas parciales de
// ResultadosController); aquí se piden de nuevo al cambiar el período. Es solo lectura.
iniciarPestanas(el("pestanas"));

// Sale el estado del período elegido, sin menú, fechas ni pestañas (llevan d-print-none).
el("imprimirEstado").addEventListener("click", () => print());

el("formPeriodo").addEventListener("submit", async e => {
  e.preventDefault();
  const periodo = `desde=${el("desdeResultados").value}&hasta=${el("hastaResultados").value}`;
  await enviando(el("verResultados"), async () => {
    const [estado, inventario] = await Promise.all([html(`/resultados/estado?${periodo}`), html(`/resultados/inventario?${periodo}`)]);
    el("estado").innerHTML = estado;
    el("inventario").innerHTML = inventario;
  });
});
