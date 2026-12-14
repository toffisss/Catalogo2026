// Práctica 4 · elección de la webcam para las páginas de gestos y mirada.
//
// Problema: getUserMedia() abre la cámara "por defecto" del sistema, que a veces
// es una cámara virtual (OBS, Teams, Snap…) o la de infrarrojos de Windows Hello,
// y entonces llega una imagen NEGRA aunque la cámara "funcione".
// Solución: se prueban las cámaras disponibles (primero la que funcionó la última
// vez y las que no parecen virtuales/IR) y se queda con la primera que da imagen.

const CLAVE = "catalogo.camara";
const SOSPECHOSAS = /virtual|obs|snap|ir camera|infrared|infrarroj|windows hello|nvidia broadcast|manycam|xsplit/i;

/** Brillo medio (0-255) de un fotograma del vídeo. */
function brillo(video, lienzo) {
  const g = lienzo.getContext("2d", { willReadFrequently: true });
  g.drawImage(video, 0, 0, lienzo.width, lienzo.height);
  const d = g.getImageData(0, 0, lienzo.width, lienzo.height).data;
  let s = 0;
  for (let i = 0; i < d.length; i += 4) s += d[i] + d[i + 1] + d[i + 2];
  return s / (d.length / 4) / 3;
}

/** Espera hasta ms milisegundos a que el vídeo dé una imagen que no sea negra. */
async function daImagen(video, ms) {
  const lienzo = Object.assign(document.createElement("canvas"), { width: 32, height: 24 });
  const fin = performance.now() + ms;
  while (performance.now() < fin) {
    await new Promise(r => setTimeout(r, 150));
    if (video.readyState >= 2 && brillo(video, lienzo) > 12) return true;
  }
  return false;
}

/**
 * Abre una webcam que dé imagen y la conecta al <video>.
 * @param video  elemento <video> de la página
 * @param avisar función (texto) para informar a C#/al usuario
 * @returns la etiqueta de la cámara elegida
 */
export async function abrirCamara(video, avisar) {
  const restricciones = id => ({ video: { width: 640, height: 480, ...(id ? { deviceId: { exact: id } } : {}) } });

  // 1) Primer intento: la guardada o la del sistema (también sirve para obtener permiso y nombres)
  let guardada = null;
  try { guardada = localStorage.getItem(CLAVE); } catch { }
  let flujo;
  try { flujo = await navigator.mediaDevices.getUserMedia(restricciones(guardada)); }
  catch { flujo = await navigator.mediaDevices.getUserMedia(restricciones(null)); }

  const camaras = (await navigator.mediaDevices.enumerateDevices()).filter(d => d.kind === "videoinput");
  avisar(`Cámaras encontradas: ${camaras.map(c => c.label || "(sin nombre)").join(" · ")}`);

  const probar = async f => {
    video.srcObject = f;
    await video.play().catch(() => { });
    return daImagen(video, 2500);
  };

  if (await probar(flujo)) return guardar(flujo);

  // 2) Imagen negra: se prueban las demás, primero las que no parecen virtuales ni IR
  const actual = flujo.getVideoTracks()[0]?.getSettings().deviceId;
  flujo.getTracks().forEach(t => t.stop());
  const orden = camaras
    .filter(c => c.deviceId !== actual)
    .sort((a, b) => SOSPECHOSAS.test(a.label) - SOSPECHOSAS.test(b.label));
  for (const c of orden) {
    avisar(`La cámara da imagen negra. Probando «${c.label || "otra cámara"}»…`);
    let f;
    try { f = await navigator.mediaDevices.getUserMedia(restricciones(c.deviceId)); }
    catch { continue; }
    if (await probar(f)) return guardar(f);
    f.getTracks().forEach(t => t.stop());
  }
  throw new Error("Ninguna cámara da imagen. Revisa que no esté tapada, que no la use otra aplicación (Cámara, Teams…) y la privacidad de la cámara en Windows.");

  function guardar(f) {
    const pista = f.getVideoTracks()[0];
    try { localStorage.setItem(CLAVE, pista.getSettings().deviceId); } catch { }
    return pista.label || "cámara";
  }
}
