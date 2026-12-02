// Guías visuales paso a paso. Se abren desde cualquier botón con data-ayuda="<guía>":
//   data-ayuda="app"      → cómo configurar y usar la app autenticadora
//   data-ayuda="passkey"  → qué es una passkey y cómo agregarla (data-agregar="1" ofrece agregarla al final)
// Si el botón trae data-primeros-pasos="<ruta>" (solo al administrador), la ayuda ofrece «¿Quieres que te guíe paso a
// paso?», que muestra en la misma ventana la guía «Primeros pasos» que pinta el servidor.
(() => {
  const icono = nombre => svgIcono(nombre);

  const guias = {
    app: {
      final: () => "Entendido",
      pasos: [
      {
        titulo: "¿Para qué sirve la app autenticadora?",
        dibujo: `
          <div class="mini-celular">
            <div class="celular-app">Authenticator</div>
            <div class="celular-cuenta">
              <small>Alimia · tu cédula</small>
              <div class="celular-codigo">482 913</div>
              <span class="celular-reloj" title="Cambia cada 30 segundos"></span>
            </div>
          </div>`,
        texto: `Es una app gratis del celular que muestra <strong>un código de 6 dígitos que cambia cada 30 segundos</strong>.
          Alimia te lo pide después de la contraseña. Así, <strong>aunque alguien descubra tu contraseña, no puede entrar</strong> sin tu celular.
          Funciona sin internet en el celular.`
      },
      {
        titulo: "Paso 1 · Instala la app",
        dibujo: `
          <div class="apps-sugeridas">
            <div class="app-sugerida"><span class="logo-app logo-google">G</span>Google Authenticator</div>
            <div class="app-sugerida"><span class="logo-app logo-microsoft">M</span>Microsoft Authenticator</div>
            <div class="app-sugerida"><span class="logo-app logo-authy">A</span>Authy</div>
          </div>`,
        texto: `Búscala en la <strong>Play Store</strong> (Android) o en la <strong>App Store</strong> (iPhone) e instálala.
          Sirve cualquiera de las tres; si ya tienes una para otra cuenta, usa esa misma.`
      },
      {
        titulo: "Paso 2 · Escanea el código QR",
        dibujo: `
          <div class="escaneo">
            <div class="mini-celular">
              <div class="celular-app">+ Escanear código QR</div>
              <div class="visor-qr"><div class="qr-falso"></div><span class="linea-escaneo"></span></div>
            </div>
            <div class="flecha-grande">→</div>
            <div class="mini-pantalla qr-en-pantalla">
              <small>En la pantalla de Alimia</small>
              <div class="qr-falso"></div>
            </div>
          </div>`,
        texto: `En la app pulsa <strong>«+»</strong> (o «Agregar cuenta») y elige <strong>«Escanear código QR»</strong>.
          Apunta la cámara del celular al cuadro que aparece en la pantalla de Alimia.
          <br>¿No puedes escanear? Elige <strong>«Ingresar clave de configuración»</strong> y escribe la clave que aparece debajo del QR.`
      },
      {
        titulo: "Paso 3 · Escribe el código",
        dibujo: `
          <div class="escaneo">
            <div class="mini-celular">
              <div class="celular-app">Authenticator</div>
              <div class="celular-cuenta">
                <small>Alimia · tu cédula</small>
                <div class="celular-codigo">482 913</div>
                <span class="celular-reloj"></span>
              </div>
            </div>
            <div class="flecha-grande">→</div>
            <div class="mini-login">
              <div class="mini-campo mini-codigo">482913</div>
              <div class="mini-boton">Activar y entrar</div>
            </div>
          </div>`,
        texto: `Copia en Alimia el código que muestra la app <strong>en ese momento</strong> y pulsa <strong>«Activar y entrar»</strong>.
          Si el circulito del reloj está casi vacío, espera el siguiente código. Desde ahora, cada vez que entres, te pedirá un código nuevo.`
      },
      {
        titulo: "¿No te toma el código?",
        dibujo: "",
        texto: `
          <dl class="preguntas">
            <dt>Revisa la hora del celular</dt>
            <dd>Debe estar en automático: <em>Ajustes → Fecha y hora → Automática</em>. Si está adelantada o atrasada, los códigos no coinciden.</dd>
            <dt>¿Tienes varias cuentas «Alimia» en la app?</dt>
            <dd>Bórralas todas y escanea de nuevo el QR que ves ahora en pantalla. Solo sirve la última que escaneaste.</dd>
            <dt>¿Escribiste un código que ya cambió?</dt>
            <dd>Cada código dura 30 segundos y no se puede usar dos veces. Escribe el que se ve en este momento.</dd>
            <dt>¿Perdiste o cambiaste el celular?</dt>
            <dd>En la pantalla del código pulsa <strong>«No puedo acceder a mis métodos de autenticación»</strong>. Un administrador te llamará para ayudarte.</dd>
          </dl>`
      }
      ]
    },
    passkey: {
      final: opciones => opciones.agregar ? "Agregar mi passkey" : "Entendido",
      alTerminar: opciones => { if (opciones.agregar) location.href = "/seguridad?agregar=1"; },
      pasos: [
        {
          titulo: "¿Qué es una passkey?",
          dibujo: `
            <div class="comparacion">
              <div class="comparacion-fila">
                <span class="comparacion-etiqueta">Hoy entras con</span>
                <span class="ficha">${icono("candado")} Contraseña</span>
                <span class="mas">+</span>
                <span class="ficha">${icono("celular")} Código de la app <b>482 913</b></span>
              </div>
              <div class="comparacion-fila destacada">
                <span class="comparacion-etiqueta">Con passkey</span>
                <span class="ficha">${icono("candado")} Contraseña</span>
                <span class="mas">+</span>
                <span class="ficha ficha-acento">${icono("huella")} Tu huella, rostro o PIN</span>
              </div>
            </div>`,
          texto: `Es <strong>lo mismo que haces para desbloquear tu computador o tu celular</strong>.
            En lugar de abrir la app autenticadora y copiar el código de 6 dígitos, solo pones tu huella, tu cara o tu PIN de Windows.
            La contraseña se sigue pidiendo; lo que cambia es el segundo paso.`
        },
        {
          titulo: "Antes de empezar",
          dibujo: `
            <div class="ventana-windows">
              <div class="ventana-barra">⚙️ Configuración de Windows</div>
              <div class="ruta-windows">
                <span>Cuentas</span><span>›</span><span>Opciones de inicio de sesión</span><span>›</span><span class="ruta-final">PIN (Windows Hello)</span>
              </div>
              <div class="estado-hello">${icono("escudo")} Ya configuraste un PIN para iniciar sesión</div>
            </div>`,
          texto: `Tu computador debe tener <strong>Windows Hello</strong>. Si al prender el equipo escribes un PIN o pones tu huella, <strong>ya lo tienes</strong>.
            Si no, configúralo una vez en <em>Configuración → Cuentas → Opciones de inicio de sesión → PIN</em>.
            Funciona en Chrome y Edge.`
        },
        {
          titulo: "Cómo agregarla (solo una vez)",
          dibujo: `
            <div class="pasos-dibujo">
              <div class="paso-dibujo">
                <span class="numero">1</span>
                <div class="mini-pantalla">
                  <small>Nombre de la passkey</small>
                  <div class="mini-campo">Mi portátil</div>
                </div>
                <p>Pulsa <b>Agregar passkey</b> y ponle un nombre.</p>
              </div>
              <div class="paso-dibujo">
                <span class="numero">2</span>
                <div class="mini-pantalla">
                  <small>Código de tu app</small>
                  <div class="mini-campo mini-codigo">482913</div>
                </div>
                <p>Escribe el código de la app: así se comprueba que eres tú.</p>
              </div>
              <div class="paso-dibujo">
                <span class="numero">3</span>
                <div class="mini-pantalla mini-windows">
                  <small>Seguridad de Windows</small>
                  <div class="mini-hello">${icono("huella")}</div>
                  <div class="mini-campo">PIN ••••</div>
                </div>
                <p>Windows abre su ventana: pon tu PIN, huella o rostro.</p>
              </div>
            </div>`,
          texto: `Se hace <strong>una sola vez por equipo</strong>. Al terminar verás «Passkey agregada» y te llegará una notificación.`
        },
        {
          titulo: "Cómo entrar desde ahora",
          dibujo: `
            <div class="mini-login">
              <div class="mini-login-titulo">Verificación</div>
              <div class="mini-campo mini-codigo apagado">000000</div>
              <div class="mini-boton apagado">Verificar</div>
              <div class="mini-separador">o</div>
              <div class="mini-boton mini-boton-passkey">${icono("llave")} Usar passkey</div>
              <div class="flecha-indicadora">👆 pulsa aquí</div>
            </div>`,
          texto: `Escribes tu cédula y contraseña como siempre. En la pantalla del código, <strong>en vez de escribirlo pulsas «Usar passkey»</strong>
            y confirmas con tu huella o PIN. Listo, entras.`
        },
        {
          titulo: "Preguntas rápidas",
          dibujo: "",
          texto: `
            <dl class="preguntas">
              <dt>¿Alimia guarda mi huella o mi cara?</dt>
              <dd>No. Tu huella nunca sale del equipo. Windows la revisa y solo le envía a Alimia una firma que dice «sí, es él».</dd>
              <dt>¿Ya no necesito la app autenticadora?</dt>
              <dd>Sí la necesitas: es tu respaldo. Puedes usar cualquiera de las dos cada vez que entres.</dd>
              <dt>¿Funciona en otro computador?</dt>
              <dd>Solo en el equipo donde la registraste. Puedes agregar una por equipo (hasta 5) o usar tu celular como passkey.</dd>
              <dt>¿Y si pierdo o cambio el equipo?</dt>
              <dd>Entra con la app autenticadora y elimina esa passkey en <b>Seguridad</b>.</dd>
            </dl>`
        }
      ]
    }
  };

  let modal, guia, opciones, actual = 0, enPrimerosPasos = false;

  function crear() {
    document.body.insertAdjacentHTML("beforeend", `
      <div class="modal fade" id="modalAyuda" tabindex="-1" data-bs-backdrop="static" aria-labelledby="ayudaTitulo" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-dialog-scrollable modal-lg modal-fullscreen-sm-down">
          <div class="modal-content">
            <div class="modal-header">
              <h2 class="modal-title fs-5" id="ayudaTitulo"></h2>
              <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
            </div>
            <div class="modal-body">
              <div class="ayuda-dibujo mb-3"></div>
              <div class="ayuda-texto"></div>
            </div>
            <div class="px-3 pb-3" data-guia-contenedor hidden>
              <button class="btn btn-sm btn-outline-primary w-100" type="button" data-primeros-pasos>🧭 ¿Quieres que te guíe paso a paso?</button>
            </div>
            <div class="modal-footer justify-content-between">
              <div class="d-flex gap-2 ayuda-puntos"></div>
              <div class="d-flex gap-2">
                <button class="btn btn-sm btn-outline-secondary" type="button" data-anterior>Anterior</button>
                <button class="btn btn-sm btn-primary" type="button" data-siguiente>Siguiente</button>
              </div>
            </div>
          </div>
        </div>
      </div>`);
    modal = document.getElementById("modalAyuda");
    modal.addEventListener("click", e => {
      if (e.target.closest("[data-anterior]")) mostrar(actual - 1);
      else if (e.target.closest("[data-siguiente]")) siguiente();
      else if (e.target.closest("[data-punto]")) mostrar(Number(e.target.closest("[data-punto]").dataset.punto));
      else if (e.target.closest("[data-primeros-pasos]")) primerosPasos();
    });
    modal.addEventListener("keydown", e => {
      if (enPrimerosPasos) return;
      if (e.key === "ArrowRight") mostrar(actual + 1);
      if (e.key === "ArrowLeft") mostrar(actual - 1);
    });
  }

  function siguiente() {
    if (enPrimerosPasos) return mostrar(actual);
    if (actual < guia.pasos.length - 1) return mostrar(actual + 1);
    bootstrap.Modal.getOrCreateInstance(modal).hide();
    guia.alTerminar?.(opciones);
  }

  function mostrar(indice) {
    enPrimerosPasos = false;
    modal.querySelector("[data-guia-contenedor]").hidden = !opciones.primerosPasos;
    modal.querySelector("[data-anterior]").hidden = false;
    actual = Math.max(0, Math.min(guia.pasos.length - 1, indice));
    const paso = guia.pasos[actual];
    modal.querySelector("#ayudaTitulo").textContent = paso.titulo;
    modal.querySelector(".ayuda-dibujo").innerHTML = paso.dibujo;
    modal.querySelector(".ayuda-dibujo").hidden = !paso.dibujo;
    modal.querySelector(".ayuda-texto").innerHTML = paso.texto;
    modal.querySelector(".ayuda-puntos").innerHTML = guia.pasos.map((_, i) =>
      `<button class="punto-ayuda ${i === actual ? "activo" : ""}" data-punto="${i}" aria-label="Paso ${i + 1}"></button>`).join("");
    modal.querySelector("[data-anterior]").disabled = actual === 0;
    modal.querySelector("[data-siguiente]").textContent =
      actual === guia.pasos.length - 1 ? guia.final(opciones) : "Siguiente";
  }

  // La guía «Primeros pasos» en la misma ventana; «Volver a la ayuda» regresa al paso en que estaba.
  async function primerosPasos() {
    enPrimerosPasos = true;
    modal.querySelector("#ayudaTitulo").textContent = "Primeros pasos";
    modal.querySelector(".ayuda-dibujo").hidden = true;
    modal.querySelector("[data-guia-contenedor]").hidden = true;
    modal.querySelector(".ayuda-puntos").replaceChildren();
    modal.querySelector("[data-anterior]").hidden = true;
    modal.querySelector("[data-siguiente]").textContent = "Volver a la ayuda";
    const texto = modal.querySelector(".ayuda-texto");
    texto.textContent = "Cargando…";
    try {
      texto.innerHTML = await html(opciones.primerosPasos);
    } catch (error) {
      texto.textContent = error.message;
    }
  }

  // Otras guías (por ejemplo, la ayuda de cada pantalla en ayuda-opciones.js) se suman aquí.
  window.registrarGuias = nuevas => Object.assign(guias, nuevas);
  window.existeAyuda = nombre => nombre in guias;

  window.abrirAyuda = (nombre, opcionesGuia = {}) => {
    guia = guias[nombre];
    if (!guia) return;
    if (!modal) crear();
    opciones = opcionesGuia;
    mostrar(opcionesGuia.paso ?? 0);
    bootstrap.Modal.getOrCreateInstance(modal).show();
  };

  // data-paso="N" abre la guía directamente en ese paso (por ejemplo, la sección de problemas).
  document.addEventListener("click", e => {
    const disparador = e.target.closest("[data-ayuda]");
    if (!disparador) return;
    e.preventDefault();
    window.abrirAyuda(disparador.dataset.ayuda, {
      agregar: disparador.dataset.agregar === "1",
      primerosPasos: disparador.dataset.primerosPasos,
      paso: disparador.dataset.paso ? Number(disparador.dataset.paso) : 0
    });
  });
})();
