// Lógica del nodo "¿Es respuesta a un mail mío?" (Code node de n8n).
// Se mantiene en un archivo aparte para poder probarla con `node probar-logica.js`.
// Recibe el hilo de Gmail (con returnOnlyMessages = false) y el mail que disparó el flujo.
function evaluar(hilo, mail) {
  const mensajes = Array.isArray(hilo.messages) ? hilo.messages : [];
  const etiquetas = (m) => [
    ...(m.labelIds || []),
    ...((m.labels || []).map((l) => l.id)),
  ];
  const yoEscribi = mensajes.some((m) => etiquetas(m).includes('SENT'));
  const de = mail.From || mail.from || '(remitente desconocido)';
  const asunto = mail.Subject || mail.subject || '(sin asunto)';
  const resumen = String(mail.snippet || '').replace(/\s+/g, ' ').trim().slice(0, 200);
  const rebote = /mailer-daemon|postmaster|mail delivery/i.test(de);
  const link = 'https://mail.google.com/mail/u/0/#all/' + (mail.threadId || hilo.id || '');
  const texto =
    (rebote ? '⚠️ Rebotó un mail tuyo' : '📩 Te respondió ' + de) +
    '\nAsunto: ' + asunto +
    (resumen ? '\n"' + resumen + '"' : '') +
    '\n' + link;
  return { yoEscribi, rebote, de, asunto, resumen, link, texto };
}
if (typeof module !== 'undefined') module.exports = { evaluar };
