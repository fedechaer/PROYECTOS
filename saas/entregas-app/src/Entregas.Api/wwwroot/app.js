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
const pill = estado => `<span class="pill ${estado}">${estado}</span>`;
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
  const txt = `${empresa}: comprobante de entrega #${e.id} (${e.estado}) para ${e.cliente}.\n${urlComprobante(e.token)}`;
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
  if (rolEsperado && yo.rol !== rolEsperado) { location.href = yo.rol === "Admin" ? "/panel.html" : "/chofer.html"; throw new Error("redirigiendo"); }
  return yo;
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
