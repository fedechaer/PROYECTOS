// Lógica de los dos nodos Code del bot (se copia tal cual dentro del flujo de n8n).
// Probar sin n8n: node probar-logica-bot.js

// 1) Del webhook de WhatsApp (Meta) saca teléfono, nombre y texto.
//    Ignora avisos de estado (entregado/leído), que también llegan por el mismo webhook.
function leerMensajes(eventos) {
  const salida = [];
  for (const ev of eventos) {
    const valor = ev.value || ev; // el trigger de n8n entrega el "value" del webhook
    const contactos = valor.contacts || [];
    for (const m of valor.messages || []) {
      const contacto = contactos.find((c) => c.wa_id === m.from) || contactos[0] || {};
      let mensaje;
      if (m.type === 'text') mensaje = (m.text && m.text.body) || '';
      else if (m.type === 'interactive') mensaje = JSON.stringify(m.interactive);
      else mensaje = '[El cliente mandó un mensaje de tipo "' + m.type + '" que el bot no puede leer. Pedile que lo escriba.]';
      salida.push({
        telefono: m.from,
        nombre: (contacto.profile && contacto.profile.name) || '',
        mensaje,
        idMensaje: m.id,
      });
    }
  }
  return salida;
}

// 2) Separa lo que se le contesta al cliente de la marca interna PEDIDO_LISTO {...}.
const MARCA = 'PEDIDO_LISTO';
function separarRespuesta(textoAgente) {
  const texto = String(textoAgente || '');
  const i = texto.indexOf(MARCA);
  if (i === -1) return { respuesta: texto.trim(), pedido: null };
  const respuesta = texto.slice(0, i).trim();
  const resto = texto.slice(i + MARCA.length);
  const ini = resto.indexOf('{');
  const fin = resto.lastIndexOf('}');
  let pedido = null;
  if (ini !== -1 && fin > ini) {
    try { pedido = JSON.parse(resto.slice(ini, fin + 1)); } catch (e) { pedido = null; }
  }
  const campos = ['nombre', 'direccion', 'equipo', 'problema', 'horario'];
  if (pedido) {
    for (const c of campos) pedido[c] = String(pedido[c] ?? '').slice(0, 300);
  }
  return { respuesta: respuesta || '¡Listo! Ya registramos tu pedido.', pedido };
}

if (typeof module !== 'undefined') module.exports = { leerMensajes, separarRespuesta };
