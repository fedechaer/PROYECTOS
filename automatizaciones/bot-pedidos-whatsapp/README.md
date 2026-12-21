# Bot de pedidos de service por WhatsApp (n8n + Claude)

Un cliente le escribe al WhatsApp de la empresa ("se me rompió el calefón"). El bot charla con él, pide los
datos que faltan y, cuando el cliente confirma, **guarda el pedido** y **le avisa al dueño por Telegram**.

```
Mensaje de WhatsApp → Leer mensaje → Asistente (Claude + memoria por cliente) → Separar respuesta y pedido
                                                                                 ├→ Responder por WhatsApp
                                                                                 └→ ¿Pedido completo? → Guardar pedido → Avisar al dueño
```

Ejemplo de charla:

> **Cliente:** Hola, el calefón no calienta
> **Bot:** ¡Hola! Qué macana. ¿Me decís tu nombre y en qué barrio estás?
> **Cliente:** Ana, en Malvín, Orinoco 5000
> **Bot:** Gracias Ana. ¿De qué marca es el calefón y qué día y horario te queda cómodo?
> **Cliente:** James de 60 litros, el martes de tarde
> **Bot:** Te confirmo: Ana, Orinoco 5000 (Malvín), calefón James 60 L que no calienta, martes de tarde. ¿Está todo bien?
> **Cliente:** Sí
> **Bot:** ¡Perfecto! Ya quedó registrado. Te escribimos para confirmar el horario.

Y al dueño le llega:

```
🛠️ Pedido nuevo por WhatsApp
Ana (+59899111222)
Malvín, Orinoco 5000
Equipo: Calefón James 60 L
Problema: No calienta
Horario: martes de tarde
```

## Archivos

| Archivo | Para qué |
|---|---|
| `flujo-bot-pedidos.json` | El flujo para importar en n8n. |
| `prompt-sistema.md` | Las instrucciones del asistente, para leerlas y ajustarlas por empresa. |
| `logica-bot.js` | Lectura del mensaje de Meta y separación de la marca `PEDIDO_LISTO` (el mismo código de los nodos Code). |
| `probar-logica-bot.js` | Pruebas sin n8n: `node probar-logica-bot.js`. |

## Qué está probado y qué no

- ✅ El flujo **importa sin errores** en n8n 2.50 y las pruebas de la lógica pasan (6 casos).
- ❌ **No está probado con WhatsApp ni con Claude de verdad**: hace falta la cuenta de Meta y una clave de la
  API de Anthropic. La primera prueba real puede necesitar ajustes chicos.

## Cómo funciona por dentro

- **Memoria por cliente:** cada número de teléfono tiene su propia conversación (últimos 20 mensajes).
  La memoria de este nodo vive dentro de n8n y **se borra si n8n se reinicia**. Para producción conviene
  cambiarla por memoria en Postgres o Redis (n8n tiene esos nodos).
- **Cómo se detecta el pedido:** cuando el cliente confirma, Claude agrega al final una línea
  `PEDIDO_LISTO {...}` con los datos. El nodo *Separar respuesta y pedido* la saca del mensaje (el cliente
  no la ve) y, si está bien formada, el pedido se guarda.
- **Dónde se guarda:** en una **Data Table** de n8n llamada `pedidos_service` (es una tabla interna, no hace
  falta Google Sheets). Más adelante se puede mandar a la API de Entregas / órdenes de trabajo.

## Puesta en marcha

### 1. n8n accesible desde internet

Meta manda los mensajes a n8n por *webhook*, así que n8n tiene que tener una dirección pública con HTTPS
(no alcanza con `localhost`). Opciones:
- Un servidor chico con el `docker-compose.yml` de `../aviso-respuestas/` y un dominio con HTTPS.
- Para probar desde la PC: un túnel (por ejemplo Cloudflare Tunnel o ngrok) y la variable `WEBHOOK_URL`
  de n8n apuntando a esa dirección.

### 2. Crear la tabla de pedidos

En n8n: **Overview → Data tables → Create** con el nombre `pedidos_service` y estas columnas (todas texto):
`telefono`, `nombre`, `direccion`, `equipo`, `problema`, `horario`, `estado`.
Después, en el nodo *Guardar pedido*, revisá que las columnas aparezcan mapeadas.

### 3. Clave de Claude

1. Creá una cuenta en la Consola de Anthropic (<https://console.anthropic.com/>) y generá una API key.
2. Poné un **límite de gasto** mensual (por ejemplo USD 20) en la consola.
3. En n8n: **Credentials → Add → Anthropic API** y pegá la clave. **No la pegues en el chat ni en el repo.**

El nodo *Claude* usa `claude-opus-5-5` con pensamiento adaptativo y esfuerzo bajo (rápido y barato para chat).
Si querés bajar más el costo, en ese nodo podés elegir otro modelo, como `claude-haiku-5-5`. Conviene medirlo
con conversaciones reales antes.

### 4. WhatsApp (Meta)

1. En <https://developers.facebook.com/>: app de tipo *Empresa* + producto **WhatsApp**.
   Para probar sirve el **número de prueba** (solo les escribe a números verificados).
2. En n8n creá dos credenciales:
   - **WhatsApp API** (para responder): token de acceso + *Business Account ID*.
   - **WhatsApp OAuth API** (para el trigger): *Client ID* y *Client Secret* de la app de Meta.
3. En el nodo *Responder por WhatsApp* cambiá `TU_PHONE_NUMBER_ID` por el *Phone number ID*.
4. Activá el flujo: n8n registra el webhook en Meta.

> El cliente escribe primero, así que el bot contesta dentro de la ventana de 24 h y **no necesita plantillas**.
> Las primeras 1.000 respuestas del mes son gratis (ver la investigación en `saas/investigacion/`).

### 5. Aviso al dueño

En *Avisar al dueño (Telegram)* elegí la credencial de Telegram y cambiá `TU_CHAT_ID`
(se saca igual que en `../aviso-respuestas/README.md`).

### 6. Adaptarlo a cada empresa

En el nodo *Asistente (Claude)* → *System Message*, reemplazá `{{EMPRESA}}`, `{{RUBRO}}`, `{{ZONA}}` y
`{{TELEFONO_URGENCIAS}}`. El texto completo está en `prompt-sistema.md`.

## Límites y cuidados

- **No da precios ni confirma horarios fijos**, para no comprometer a la empresa. Eso lo hace una persona.
- **Audios y fotos:** el bot pide que lo escriban. Se puede sumar transcripción más adelante.
- **Si Claude escribe mal la línea del pedido**, el pedido no se guarda (el cliente no ve nada raro). Conviene
  revisar las ejecuciones de n8n los primeros días.
- **Solo responde a quien escribe.** No manda mensajes masivos (Ley 18.331).
- **Licencia de n8n:** para clientes, una instancia por cliente y sin que el cliente tenga que entrar a n8n.
  Ver `saas/investigacion/2026-12-chatbots-whatsapp.md`.
