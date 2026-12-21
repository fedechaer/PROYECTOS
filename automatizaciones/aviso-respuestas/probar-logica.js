// Prueba la lógica sin n8n ni Gmail: node probar-logica.js
const assert = require('assert');
const { evaluar } = require('./logica.js');

const mail = { threadId: 't1', From: 'Juan Rodriguez <juan@ejemplo.uy>', Subject: 'Re: Consulta', snippet: 'Hola Federico.  Muchas gracias por tu propuesta.' };

// 1) Hilo donde yo mandé el primer mail (formato simplificado de n8n: labels [{id,name}])
let r = evaluar({ id: 't1', messages: [{ labels: [{ id: 'SENT', name: 'SENT' }] }, { labels: [{ id: 'INBOX', name: 'INBOX' }] }] }, mail);
assert.strictEqual(r.yoEscribi, true);
assert.ok(r.texto.startsWith('📩 Te respondió Juan Rodriguez'));
assert.ok(r.texto.includes('"Hola Federico. Muchas gracias por tu propuesta."'));

// 2) Formato crudo de la API (labelIds)
r = evaluar({ messages: [{ labelIds: ['SENT'] }, { labelIds: ['INBOX'] }] }, mail);
assert.strictEqual(r.yoEscribi, true);

// 3) Newsletter: nadie le escribió primero -> no avisa
r = evaluar({ messages: [{ labels: [{ id: 'INBOX' }, { id: 'CATEGORY_UPDATES' }] }] }, { ...mail, From: 'LinkedIn <jobs@linkedin.com>' });
assert.strictEqual(r.yoEscribi, false);

// 4) Rebote
r = evaluar({ messages: [{ labelIds: ['SENT'] }, { labelIds: ['INBOX'] }] }, { ...mail, From: 'Mail Delivery Subsystem <mailer-daemon@googlemail.com>' });
assert.strictEqual(r.rebote, true);
assert.ok(r.texto.startsWith('⚠️ Rebotó'));

console.log('OK: 4 casos');
console.log('\nEjemplo de aviso:\n' + evaluar({ messages: [{ labelIds: ['SENT'] }] }, mail).texto);
