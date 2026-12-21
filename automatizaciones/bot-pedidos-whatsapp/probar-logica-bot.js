const assert = require('assert');
const { leerMensajes, separarRespuesta } = require('./logica-bot.js');

// Webhook real de Meta (forma de "value")
const ev = { messaging_product: 'whatsapp', metadata: { phone_number_id: '123' },
  contacts: [{ profile: { name: 'Ana' }, wa_id: '59899111222' }],
  messages: [{ from: '59899111222', id: 'wamid.1', type: 'text', text: { body: 'Hola, se me rompió el calefón' } }] };
let r = leerMensajes([ev]);
assert.deepStrictEqual(r, [{ telefono: '59899111222', nombre: 'Ana', mensaje: 'Hola, se me rompió el calefón', idMensaje: 'wamid.1' }]);

// Aviso de estado (leído/entregado): no genera nada
assert.deepStrictEqual(leerMensajes([{ statuses: [{ status: 'read' }] }]), []);

// Audio
r = leerMensajes([{ contacts: [], messages: [{ from: '598', id: 'x', type: 'audio' }] }]);
assert.ok(r[0].mensaje.includes('audio'));

// Respuesta normal (sin pedido)
r = separarRespuesta('¿En qué barrio estás?');
assert.deepStrictEqual(r, { respuesta: '¿En qué barrio estás?', pedido: null });

// Respuesta con pedido
r = separarRespuesta('¡Perfecto Ana! Te escribimos para confirmar el horario.\nPEDIDO_LISTO {"nombre":"Ana","direccion":"Malvín, Orinoco 5000","equipo":"Calefón James 60 L","problema":"No calienta","horario":"martes de tarde"}');
assert.strictEqual(r.respuesta, '¡Perfecto Ana! Te escribimos para confirmar el horario.');
assert.strictEqual(r.pedido.equipo, 'Calefón James 60 L');

// JSON roto: no se registra pedido, pero el cliente no ve la marca
r = separarRespuesta('Listo.\nPEDIDO_LISTO {"nombre": ');
assert.strictEqual(r.pedido, null);
assert.ok(!r.respuesta.includes('PEDIDO_LISTO'));

console.log('OK: 6 casos');
