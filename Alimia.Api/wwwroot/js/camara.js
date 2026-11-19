// Foto de la entrada: cámara frontal del equipo o, si no se puede abrir, una foto adjunta (vista parcial _Camara).
// Toda foto se reduce a JPEG de ANCHO_FOTO px antes de enviarla (las del celular pesan varios MB).
const ANCHO_FOTO = 640;
const CALIDAD_FOTO = 0.8;

function crearCamara(contenedor) {
  const video = contenedor.querySelector("video");
  const lienzo = contenedor.querySelector("canvas");
  const sinCamara = contenedor.querySelector("[data-sin-camara]");
  const tomar = contenedor.querySelector("[data-tomar]");
  const repetir = contenedor.querySelector("[data-repetir]");
  const adjuntar = contenedor.querySelector("[data-adjuntar]");
  let flujo = null;
  let tieneFoto = false;
  // El formulario donde está la cámara no se envía sin foto (lo revisa el validador común).
  agregarRegla(contenedor.closest("form"), () => tieneFoto ? null : "Tómate la foto o adjunta una.");

  function mostrarVista(foto) {
    tieneFoto = foto;
    lienzo.hidden = !foto;
    video.hidden = foto || !flujo;
    sinCamara.hidden = foto || !!flujo;
    tomar.hidden = foto || !flujo;
    repetir.hidden = !foto;
  }

  function dibujar(fuente, ancho, alto) {
    lienzo.width = ANCHO_FOTO;
    lienzo.height = Math.round(ANCHO_FOTO * alto / ancho);
    lienzo.getContext("2d").drawImage(fuente, 0, 0, lienzo.width, lienzo.height);
    mostrarVista(true);
  }

  tomar.addEventListener("click", () => dibujar(video, video.videoWidth, video.videoHeight));
  repetir.addEventListener("click", () => { adjuntar.value = ""; mostrarVista(false); });
  adjuntar.addEventListener("change", () => {
    const archivo = adjuntar.files[0];
    if (!archivo) return;
    const lector = new FileReader();
    lector.onload = () => {
      const imagen = new Image();
      imagen.onload = () => dibujar(imagen, imagen.naturalWidth, imagen.naturalHeight);
      imagen.src = lector.result;
    };
    lector.readAsDataURL(archivo);
  });

  return {
    async abrir() {
      try {
        flujo = await navigator.mediaDevices.getUserMedia({ video: { facingMode: "user" }, audio: false });
        video.srcObject = flujo;
      } catch {
        flujo = null;
      }
      mostrarVista(false);
    },
    cerrar() {
      flujo?.getTracks().forEach(pista => pista.stop());
      flujo = null;
      video.srcObject = null;
      adjuntar.value = "";
    },
    obtenerFoto: () => new Promise(resolver => lienzo.toBlob(resolver, "image/jpeg", CALIDAD_FOTO))
  };
}
