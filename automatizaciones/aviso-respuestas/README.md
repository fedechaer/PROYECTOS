# Aviso: "me respondieron un mail"

Flujo de n8n que revisa tu Gmail cada minuto y, cuando alguien **responde a un mail que vos mandaste**
(un prospecto, un cliente), te avisa al celular. Las newsletters, las alertas de LinkedIn y las promociones
no generan aviso, porque en esa conversación no escribiste vos primero.

```
Nuevo mail en Gmail → Traer la conversación → ¿Es respuesta a un mail mío? → Sí → Avisar por Telegram
                                                                                  → Avisar por WhatsApp (Meta, desactivado hasta configurarlo)
```

Ejemplo de aviso:

```
📩 Te respondió Juan Rodriguez <juan@ejemplo.uy>
Asunto: Re: Consulta sobre el registro del servicio técnico
"Hola Federico. Muchas gracias por tu propuesta..."
https://mail.google.com/mail/u/0/#all/<hilo>
```

Si rebota un mail tuyo, también te avisa (`⚠️ Rebotó un mail tuyo`).

## Archivos

| Archivo | Para qué |
|---|---|
| `flujo-aviso-respuestas.json` | El flujo, listo para importar en n8n. |
| `docker-compose.yml` | Levanta n8n en tu PC o en un servidor. |
| `logica.js` | La regla "¿yo escribí primero?" (es el mismo código del nodo Code). |
| `probar-logica.js` | Prueba de la regla sin n8n: `node probar-logica.js`. |

> **Ninguna clave va en este repo.** Los tokens de Google, Telegram y Meta se cargan solo dentro de n8n
> (que los guarda cifrados). No los pegues en el chat ni en archivos.

---

## Paso 1: Levantar n8n

**Con Docker (recomendado):**

```bash
cd automatizaciones/aviso-respuestas
docker compose up -d
```

**Sin Docker:** n8n 2.x pide **Node.js 24 o más nuevo**:

```bash
npx n8n
```

Abrí <http://localhost:5678> y creá tu usuario de n8n (queda en tu PC).

> Mientras corra en tu PC, avisa solo si la PC está prendida. Cuando funcione, el mismo `docker-compose.yml`
> se puede subir a un servidor chico (unos USD 5 por mes) para que ande 24/7.

## Paso 2: Conectar Gmail (credenciales de Google)

Se hace una sola vez y con **tu** cuenta de Google:

1. Entrá a <https://console.cloud.google.com/> y creá un proyecto (por ejemplo "n8n personal").
2. **APIs y servicios → Biblioteca →** buscá **Gmail API** → *Habilitar*.
3. **Pantalla de consentimiento de OAuth:** tipo *Externo*, completá nombre y tu mail. En *Usuarios de prueba*
   agregá tu propia cuenta de Gmail.
4. **Credenciales → Crear credenciales → ID de cliente de OAuth → Aplicación web.**
   En *URI de redireccionamiento autorizados* poné exactamente:
   `http://localhost:5678/rest/oauth2-credential/callback`
5. Copiá el **ID de cliente** y el **secreto**.
6. En n8n: **Credentials → Add → Gmail OAuth2 API**, pegá el ID y el secreto, y tocá **Sign in with Google**.

> Como la app queda "en prueba", Google puede pedir que vuelvas a iniciar sesión cada tanto (unos 7 días).
> Si deja de avisar, revisá primero esa credencial.

## Paso 3: Conectar Telegram (para probar rápido y gratis)

1. En Telegram, hablale a **@BotFather** → `/newbot` → elegí nombre → te da un **token**.
2. Mandale cualquier mensaje a tu bot nuevo (por ejemplo "hola").
3. Para saber tu *chat id*, abrí en el navegador
   `https://api.telegram.org/bot<TU_TOKEN>/getUpdates` y buscá `"chat":{"id": 123456789`.
4. En n8n: **Credentials → Add → Telegram API** y pegá el token.

## Paso 4: Importar y probar el flujo

1. En n8n: **Workflows → Import from File** → `flujo-aviso-respuestas.json`.
2. Abrí cada nodo y elegí la credencial:
   - *Nuevo mail en Gmail* y *Traer la conversación* → tu credencial de Gmail.
   - *Avisar por Telegram* → tu credencial de Telegram, y cambiá `TU_CHAT_ID` por tu número de chat.
3. **Probarlo:** desde otra cuenta (por ejemplo una de trabajo), mandate un mail, respondelo desde tu Gmail y
   después contestá desde la otra cuenta. En 1 o 2 minutos te tiene que llegar el aviso.
   También podés usar *Fetch Test Event* en el primer nodo y *Execute workflow* para ver cada paso.
4. Si anda, **activá** el flujo (interruptor *Active* / *Publish* arriba a la derecha).

## Paso 5 (después): Pasar el aviso a WhatsApp

El nodo **Avisar por WhatsApp (Meta)** ya está armado pero desactivado. Usa la API oficial de WhatsApp de Meta:

1. Entrá a <https://developers.facebook.com/> → *Crear app* → tipo *Empresa* → agregá el producto **WhatsApp**.
2. Meta te da un **número de prueba gratis** y un **Phone number ID**. En *Para* agregá y verificá **tu celular**
   (el número de prueba solo puede escribirle a números verificados, que es justo lo que precisás).
3. En **WhatsApp Manager → Plantillas**, creá una plantilla:
   - Nombre: `aviso_mail` · Categoría: **Utilidad** · Idioma: **Español** (`es`)
   - Cuerpo: `Tenés un mail nuevo de {{1}}. Asunto: {{2}}`
   - Esperá a que la aprueben.
4. Generá un **token permanente** (usuario del sistema en *Configuración del negocio*). El token temporal vence en 24 h.
5. En n8n: **Credentials → Add → Header Auth**: nombre `Authorization`, valor `Bearer <TU_TOKEN>`.
6. En el nodo de WhatsApp: elegí esa credencial, cambiá `TU_PHONE_NUMBER_ID` en la URL y `598TUCELULAR`
   por tu número (por ejemplo `59899123456`, sin `+` ni espacios), y **activá el nodo**.
   Si querés solo WhatsApp, desactivá el de Telegram.

> Meta pide la plantilla porque el aviso es un mensaje que inicia la empresa. Los mensajes de utilidad
> tienen un costo por mensaje (centavos de dólar); revisá la tarifa vigente en la página de precios de Meta.
> Si cambia el idioma de la plantilla (`es`, `es_AR`, etc.), ajustalo también en el nodo.

---

## Límites conocidos

- Avisa solo si el mail llega **en una conversación donde escribiste vos**. Si un prospecto te escribe un
  mail nuevo (no como respuesta), no avisa. Se puede sumar una lista de remitentes (por ejemplo `prospectos.csv`).
- Revisa cada minuto los mails de la bandeja de entrada que no mandaste vos (`in:inbox -from:me`).
- Si la credencial de Google vence, el flujo falla en silencio. En n8n podés configurar un *Error Workflow*
  que también te avise.

## Ideas para la versión 2

- Resumen del mail con IA ("Juan pregunta por precios, quiere una llamada").
- Marcar en `prospectos.csv` que la empresa respondió.
- Reutilizar el flujo como demo para vender bots de WhatsApp a clientes.
