// Clientes: el servidor pinta los clientes, las listas de precios y sus formularios (vistas parciales de
// ClientesController); aquí se piden de nuevo al cambiar algo y se guarda por la API. Crear y cambiar es del
// administrador: a los demás la página no les trae botones ni ventanas.
iniciarPestanas(el("pestanas"));

const PORCIENTO = 100;
const cargarClientes = async () => { el("filasClientes").innerHTML = await html("/clientes/lista"); };
const cargarListas = async () => { el("filasListas").innerHTML = await html("/clientes/listas-precios"); };
const texto = id => el(id).value.trim() || null;

// El mismo formulario sirve para crear (sin id) y para editar: el servidor lo trae ya lleno.
async function abrirFormulario({ ruta, campos, titulo, boton, ventana }) {
  el(campos).innerHTML = await html(ruta);
  const datos = el(campos).firstElementChild.dataset;
  el(titulo).textContent = datos.titulo;
  el(boton).textContent = datos.boton;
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

if (el("modalCliente")) {
  // ---------------------------------------------------------------- Clientes
  const abrirCliente = id => abrirFormulario({
    ruta: `/clientes/cliente${id ? `?id=${id}` : ""}`, campos: "camposCliente", titulo: "tituloCliente",
    boton: "clienteBoton", ventana: "modalCliente"
  });

  el("nuevoCliente").addEventListener("click", () => intentar(() => abrirCliente(null)));

  el("filasClientes").addEventListener("click", e => {
    const editar = e.target.closest(".editar-cliente");
    if (editar) return intentar(() => abrirCliente(editar.dataset.id));
    const boton = e.target.closest(".desactivar-cliente");
    if (boton) desactivar({
      boton, ruta: `/api/clientes/${boton.dataset.id}`, pregunta: `¿Desactivar «${boton.dataset.nombre}»?`,
      texto: "Ya no aparecerá para venderle. Lo que se le vendió queda en el historial.", hecho: "Cliente desactivado",
      recargar: () => Promise.all([cargarClientes(), cargarListas()])
    });
  });

  el("formCliente").addEventListener("submit", async e => {
    e.preventDefault();
    const { id } = el("camposCliente").firstElementChild.dataset;
    const datos = {
      nombre: texto("clNombre"), documento: texto("clDocumento"), nombreContacto: texto("clContacto"),
      telefono: texto("clTelefono"), direccion: texto("clDireccion"),
      listaPrecioId: el("clLista").value ? Number(el("clLista").value) : null
    };
    await enviando(el("clienteBoton"), async () => {
      await api(id ? `/api/clientes/${id}` : "/api/clientes", { method: id ? "PUT" : "POST", body: JSON.stringify(datos) });
      dialogo("modalCliente").hide();
      notificar(`${datos.nombre}.`, "ok", id ? "Cliente actualizado" : "Cliente creado");
      await Promise.all([cargarClientes(), cargarListas()]);
    }, { mensaje: "clienteMensaje" });
  });

  // ---------------------------------------------------------------- Listas de precios
  const abrirLista = id => abrirFormulario({
    ruta: `/clientes/lista-precios${id ? `?id=${id}` : ""}`, campos: "camposLista", titulo: "tituloLista",
    boton: "listaBoton", ventana: "modalLista"
  });

  el("nuevaLista").addEventListener("click", () => intentar(() => abrirLista(null)));

  el("filasListas").addEventListener("click", e => {
    const editar = e.target.closest(".editar-lista");
    if (editar) return intentar(() => abrirLista(editar.dataset.id));
    const boton = e.target.closest(".desactivar-lista");
    if (boton) desactivar({
      boton, ruta: `/api/clientes/listas/${boton.dataset.id}`, pregunta: `¿Desactivar la lista «${boton.dataset.nombre}»?`,
      texto: "Ya no se podrá elegir para los clientes.", hecho: "Lista desactivada", recargar: cargarListas
    });
  });

  // «Queda»: el precio especial si lo tiene; si no, el base menos el descuento, al peso (como lo guarda el servidor).
  function pintarPrecios() {
    const descuento = Number(el("lpDescuento").value) || 0;
    el("camposLista").querySelectorAll(".precio-especial").forEach(campo => {
      const especial = Number(campo.value);
      const precio = especial > 0 ? especial : Math.round(Number(campo.dataset.base) * (1 - descuento / PORCIENTO));
      campo.closest("tr").querySelector(".precio-queda").textContent = pesos(precio);
    });
  }

  el("camposLista").addEventListener("input", e => { if (e.target.matches("#lpDescuento, .precio-especial")) pintarPrecios(); });

  el("formLista").addEventListener("submit", async e => {
    e.preventDefault();
    const { id } = el("camposLista").firstElementChild.dataset;
    const especiales = [...el("camposLista").querySelectorAll(".precio-especial")]
      .filter(c => c.value.trim() !== "")
      .map(c => ({ referenciaId: Number(c.dataset.referencia), precio: Number(c.value) }));
    const datos = { nombre: texto("lpNombre"), descuento: Number(el("lpDescuento").value), especiales };
    await enviando(el("listaBoton"), async () => {
      await api(id ? `/api/clientes/listas/${id}` : "/api/clientes/listas", { method: id ? "PUT" : "POST", body: JSON.stringify(datos) });
      dialogo("modalLista").hide();
      notificar(`${datos.nombre}.`, "ok", id ? "Lista actualizada" : "Lista creada");
      await cargarListas();
    }, { mensaje: "listaMensaje" });
  });
}
