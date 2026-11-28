/* =========================================================
   Portada: comparador antes/después (P1) y cuestionario (P2)
   Usa la lista de webs de webs.js para mostrar ejemplos del rubro.
   ========================================================= */
{
  const $ = s => document.querySelector(s);
  const $$ = s => [...document.querySelectorAll(s)];
  const WHATSAPP = "59899075625";

  /* ---------- P1 · Antes y después ---------- */
  const box = $("#adBox"), rango = $("#adRange");
  if (box && rango) rango.oninput = () => box.style.setProperty("--x", rango.value + "%");

  /* ---------- P2 · ¿Qué necesita tu negocio? ---------- */
  const OPCIONES = {
    rubro: [["Gastronomía", "🍕 Comida"], ["Belleza", "💇 Belleza"], ["Salud y deporte", "💪 Salud y deporte"], ["Tiendas", "🛍️ Tienda o productos"], ["Profesionales", "💼 Servicios profesionales"], ["Otro", "✨ Otro"]],
    meta:  [["vidriera", "Que me encuentren en Google"], ["pedidos", "Recibir pedidos ordenados"], ["turnos", "Dar turnos o reservas"], ["stock", "Vender con stock"]],
    canal: [["WhatsApp", "WhatsApp"], ["Instagram", "Instagram"], ["teléfono", "Teléfono"], ["el local", "En el local"]]
  };
  const SOLUCION = {
    vidriera: ["Una web vidriera", "Quién sos, qué ofrecés, horarios, ubicación y botones directos para escribirte. Lo justo para que te encuentren y te contacten."],
    pedidos:  ["Un catálogo con pedidos", "Tus productos o tu menú con precios y un carrito que arma el pedido completo y te lo manda en un solo mensaje."],
    turnos:   ["Turnos y reservas online", "La persona elige servicio, día y hora, y te llega la reserva ordenada. Menos ida y vuelta, menos huecos en la agenda."],
    stock:    ["Una tienda con stock", "Catálogo con talles, colores y stock que se actualiza desde una planilla de Google: cambiás una celda y listo."]
  };
  const R = {rubro: "", meta: "", canal: ""};
  const esc = t => String(t).replace(/[&<>"']/g, c => ({"&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"}[c]));

  function pintar(){
    $$(".qz-ops").forEach(g => {
      const k = g.dataset.q;
      g.innerHTML = OPCIONES[k].map(([v, t]) => `<button type="button" class="${R[k] === v ? "on" : ""}" data-v="${esc(v)}" aria-pressed="${R[k] === v}">${esc(t)}</button>`).join("");
      g.querySelectorAll("button").forEach(b => b.onclick = () => { R[k] = R[k] === b.dataset.v ? "" : b.dataset.v; pintar(); });
    });
    const res = $("#qzRes");
    if (!R.rubro || !R.meta || !R.canal){ res.innerHTML = ""; return; }
    const [titulo, texto] = SOLUCION[R.meta];
    const todas = (typeof PROYECTOS !== "undefined" ? PROYECTOS : []).concat(typeof EJEMPLOS !== "undefined" ? EJEMPLOS : []);
    const ejemplos = todas.filter(p => p.rubro === R.rubro).slice(0, 3);
    const extra = R.canal === "Instagram" ? " Además, la web le da un link claro a tu biografía de Instagram." :
                  R.canal === "teléfono" ? " Así atendés menos llamadas para preguntas que la web ya responde." :
                  R.canal === "el local" ? " Así también te encuentran los que todavía no pasaron por el local." : "";
    const rubroTxt = OPCIONES.rubro.find(o => o[0] === R.rubro)[1].replace(/^\S+\s/, "").toLowerCase();
    const msg = `¡Hola Federico! Hice el cuestionario de tu web 🙌\n\n• Mi negocio: ${rubroTxt}\n• Quiero: ${OPCIONES.meta.find(o => o[0] === R.meta)[1].toLowerCase()}\n• Hoy me contactan por: ${R.canal}\n\n¿Lo charlamos?`;
    res.innerHTML = `<small style="color:#9aa3ad;font-weight:700">Te recomiendo</small><h3>${esc(titulo)}</h3><p>${esc(texto + extra)}</p>
      ${ejemplos.length ? `<div><small style="color:#9aa3ad">Mirá ejemplos de tu rubro:</small><div class="qz-ej">${ejemplos.map(e => `<a href="${e.ruta}" target="_blank" rel="noopener">${esc(e.nombre)} ↗</a>`).join("")}</div></div>` : ""}
      <a class="btn wa" href="https://wa.me/${WHATSAPP}?text=${encodeURIComponent(msg)}" target="_blank" rel="noopener">💬 Lo charlamos por WhatsApp</a>`;
  }
  if ($("#qz")) pintar();
}
