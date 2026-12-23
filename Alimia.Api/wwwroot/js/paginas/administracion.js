// Administración: el servidor pinta las listas y el formulario de usuario (vistas parciales de
// AdministracionController). Aquí se cambia de pestaña, se abren las ventanas y se envían los cambios a la API.
let solicitudEnCurso = null;

function mostrar(tipo, texto) {
  mostrarMensaje("mensaje", texto, tipo);
  window.scrollTo({ top: 0, behavior: "smooth" });
}

// Empresas, Configuraciones y Temporadas solo vienen en la página del Desarrollador.
iniciarPestanas(el("pestanas"));

// Contraseña temporal (de un usuario o del administrador de una empresa nueva): se muestra una sola vez.
function mostrarClaveTemporal(r, nombre) {
  el("claveDetalle").textContent = `${nombre} (${r.ingreso === "CodigoLocal" ? "código del local" : "C.C."} ${r.cedula})`;
  el("claveTemporal").textContent = r.claveTemporal;
  abrirVentana("modalClave");
}

// ---------------------------------------------------------------- Solicitudes, usuarios y accesos (dentro de una empresa)
if (el("filasUsuarios")) {
  // ---------------------------------------------------------------- Solicitudes
  async function cargarSolicitudes() {
    const historial = el("verHistorial").checked;
    el("filasSolicitudes").innerHTML = await html(`/administracion/solicitudes?historial=${historial}`);
    const pendientes = el("filasSolicitudes").querySelectorAll('[data-resolver="aprobar"]').length;
    el("contadorSolicitudes").textContent = historial ? "" : (pendientes || "");
  }

  el("verHistorial").addEventListener("change", () => intentar(cargarSolicitudes));

  el("filasSolicitudes").addEventListener("click", e => {
    const boton = e.target.closest("[data-resolver]");
    if (!boton) return;
    const aprobar = boton.dataset.resolver === "aprobar";
    solicitudEnCurso = { id: boton.dataset.id, aprobar, nombre: boton.dataset.nombre };
    abrirVentana("modalResolver", () => {
      el("resolverTitulo").textContent = boton.dataset.titulo;
      el("resolverDetalle").textContent = boton.dataset.detalle;
      // Rechazar no pide la verificación de identidad (al quedar oculta, el validador no la exige).
      el("lineaVerificada").hidden = !aprobar;
    });
  });

  el("formResolver").addEventListener("submit", async e => {
    e.preventDefault();
    const { id, aprobar, nombre } = solicitudEnCurso;
    await enviando(el("resolverBoton"), async () => {
      const resultado = await api(`/api/admin/solicitudes/${id}/${aprobar ? "aprobar" : "rechazar"}`, {
        method: "POST",
        body: JSON.stringify({ identidadVerificada: el("identidadVerificada").checked, nota: el("notaResolucion").value.trim() || null })
      });
      dialogo("modalResolver").hide();
      // Si era de contraseña, el servidor devuelve la temporal: se muestra una sola vez para entregarla en persona.
      if (resultado?.claveTemporal) mostrarClaveTemporal(resultado, nombre);
      mostrar("ok", !aprobar ? "Solicitud rechazada."
        : resultado?.claveTemporal ? `Contraseña temporal generada para ${nombre}. Entrégala en persona.`
        : "Solicitud aprobada. Sus métodos se reiniciaron.");
      await cargarSolicitudes();
    }, { mensaje: "resolverMensaje" });
  });

  // ---------------------------------------------------------------- Usuarios
  const cargarUsuarios = async () => { el("filasUsuarios").innerHTML = await html("/administracion/usuarios"); };

  el("filasUsuarios").addEventListener("click", e => intentar(async () => {
    const boton = e.target.closest("[data-accion]");
    if (!boton) return;
    const { accion, id, nombre } = boton.dataset;
    const base = `/api/admin/usuarios/${id}`;

    if (accion === "editar") {
      await abrirUsuario(id);
      return;
    }
    if (accion === "desbloquear") {
      await api(`${base}/desbloquear`, { method: "POST" });
      mostrar("ok", "Cuenta desbloqueada.");
    } else if (accion === "clave") {
      if (!await preguntar({ titulo: `¿Asignar una contraseña temporal a ${nombre}?`, texto: "Se cerrarán sus sesiones abiertas.",
        confirmar: "Asignar" })) return;
      mostrarClaveTemporal(await api(`${base}/clave-temporal`, { method: "POST" }), nombre);
    } else if (accion === "metodos") {
      if (!await preguntar({ titulo: `¿Reiniciar los métodos de ${nombre}?`,
        texto: "Se borran su app autenticadora y sus passkeys. Hazlo solo si ya verificaste su identidad por otro canal.",
        confirmar: "Reiniciar", peligro: true })) return;
      await api(`${base}/reiniciar-metodos`, { method: "POST" });
      mostrar("ok", `Métodos de ${nombre} reiniciados. Configurará la app en su siguiente ingreso.`);
    } else {
      const activo = accion === "activar";
      if (!activo && !await preguntar({ titulo: `¿Desactivar a ${nombre}?`, texto: "No podrá entrar y se cerrarán sus sesiones.",
        confirmar: "Desactivar", peligro: true })) return;
      await api(`${base}/activo`, { method: "PUT", body: JSON.stringify({ activo }) });
      mostrar("ok", activo ? `${nombre} activado.` : `${nombre} desactivado.`);
    }
    await cargarUsuarios();
  }));

  // Cómo entra: con su cédula (Cedula), como cuenta del local (CodigoLocal) o no entra (Ninguno).
  const ingreso = () => el("camposUsuario").querySelector("input[name=uIngreso]:checked").value;

  // Administrador y Desarrollador supervisan: no marcan asistencia ni llevan área de trabajo. Quien no entra no tiene
  // rol que escoger (el servidor le pone el más bajo).
  const rolSupervisa = () => ingreso() !== "Ninguno" && el("uRol").selectedOptions[0]?.dataset.supervisa === "1";

  // Cada campo dice en data-ingresos para cuáles se pide; lo oculto no lo exige el validador. Quien supervisa tampoco
  // lleva área ni permisos por persona: ya los tiene todos. La cuenta del local no puede tener un rol que supervisa.
  function mostrarCampos() {
    const actual = ingreso();
    const local = actual === "CodigoLocal";
    el("camposUsuario").querySelectorAll("[data-ingresos]").forEach(campo => {
      campo.hidden = !campo.dataset.ingresos.split(" ").includes(actual);
    });
    el("uRol").querySelectorAll("[data-supervisa='1']").forEach(opcion => { opcion.hidden = local; });
    if (local && rolSupervisa()) el("uRol").value = "";
    if (el("grupoArea") && rolSupervisa()) el("grupoArea").hidden = true;
    if (el("grupoPermisos") && rolSupervisa()) el("grupoPermisos").hidden = true;
    if (el("grupoDobleFactor") && rolSupervisa()) el("grupoDobleFactor").hidden = true;
  }

  // El mismo formulario sirve para crear (sin id) y para editar: el servidor lo trae ya lleno.
  async function abrirUsuario(id) {
    el("camposUsuario").innerHTML = await html(`/administracion/usuario${id ? `?id=${id}` : ""}`);
    const campos = el("camposUsuario").firstElementChild.dataset;
    el("tituloUsuario").textContent = campos.titulo;
    el("usuarioBoton").textContent = campos.boton;
    el("uRol").addEventListener("change", mostrarCampos);
    el("camposUsuario").querySelectorAll("input[name=uIngreso]").forEach(r => r.addEventListener("change", mostrarCampos));
    abrirVentana("modalUsuario", mostrarCampos);
  }

  el("nuevoUsuario").addEventListener("click", () => intentar(() => abrirUsuario(null)));

  el("formUsuario").addEventListener("submit", async e => {
    e.preventDefault();
    const valor = id => el(id).value.trim();
    const { id, rolOriginal, dobleFactorOriginal, ingresoOriginal } = el("camposUsuario").firstElementChild.dataset;
    const forma = ingreso();
    const visible = campo => Boolean(el(campo)) && !el(campo).closest("[hidden]");
    // Sin la casilla (doble factor apagado) se manda lo que tenía: el servidor tampoco lo cambia.
    const usaDobleFactor = el("uDobleFactor") ? el("uDobleFactor").checked : dobleFactorOriginal === "1";
    const datos = {
      ingreso: forma, cedula: valor("uCedula"), nombres: valor("uNombres"),
      apellidos: visible("uApellidos") ? valor("uApellidos") : null,
      cargoId: visible("uCargo") ? Number(valor("uCargo")) : null,
      rolId: visible("uRol") ? Number(valor("uRol")) : null,
      areaTrabajoId: visible("uArea") ? Number(valor("uArea")) : null,
      telefono: valor("uTelefono") || null, correoElectronico: valor("uCorreo") || null,
      puedeComprar: visible("uPuedeComprar") && el("uPuedeComprar").checked,
      puedeVerInventario: visible("uPuedeVerInventario") && el("uPuedeVerInventario").checked,
      usaDobleFactor: forma !== "Ninguno" && !rolSupervisa() && usaDobleFactor
    };
    const nombre = `${datos.nombres} ${datos.apellidos ?? ""}`.trim();
    const cambio = forma !== ingresoOriginal ? "Cambió su forma de entrar"
      : datos.rolId !== Number(rolOriginal) && forma !== "Ninguno" ? "Cambió su rol"
      : datos.usaDobleFactor !== (dobleFactorOriginal === "1") ? "Cambió su forma de entrar" : null;
    await enviando(el("usuarioBoton"), async () => {
      // Si queda entrando a Alimia y antes no tenía contraseña, el servidor devuelve la temporal para entregarla.
      const r = id
        ? await api(`/api/admin/usuarios/${id}`, { method: "PUT", body: JSON.stringify(datos) })
        : await api("/api/admin/usuarios", { method: "POST", body: JSON.stringify(datos) });
      dialogo("modalUsuario").hide();
      if (r) mostrarClaveTemporal(r, nombre);
      else if (!id) mostrar("ok", `${nombre} quedó registrado. No entra a Alimia.`);
      else mostrar("ok", cambio ? `Datos de ${nombre} actualizados. ${cambio}: se cerraron sus sesiones.`
        : `Datos de ${nombre} actualizados.`);
      await cargarUsuarios();
    }, { mensaje: "usuarioMensaje" });
  });

  // ---------------------------------------------------------------- Accesos por perfil
  // Un recuadro por perfil con un interruptor por opción del menú; se guardan solo los perfiles que cambiaron.
  async function abrirAccesos() {
    el("perfilesAccesos").innerHTML = await html("/administracion/accesos");
    abrirVentana("modalAccesos");
  }

  el("accesosPerfil").addEventListener("click", () => intentar(abrirAccesos));

  el("formAccesos").addEventListener("submit", async e => {
    e.preventDefault();
    const elegidos = grupo => [...grupo.querySelectorAll("input:checked")].map(i => i.value);
    const cambios = [...el("perfilesAccesos").querySelectorAll("[data-rol]")]
      .map(grupo => ({ rolId: Number(grupo.dataset.rol), modulos: elegidos(grupo), antes: grupo.dataset.antes }))
      .filter(c => [...c.modulos].sort().join(",") !== c.antes);
    if (!cambios.length) { dialogo("modalAccesos").hide(); return; }
    await enviando(el("accesosBoton"), async () => {
      for (const c of cambios)
        await api(`/api/admin/accesos/${c.rolId}`, { method: "PUT", body: JSON.stringify({ modulos: c.modulos }) });
      dialogo("modalAccesos").hide();
      mostrar("ok", "Accesos guardados. Cada persona los ve al abrir su siguiente pantalla.");
    }, { mensaje: "accesosMensaje" });
  });

}

// ---------------------------------------------------------------- Configuraciones generales (Desarrollador)
el("parametros")?.addEventListener("click", e => intentar(async () => {
  const boton = e.target.closest("[data-guardar]");
  if (!boton) return;
  const clave = boton.dataset.guardar;
  const valor = document.querySelector(`[data-clave="${clave}"]`).value;
  if (boton.dataset.confirmar && !await preguntar({ titulo: "¿Cambiar el dominio de las passkeys?",
    texto: "Todas las passkeys registradas dejarán de funcionar.", confirmar: "Cambiar", peligro: true })) return;
  await api(`/api/admin/configuracion/${encodeURIComponent(clave)}`, { method: "PUT", body: JSON.stringify({ valor }) });
  mostrar("ok", `${clave} actualizado. Se aplica en menos de un minuto.`);
}));

// ---------------------------------------------------------------- Empresas (Desarrollador)
// El mismo formulario crea (con su primer administrador) y edita; el servidor lo trae ya lleno.
if (el("formEmpresa")) {
  const cargarEmpresas = async () => { el("empresas").innerHTML = await html("/administracion/empresas"); };
  const tipoSistema = () => el("camposEmpresa").querySelector("input[name=tipoSistema]:checked").value;
  // Las opciones del menú solo se escogen en el completo; las vistas, si tiene Punto de venta (el POS siempre).
  const mostrarModulos = () => {
    const esPos = tipoSistema() === "Pos";
    el("grupoModulos").hidden = esPos;
    el("grupoVistas").hidden = !esPos && !el("modulo-puntoventa").checked;
  };

  async function abrirEmpresa(id) {
    el("camposEmpresa").innerHTML = await html(`/administracion/empresa${id ? `?id=${id}` : ""}`);
    const campos = el("camposEmpresa").firstElementChild.dataset;
    el("tituloEmpresa").textContent = campos.titulo;
    el("empresaBoton").textContent = campos.boton;
    el("camposEmpresa").querySelectorAll("input[name=tipoSistema], #modulo-puntoventa").forEach(r => r.addEventListener("change", mostrarModulos));
    abrirVentana("modalEmpresa", mostrarModulos);
  }

  el("nuevaEmpresa").addEventListener("click", () => intentar(() => abrirEmpresa(null)));

  el("formEmpresa").addEventListener("submit", async e => {
    e.preventDefault();
    const valor = id => el(id).value.trim();
    const { id } = el("camposEmpresa").firstElementChild.dataset;
    const datos = {
      nombre: valor("eNombre"), nit: valor("eNit") || null, tipoSistema: tipoSistema(),
      modulos: [...el("grupoModulos").querySelectorAll("input:checked")].map(i => i.value),
      vistas: [...el("grupoVistas").querySelectorAll(".vista-empresa:checked")].map(i => i.value),
      permiteEliminarVentas: el("eEliminarVentas").checked,
      membresiaHasta: valor("eMembresia") || null
    };
    await enviando(el("empresaBoton"), async () => {
      if (id) {
        await api(`/api/admin/empresas/${id}`, { method: "PUT", body: JSON.stringify(datos) });
        dialogo("modalEmpresa").hide();
        notificar(datos.nombre, "ok", "Empresa actualizada");
      } else {
        Object.assign(datos, {
          tipoNegocio: valor("eTipoNegocio"), cedulaAdministrador: valor("eCedula"), nombresAdministrador: valor("eNombres"),
          apellidosAdministrador: valor("eApellidos"), telefonoAdministrador: valor("eTelefono") || null
        });
        const r = await api("/api/admin/empresas", { method: "POST", body: JSON.stringify(datos) });
        dialogo("modalEmpresa").hide();
        mostrarClaveTemporal(r, `${datos.nombresAdministrador} ${datos.apellidosAdministrador}, administrador de ${datos.nombre}`);
      }
      await cargarEmpresas();
    }, { mensaje: "empresaMensaje" });
  });

  el("empresas").addEventListener("click", e => intentar(async () => {
    const boton = e.target.closest("[data-empresa]");
    if (!boton) return;
    const { empresa: accion, id, nombre } = boton.dataset;
    if (accion === "editar") {
      await abrirEmpresa(id);
      return;
    }
    if (accion === "entrar") {
      await api(`/api/admin/empresas/${id}/entrar`, { method: "POST" });
      location.href = "/inicio";
      return;
    }
    if (accion === "eliminar") {
      if (!await preguntar({ titulo: `¿Eliminar ${nombre}?`,
        texto: "Se borran la empresa y todos sus datos: usuarios, ventas, caja, inventario y auditoría. No se puede deshacer.",
        confirmar: "Eliminar", peligro: true })) return;
      await api(`/api/admin/empresas/${id}`, { method: "DELETE" });
      notificar(nombre, "ok", "Empresa eliminada");
      await cargarEmpresas();
      return;
    }
    if (accion === "renovar") {
      const { hasta } = boton.dataset;
      if (!await preguntar({ titulo: `¿Renovar ${nombre}?`, texto: `Confirma que ya pagó. Queda activa hasta el ${hasta}.`, confirmar: "Renovar" })) return;
      await api(`/api/admin/empresas/${id}/renovar`, { method: "POST" });
      notificar(`${nombre}, hasta el ${hasta}`, "ok", "Membresía renovada");
      await cargarEmpresas();
      return;
    }
    const activa = accion === "reactivar";
    if (!activa && !await preguntar({ titulo: `¿Suspender ${nombre}?`,
      texto: "Nadie de la empresa podrá entrar y se cerrarán sus sesiones. No se borra nada.", confirmar: "Suspender", peligro: true })) return;
    await api(`/api/admin/empresas/${id}/activa`, { method: "PUT", body: JSON.stringify({ activo: activa }) });
    notificar(nombre, "ok", activa ? "Empresa reactivada" : "Empresa suspendida");
    await cargarEmpresas();
  }));
}

// ---------------------------------------------------------------- Temporadas del login (Desarrollador)
let temporadaEnEdicion = null;
const cargarTemporadas = async () => { el("listaTemporadas").innerHTML = await html("/administracion/temporadas"); };
const fechaElegida = sufijo => `${el(`tDia${sufijo}`).value} ${el(`tMes${sufijo}`).selectedOptions[0].textContent}`;

// temporada: los datos de su botón «Editar» (data-*), o null para una nueva.
function abrirTemporada(temporada) {
  temporadaEnEdicion = temporada;
  abrirVentana("modalTemporada", () => {
    el("tituloTemporada").textContent = temporada ? `Editar «${temporada.nombre}»` : "Nueva temporada";
    el("tNombre").value = temporada?.nombre ?? "";
    el("tDiaInicio").value = temporada?.diaInicio ?? 1;
    el("tMesInicio").value = temporada?.mesInicio ?? 1;
    el("tDiaFin").value = temporada?.diaFin ?? 1;
    el("tMesFin").value = temporada?.mesFin ?? 1;
    el("tActiva").checked = temporada ? temporada.activa === "1" : true;
    // Al editar, la imagen es opcional: si no se elige otra, se conserva la actual.
    el("tImagen").required = !temporada;
    el("tImagenRequerida").hidden = !!temporada;
    el("tVista").hidden = !temporada;
    if (temporada) el("tVista").src = temporada.imagen;
  });
}

if (el("formTemporada")) {
  el("nuevaTemporada").addEventListener("click", () => abrirTemporada(null));

  el("tImagen").addEventListener("change", () => {
    const archivo = el("tImagen").files[0];
    if (!archivo) return;
    el("tVista").src = URL.createObjectURL(archivo);
    el("tVista").hidden = false;
  });

  el("listaTemporadas").addEventListener("click", e => intentar(async () => {
    const editar = e.target.closest("[data-editar]");
    if (editar) { abrirTemporada({ ...editar.dataset, id: editar.dataset.editar }); return; }
    const eliminar = e.target.closest("[data-eliminar]");
    if (!eliminar) return;
    const nombre = eliminar.dataset.nombre;
    if (!await preguntar({ titulo: `¿Eliminar «${nombre}»?`, texto: "Se borra su imagen y el login dejará de mostrarla.",
      confirmar: "Eliminar", peligro: true })) return;
    await api(`/api/temporadas/${eliminar.dataset.eliminar}`, { method: "DELETE" });
    notificar(`«${nombre}» ya no se mostrará en el login.`, "ok", "Temporada eliminada");
    await cargarTemporadas();
  }));

  el("formTemporada").addEventListener("submit", async e => {
    e.preventDefault();
    const imagen = el("tImagen").files[0];

    const datos = new FormData();
    datos.append("nombre", el("tNombre").value.trim());
    datos.append("diaInicio", el("tDiaInicio").value);
    datos.append("mesInicio", el("tMesInicio").value);
    datos.append("diaFin", el("tDiaFin").value);
    datos.append("mesFin", el("tMesFin").value);
    datos.append("activa", el("tActiva").checked);
    if (imagen) datos.append("imagen", imagen);

    await enviando(el("temporadaBoton"), async () => {
      // headers vacío: el navegador pone el tipo multipart con su separador.
      await api(temporadaEnEdicion ? `/api/temporadas/${temporadaEnEdicion.id}` : "/api/temporadas",
        { method: temporadaEnEdicion ? "PUT" : "POST", body: datos, headers: {} });
      dialogo("modalTemporada").hide();
      notificar(`${el("tNombre").value.trim()} · ${fechaElegida("Inicio")} – ${fechaElegida("Fin")}`, "ok", "Temporada guardada");
      await cargarTemporadas();
    }, { mensaje: "temporadaMensaje" });
  });
}

// ---------------------------------------------------------------- Sedes, áreas y cargos (dentro de una empresa)
if (el("sedes")) {
  // ---------------------------------------------------------------- Sedes y áreas
  // Lo que se crea aquí sale solo en el plano de Asistencia (un recuadro por sede, un cuarto por área con su dibujo).
  const cargarSedes = async () => { el("sedes").innerHTML = await html("/administracion/sedes"); };

  async function abrirFormularioSedes({ ruta, campos, ventana, titulo, boton }) {
    el(campos).innerHTML = await html(ruta);
    const datos = el(campos).firstElementChild.dataset;
    el(titulo).textContent = datos.titulo;
    el(boton).textContent = datos.boton;
    abrirVentana(ventana);
  }
  const abrirSede = id => abrirFormularioSedes({
    ruta: `/administracion/sede${id ? `?id=${id}` : ""}`, campos: "camposSede", ventana: "modalSede", titulo: "tituloSede", boton: "sedeBoton"
  });
  const abrirArea = ({ id, sede }) => abrirFormularioSedes({
    ruta: `/administracion/area?${id ? `id=${id}` : `sedeId=${sede}`}`, campos: "camposArea", ventana: "modalArea",
    titulo: "tituloArea", boton: "areaBoton"
  });

  async function desactivarSedeOArea(boton, { ruta, pregunta, texto, hecho }) {
    if (!await preguntar({ titulo: pregunta, texto, confirmar: "Desactivar", peligro: true })) return;
    await intentar(async () => {
      await api(ruta, { method: "DELETE" });
      notificar(`${boton.dataset.nombre}.`, "ok", hecho);
      await cargarSedes();
    });
  }

  el("nuevaSede").addEventListener("click", () => intentar(() => abrirSede(null)));

  el("sedes").addEventListener("click", e => {
    const boton = e.target.closest("button");
    if (!boton) return;
    if (boton.matches(".editar-sede")) return intentar(() => abrirSede(boton.dataset.id));
    if (boton.matches(".nueva-area")) return intentar(() => abrirArea({ sede: boton.dataset.sede }));
    if (boton.matches(".editar-area")) return intentar(() => abrirArea({ id: boton.dataset.id }));
    if (boton.matches(".desactivar-sede")) return desactivarSedeOArea(boton, {
      ruta: `/api/admin/sedes/${boton.dataset.id}`, pregunta: `¿Desactivar la sede «${boton.dataset.nombre}»?`,
      texto: "Deja de salir en el plano. Primero pasa sus áreas a otra sede o desactívalas.", hecho: "Sede desactivada"
    });
    if (boton.matches(".desactivar-area")) return desactivarSedeOArea(boton, {
      ruta: `/api/admin/sedes/areas/${boton.dataset.id}`, pregunta: `¿Desactivar el área «${boton.dataset.nombre}»?`,
      texto: "Deja de salir en el plano. Primero cámbiales el área a las personas que trabajan ahí.", hecho: "Área desactivada"
    });
  });

  // La muestra cambia al elegir otro dibujo (las clases escena-* son las mismas del plano).
  el("camposArea").addEventListener("change", e => {
    if (e.target.id !== "arEscena") return;
    const muestra = el("arMuestra");
    muestra.classList.replace(`escena-${muestra.dataset.escena}`, `escena-${e.target.value}`);
    muestra.dataset.escena = e.target.value;
  });

  el("formSede").addEventListener("submit", async e => {
    e.preventDefault();
    const { id } = el("camposSede").firstElementChild.dataset;
    const datos = { nombre: el("sdNombre").value.trim() };
    await enviando(el("sedeBoton"), async () => {
      await api(id ? `/api/admin/sedes/${id}` : "/api/admin/sedes", { method: id ? "PUT" : "POST", body: JSON.stringify(datos) });
      dialogo("modalSede").hide();
      notificar(`${datos.nombre}.`, "ok", id ? "Sede actualizada" : "Sede creada");
      await cargarSedes();
    }, { mensaje: "sedeMensaje" });
  });

  el("formArea").addEventListener("submit", async e => {
    e.preventDefault();
    const { id } = el("camposArea").firstElementChild.dataset;
    const datos = { nombre: el("arNombre").value.trim(), sedeId: Number(el("arSede").value), escena: el("arEscena").value };
    await enviando(el("areaBoton"), async () => {
      await api(id ? `/api/admin/sedes/areas/${id}` : "/api/admin/sedes/areas", { method: id ? "PUT" : "POST", body: JSON.stringify(datos) });
      dialogo("modalArea").hide();
      notificar(`${datos.nombre}. Ya sale en el plano de Asistencia.`, "ok", id ? "Área actualizada" : "Área creada");
      await cargarSedes();
    }, { mensaje: "areaMensaje" });
  });

  // ---------------------------------------------------------------- Cargos
  const cargarCargos = async () => { el("cargos").innerHTML = await html("/administracion/cargos"); };
  const abrirCargo = id => abrirFormularioSedes({
    ruta: `/administracion/cargo${id ? `?id=${id}` : ""}`, campos: "camposCargo", ventana: "modalCargo", titulo: "tituloCargo", boton: "cargoBoton"
  });

  el("nuevoCargo").addEventListener("click", () => intentar(() => abrirCargo(null)));

  el("cargos").addEventListener("click", async e => {
    const editar = e.target.closest(".editar-cargo");
    if (editar) return intentar(() => abrirCargo(editar.dataset.id));
    const boton = e.target.closest(".desactivar-cargo");
    if (!boton) return;
    if (!await preguntar({ titulo: `¿Desactivar el cargo «${boton.dataset.nombre}»?`,
      texto: "Ya no se podrá elegir para los usuarios. Primero cámbiaselo a quienes lo tienen.", confirmar: "Desactivar", peligro: true })) return;
    await intentar(async () => {
      await api(`/api/admin/cargos/${boton.dataset.id}`, { method: "DELETE" });
      notificar(`${boton.dataset.nombre}.`, "ok", "Cargo desactivado");
      await cargarCargos();
    });
  });

  el("formCargo").addEventListener("submit", async e => {
    e.preventDefault();
    const { id } = el("camposCargo").firstElementChild.dataset;
    const datos = { nombre: el("cgNombre").value.trim(), descripcion: el("cgDescripcion").value.trim() || null };
    await enviando(el("cargoBoton"), async () => {
      await api(id ? `/api/admin/cargos/${id}` : "/api/admin/cargos", { method: id ? "PUT" : "POST", body: JSON.stringify(datos) });
      dialogo("modalCargo").hide();
      notificar(`${datos.nombre}.`, "ok", id ? "Cargo actualizado" : "Cargo creado");
      await cargarCargos();
    }, { mensaje: "cargoMensaje" });
  });

}

// ---------------------------------------------------------------- Auditoría
paginarParcial(el("auditoria"), pagina => `/administracion/auditoria?pagina=${pagina}`);

// La clave temporal se borra de la pantalla al cerrar la ventana.
el("modalClave").addEventListener("hidden.bs.modal", () => { el("claveTemporal").textContent = ""; });
