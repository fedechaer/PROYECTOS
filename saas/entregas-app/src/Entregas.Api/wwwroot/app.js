// Utilidades compartidas por todas las pantallas.
const $ = s => document.querySelector(s);

async function api(url, { method = "GET", body, sinRedirigir = false } = {}) {
  const opt = { method, credentials: "same-origin", headers: {} };
  if (body instanceof FormData) opt.body = body;
  else if (body !== undefined) { opt.headers["Content-Type"] = "application/json"; opt.body = JSON.stringify(body); }
  const r = await fetch(url, opt);
  if (r.status === 401 && !sinRedirigir) { location.href = "/"; throw new Error("Sesión vencida"); }
  const data = (r.headers.get("content-type") || "").includes("json") ? await r.json() : null;
  if (!r.ok) throw new Error(data?.error || data?.title || (r.status === 403 ? "No tenés permiso" : `Error ${r.status}`));
  return data;
}

const esc = s => String(s ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
const hoyISO = () => new Date().toLocaleDateString("sv-SE"); // yyyy-mm-dd en hora local
// ---------- Vocabulario según el rubro de la empresa ----------
const VOCAB = {
  Reparto: {
    entrega: "entrega", entregas: "entregas", Entrega: "Entrega", Entregas: "Entregas",
    chofer: "chofer", choferes: "choferes", Chofer: "Chofer", Choferes: "Choferes",
    agenda: "Reparto", detalle: "Detalle", detalleEj: "Ej: 6 cajones agua 2L", accion: "Entregar",
    recibe: "Nombre de quien recibe", comprobante: "Comprobante de entrega", servicio: false,
    estados: { Pendiente: "Pendiente", Entregado: "Entregado", Parcial: "Parcial", Rechazado: "Rechazado" },
    iconos: { Entregado: "✅", Parcial: "⚠️", Rechazado: "⛔" },
    motivo: "Motivo / qué faltó", motivoEj: "Ej: faltaron 2 cajones, local cerrado...",
  },
  ServicioTecnico: {
    entrega: "visita", entregas: "visitas", Entrega: "Visita", Entregas: "Visitas",
    chofer: "técnico", choferes: "técnicos", Chofer: "Técnico", Choferes: "Técnicos",
    agenda: "Agenda", detalle: "Problema / pedido", detalleEj: "Ej: qué pidió el cliente", accion: "Atender",
    recibe: "Nombre de quien firma", comprobante: "Comprobante de servicio", servicio: true,
    estados: { Pendiente: "Pendiente", Entregado: "Terminado", Parcial: "Queda pendiente", Rechazado: "No se pudo" },
    iconos: { Entregado: "✅", Parcial: "🔧", Rechazado: "⛔" },
    motivo: "Qué falta o por qué no se pudo", motivoEj: "Ej: hay que pedir el repuesto, no había nadie...",
  },
};
let T = VOCAB.Reparto;
// Módulos encendidos y campos propios de la empresa (los configura el súper administrador).
let M = {};
let CAMPOS = [];
const mayus = s => s ? s[0].toUpperCase() + s.slice(1) : s;

// Arma el vocabulario: el del rubro + las palabras que la empresa renombró.
function vocabulario(m) {
  const base = VOCAB[m.rubro] || VOCAB.Reparto;
  const v = m.vocabulario || {};
  const t = { ...base, estados: { ...base.estados } };
  for (const k of ["entrega", "entregas", "chofer", "choferes"]) if (v[k]) { t[k] = v[k]; t[mayus(k)] = mayus(v[k]); }
  if (v.agenda) t.agenda = v.agenda;
  if (v.detalle) t.detalle = v.detalle;
  if (v.comprobante) t.comprobante = v.comprobante;
  for (const k of ["Entregado", "Parcial", "Rechazado"]) if (v[k]) t.estados[k] = v[k];
  return t;
}

// Campo propio como input (name="extra.clave").
function campoExtraHtml(c, valor = "") {
  const id = `extra-${c.clave}`, req = c.obligatorio ? " *" : "", nombre = `extra.${c.clave}`;
  let input;
  if (c.tipo === "Lista") input = `<select id="${id}" name="${nombre}"><option value="">—</option>${c.opciones.map(o => `<option ${o === valor ? "selected" : ""}>${esc(o)}</option>`).join("")}</select>`;
  else if (c.tipo === "SiNo") input = `<select id="${id}" name="${nombre}"><option value="">—</option><option ${valor === "Sí" ? "selected" : ""}>Sí</option><option ${valor === "No" ? "selected" : ""}>No</option></select>`;
  else input = `<input id="${id}" name="${nombre}" value="${esc(valor)}" type="${c.tipo === "Fecha" ? "date" : "text"}" ${c.tipo === "Numero" ? 'inputmode="decimal"' : ""} maxlength="300">`;
  return `<label class="f" for="${id}">${esc(c.nombre)}${req}</label>${input}`;
}
const camposDe = momento => CAMPOS.filter(c => c.momento === momento);
function leerExtras(cont) {
  const r = {};
  cont.querySelectorAll('[name^="extra."]').forEach(el => { if (el.value.trim()) r[el.name.slice(6)] = el.value.trim(); });
  return r;
}
// "monto: 1500 · pago: Efectivo" con los nombres lindos.
function extrasTexto(extras) {
  return Object.entries(extras || {}).map(([k, v]) => `${esc(CAMPOS.find(c => c.clave === k)?.nombre || k)}: ${esc(v)}`).join(" · ");
}

const pill = estado => `<span class="pill ${estado}">${esc(T.estados[estado] || estado)}</span>`;
const fechaCorta = iso => iso ? new Date(iso + "T12:00").toLocaleDateString("es-UY", { day: "2-digit", month: "2-digit", year: "numeric" }) : "";

// ---------- Marca de la empresa: color, tipografía y logo ----------
function mezclar(hex, conBlanco) {
  const n = parseInt(hex.slice(1), 16), c = [n >> 16, (n >> 8) & 255, n & 255];
  return "#" + c.map(v => Math.round(v + (255 - v) * conBlanco).toString(16).padStart(2, "0")).join("");
}
function aplicarMarca(m, urlLogo = "/api/empresa/logo") {
  if (!m) return;
  T = vocabulario(m);
  M = m.modulos || {};
  CAMPOS = m.campos || [];
  const raiz = document.documentElement.style;
  raiz.setProperty("--brand", m.color);
  raiz.setProperty("--brand2", mezclar(m.color, .88));
  raiz.setProperty("--brand3", mezclar(m.color, .55));
  // Estilo del encabezado y de las esquinas.
  const cab = { Oscuro: ["#14202b", "#fff", "#b9c6d2", m.color], Color: [m.color, "#fff", "rgba(255,255,255,.8)", mezclar(m.color, .35)],
                Claro: ["#fff", "#14202b", "#5d6b78", m.color] }[m.encabezado] || null;
  if (cab) [["--cab-bg", 0], ["--cab-ink", 1], ["--cab-sub", 2], ["--cab-borde", 3]].forEach(([v, i]) => raiz.setProperty(v, cab[i]));
  const rectos = m.bordes === "Rectos";
  raiz.setProperty("--r", rectos ? "4px" : "14px");
  raiz.setProperty("--r2", rectos ? "3px" : "10px");
  document.querySelector('meta[name="theme-color"]')?.setAttribute("content", m.encabezado === "Claro" ? "#ffffff" : m.encabezado === "Color" ? m.color : "#14202b");
  if (m.fuente && m.fuente !== "Sistema") {
    let l = document.getElementById("fuenteMarca");
    if (!l) { l = document.createElement("link"); l.id = "fuenteMarca"; l.rel = "stylesheet"; document.head.append(l); }
    l.href = `https://fonts.googleapis.com/css2?family=${encodeURIComponent(m.fuente)}:wght@400;600;700;800&display=swap`;
    raiz.setProperty("--fuente", `"${m.fuente}", system-ui, sans-serif`);
  } else raiz.removeProperty("--fuente");
  // Logo o nombre de la empresa en el encabezado.
  const logo = document.querySelector(".logo[data-marca]");
  if (logo) logo.innerHTML = m.tieneLogo
    ? `<img src="${urlLogo}?v=${Date.now()}" alt="${esc(m.nombre)}">`
    : esc(m.nombre);
  // Textos marcados con data-t="clave" en el HTML.
  document.querySelectorAll("[data-t]").forEach(el => el.textContent = T[el.dataset.t] ?? el.textContent);
  document.querySelectorAll(".solo-servicio").forEach(el => el.classList.toggle("hidden", !T.servicio));
  document.querySelectorAll(".solo-reparto").forEach(el => el.classList.toggle("hidden", T.servicio));
  // data-mod="fotos" se esconde si el módulo está apagado (data-mod="firma" se apaga con firma = "No").
  document.querySelectorAll("[data-mod]").forEach(el => {
    const v = M[el.dataset.mod];
    el.classList.toggle("hidden", v === false || v === "No");
  });
}
const fechaLarga = iso => new Date(iso + "T12:00").toLocaleDateString("es-UY", { weekday: "long", day: "numeric", month: "long" });
const urlComprobante = token => `${location.origin}/comprobante.html?t=${token}`;

// 099 123 456 → 59899123456 (formato que pide wa.me)
function numeroWhatsApp(tel) {
  const d = String(tel || "").replace(/\D/g, "");
  if (!d) return "";
  if (d.startsWith("598")) return d;
  return "598" + d.replace(/^0/, "");
}
function linkWhatsApp(e, empresa) {
  const txt = `${empresa}: ${T.comprobante.toLowerCase()} #${e.id} (${T.estados[e.estado]}) para ${e.cliente}.\n${urlComprobante(e.token)}`;
  return `https://wa.me/${numeroWhatsApp(e.telefono)}?text=${encodeURIComponent(txt)}`;
}

function toast(msg, error = false) {
  const t = document.createElement("div");
  t.className = "toast" + (error ? " err" : "");
  t.textContent = msg;
  document.body.append(t);
  setTimeout(() => t.remove(), 3200);
}

async function salir() {
  await api("/api/auth/logout", { method: "POST", sinRedirigir: true }).catch(() => {});
  location.href = "/";
}

// Carga el usuario logueado y lo manda a su pantalla si está en la equivocada.
async function sesion(rolEsperado) {
  const yo = await api("/api/auth/yo");
  if (yo.rol === "Super") { if (rolEsperado !== "Super") { location.href = "/gestion.html"; throw new Error("redirigiendo"); } return yo; }
  aplicarMarca(yo.marca);
  if (rolEsperado && yo.rol !== rolEsperado) { location.href = yo.rol === "Admin" ? "/panel.html" : "/chofer.html"; throw new Error("redirigiendo"); }
  if (yo.soporte) bandaSoporte(yo);
  bandaPrueba(yo.marca);
  return yo;
}

// Aviso discreto mientras la empresa usa la base de prueba: lo que carguen ahora no va a la base real.
function bandaPrueba(m) {
  if (!m || m.ambiente !== "Prueba") return;
  const b = document.createElement("div");
  b.className = "banda-prueba";
  const hasta = m.pruebaHasta ? ` hasta el ${new Date(m.pruebaHasta + "T12:00").toLocaleDateString("es-UY", { day: "numeric", month: "long" })}` : "";
  b.textContent = `Período de prueba${hasta}. Usalo con datos reales: al confirmar se pasan sus usuarios y clientes.`;
  document.body.prepend(b);
}

// Aviso arriba cuando el súper administrador está dentro de una empresa.
function bandaSoporte(yo) {
  const b = document.createElement("div");
  b.className = "banda-soporte";
  b.innerHTML = `Modo soporte · estás viendo <b>${esc(yo.empresa)}</b> <button class="sec">Volver a gestión</button>`;
  b.querySelector("button").onclick = async () => { await api("/api/super/volver", { method: "POST" }); location.href = "/gestion.html"; };
  document.body.prepend(b);
}

// Id único para cada confirmación del chofer (crypto.randomUUID solo existe en https/localhost).
const nuevoId = () => (crypto.randomUUID ? crypto.randomUUID()
  : Date.now().toString(36) + Math.random().toString(36).slice(2) + Math.random().toString(36).slice(2));

// Diálogo "Cambiar contraseña", igual para dueño y chofer.
function cambiarClave() {
  let dlg = document.getElementById("dlgClave");
  if (!dlg) {
    dlg = document.createElement("dialog");
    dlg.id = "dlgClave";
    dlg.innerHTML = `<h3>Cambiar contraseña</h3>
      <form class="form" method="dialog">
        <label class="f">Contraseña actual</label><input name="actual" type="password" autocomplete="current-password" required>
        <label class="f">Contraseña nueva (mínimo 6)</label><input name="nueva" type="password" minlength="6" maxlength="100" autocomplete="new-password" required>
        <label class="f">Repetir la nueva</label><input name="repetir" type="password" autocomplete="new-password" required>
        <div class="actions"><button type="button" class="btn sec" data-cerrar>Cancelar</button><button class="btn">Guardar</button></div>
      </form>`;
    document.body.append(dlg);
    dlg.querySelector("[data-cerrar]").onclick = () => dlg.close();
    dlg.querySelector("form").onsubmit = async e => {
      e.preventDefault();
      const f = Object.fromEntries(new FormData(e.target));
      if (f.nueva !== f.repetir) return toast("Las contraseñas nuevas no coinciden", true);
      try {
        await api("/api/auth/clave", { method: "POST", body: { actual: f.actual, nueva: f.nueva } });
        dlg.close(); toast("Contraseña cambiada");
      } catch (err) { toast(err.message, true); }
    };
  }
  dlg.querySelector("form").reset();
  dlg.showModal();
}

// Achica una foto en el celular antes de subirla (ahorra datos y espacio).
function achicarFoto(file, lado = 1280, calidad = .75) {
  return new Promise((ok, mal) => {
    const img = new Image();
    img.onload = () => {
      const k = Math.min(1, lado / Math.max(img.width, img.height));
      const c = document.createElement("canvas");
      c.width = Math.round(img.width * k); c.height = Math.round(img.height * k);
      c.getContext("2d").drawImage(img, 0, 0, c.width, c.height);
      URL.revokeObjectURL(img.src);
      c.toBlob(ok, "image/jpeg", calidad);
    };
    img.onerror = () => mal(new Error("No se pudo leer la foto"));
    img.src = URL.createObjectURL(file);
  });
}

// Miniaturas de fotos que se abren en grande al tocarlas.
const tiraFotos = (fotos, url) => fotos?.length ? `<div class="fotos">${fotos.map(f =>
  `<a href="${url(f)}" target="_blank" rel="noopener"><img src="${url(f)}" alt="Foto ${f.tipo}" loading="lazy"><span>${f.tipo === "Despues" ? "Después" : f.tipo === "Otra" ? "Foto" : "Antes"}</span></a>`).join("")}</div>` : "";
