# AvisoRespuestas (C# / .NET 8)

Programa que revisa tu Gmail cada minuto y, cuando alguien **responde a un mail que vos mandaste**
(un prospecto, un cliente), te avisa al celular por **Telegram** (gratis) o **WhatsApp** (API oficial de Meta).

Es la versión en C# del flujo de n8n de `../aviso-respuestas/`, con la misma regla:

> Se avisa solo si en esa conversación hay un mensaje enviado por vos.
> Así no te llegan newsletters ni alertas, y se detecta la respuesta aunque venga de otra casilla
> (por ejemplo, le escribiste a `info@empresa.uy` y te responde `juan@gmail.com`).

Ejemplo de aviso:

```
📩 Te respondió Juan Rodriguez <juan@ejemplo.uy>
Asunto: Re: Consulta sobre el registro del servicio técnico
"Hola Federico. Muchas gracias por tu propuesta..."
https://mail.google.com/mail/u/0/#all/<hilo>
```

## Estructura

```
src/AvisoRespuestas/
  ReglaRespuesta.cs        la regla "¿escribí yo primero?" (pura, con tests)
  Procesador.cs            una revisión: lista mails nuevos, aplica la regla, avisa
  EstadoProcesados.cs      recuerda qué mails ya revisó (no avisa dos veces, ni tras reiniciar)
  Worker.cs                repite la revisión cada N segundos; si algo falla, reintenta
  Gmail/GmailLector.cs     Gmail con permiso de SOLO LECTURA (gmail.readonly)
  Notificadores/           Telegram, WhatsApp (Meta) y Consola (si no configuraste ninguno)
tests/AvisoRespuestas.Tests/   14 tests (xUnit)
```

Detalles:
- **La primera vez no avisa lo viejo**: marca como visto lo que ya está en la bandeja y avisa solo lo que llega después.
- **Si falla el envío** (sin internet, Telegram caído), ese mail no se marca y se reintenta en la próxima vuelta.
- **Permisos mínimos**: solo lectura de Gmail; no puede mandar ni borrar mails.

## Correr los tests

```bash
cd automatizaciones/AvisoRespuestas
dotnet test
```

## Puesta en marcha

### 1. Credenciales de Google (una sola vez, con tu cuenta)

1. <https://console.cloud.google.com/> → creá un proyecto (por ejemplo "AvisoRespuestas").
2. **APIs y servicios → Biblioteca → Gmail API → Habilitar.**
3. **Pantalla de consentimiento de OAuth**: tipo *Externo*; en *Usuarios de prueba* agregá tu Gmail.
4. **Credenciales → Crear credenciales → ID de cliente de OAuth → App de escritorio.**
5. Descargá el JSON y guardalo **fuera del repo**, por ejemplo `C:\Users\<vos>\secretos\google-aviso.json`.

### 2. Bot de Telegram (gratis)

1. En Telegram, a **@BotFather**: `/newbot` → te da el **token**.
2. Mandale un "hola" a tu bot.
3. Abrí `https://api.telegram.org/bot<TOKEN>/getUpdates` en el navegador y copiá el número de `"chat":{"id": ...}`.

### 3. Cargar la configuración (user-secrets, nunca en el repo)

```bash
cd automatizaciones/AvisoRespuestas/src/AvisoRespuestas
```

```bash
dotnet user-secrets set "Gmail:CredencialesPath" "C:\Users\<vos>\secretos\google-aviso.json"
```

```bash
dotnet user-secrets set "Telegram:BotToken" "<token de BotFather>"
```

```bash
dotnet user-secrets set "Telegram:ChatId" "<tu chat id>"
```

> Los *user-secrets* se guardan en tu perfil de usuario, fuera de la carpeta del proyecto.
> No pegues estos valores en el chat ni en `appsettings.json`.

### 4. Correrlo

```bash
dotnet run
```

La primera vez se abre el navegador para que inicies sesión en Google y aceptes el permiso de **solo lectura**.
El token queda guardado en `%APPDATA%\AvisoRespuestas\token` y no lo vuelve a pedir.
En el log tenés que ver `Avisos por: Telegram`.

**Probarlo:** desde otra cuenta mandate un mail, respondelo desde tu Gmail y después contestá desde la otra
cuenta. En 1 o 2 minutos te llega el aviso.

> Mientras la app de Google esté en modo "prueba", el inicio de sesión puede vencer a los 7 días.
> Si en el log aparece un error de token (`invalid_grant`), borrá la carpeta `token` y volvé a correrlo.

### 5. Dejarlo como servicio de Windows (opcional)

Publicalo y registralo como servicio (en una consola **como administrador**):

```powershell
dotnet publish src/AvisoRespuestas -c Release -o C:\Servicios\AvisoRespuestas
```

```powershell
sc.exe create AvisoRespuestas binPath= "C:\Servicios\AvisoRespuestas\AvisoRespuestas.exe" start= auto
```

```powershell
sc.exe start AvisoRespuestas
```

Ojo: como servicio **no lee los user-secrets** (son solo para desarrollo). Cargá la configuración como
variables de entorno del sistema, con doble guion bajo en lugar de `:`, por ejemplo
`Telegram__BotToken`, `Telegram__ChatId`, `Gmail__CredencialesPath`. Además, el servicio no puede abrir el
navegador: corré primero `dotnet run` una vez para iniciar sesión, y si el servicio corre con otro usuario,
configurá `Gmail__CarpetaToken` apuntando a la carpeta del token que ya se creó.

## WhatsApp (cuando quieras)

Se activa solo si cargás estos tres valores. Puede funcionar junto con Telegram.

```bash
dotnet user-secrets set "WhatsApp:Token" "<token permanente de Meta>"
```

```bash
dotnet user-secrets set "WhatsApp:PhoneNumberId" "<Phone number ID>"
```

```bash
dotnet user-secrets set "WhatsApp:Destino" "598XXXXXXXX"
```

Antes, en Meta:
1. <https://developers.facebook.com/> → app de tipo *Empresa* → producto **WhatsApp**. El **número de prueba**
   sirve para avisarte a vos: agregá y verificá tu celular como destinatario.
2. **Plantilla** `aviso_mail`, categoría **Utilidad**, idioma **Español** (`es`), cuerpo:
   `Tenés un mail nuevo de {{1}}. Asunto: {{2}}`. Esperá la aprobación.
3. Generá un **token permanente** (usuario del sistema). El temporal vence en 24 h.

**Costo:** Meta cobra cada aviso como mensaje de utilidad, unos USD 0,011 en Uruguay (valor de referencia
de 2026, confirmalo en la página de precios de Meta). Con 30 respuestas por mes son unos USD 0,35.
Telegram es gratis.

## Configuración disponible (`appsettings.json`)

| Clave | Por defecto | Para qué |
|---|---|---|
| `Aviso:IntervaloSegundos` | 60 | Cada cuánto revisa Gmail (mínimo 15). |
| `Aviso:Consulta` | `in:inbox -from:me newer_than:2d` | Qué mails revisa (sintaxis de búsqueda de Gmail). |
| `Aviso:ArchivoEstado` | `%APPDATA%\AvisoRespuestas\procesados.json` | Dónde recuerda los mails ya vistos. |
| `Gmail:CarpetaToken` | `%APPDATA%\AvisoRespuestas\token` | Dónde guarda el inicio de sesión de Google. |
| `WhatsApp:Plantilla` / `WhatsApp:Idioma` | `aviso_mail` / `es` | Nombre e idioma de la plantilla aprobada. |

## Límites

- Solo avisa **respuestas**. Si alguien te escribe un mail nuevo (no como respuesta), no avisa.
- La app tiene que estar corriendo (PC prendida o un servidor).
