# Agente vendedor autónomo — diseño

Hay dos agentes de ventas, con roles distintos:

| | `vendedor` (ya existe) | Asistente de ventas web (este diseño) |
|---|---|---|
| Dónde corre | Claude Code, en tu compu o en la nube | En la web del producto, 24/7 |
| Qué hace | Busca empresas y redacta mensajes | Atiende a quien **ya llegó** por su cuenta |
| ¿Envía mensajes? | **No.** Los aprobás y mandás vos | Sí, pero solo responde a quien le escribió |
| Costo | Tu plan de Claude | API de Claude, por uso |

El primero sale a buscar (con tu aprobación); el segundo "vende solo" lo que entra. Así respetamos la
Ley 18.331: nadie recibe un mensaje que no pidió, y el agente autónomo solo contesta.

## Qué hace el asistente web
1. Saluda y pregunta qué problema tiene el visitante (las preguntas de descubrimiento del kit de ventas).
2. Explica el producto con la **ficha de producto** (precios, funciones, objeciones), sin inventar nada.
3. Calcula el plan según la cantidad de choferes.
4. Si la empresa encaja, pide nombre, empresa y teléfono o email **con consentimiento explícito** y
   registra el lead.
5. Ofrece la demo o el piloto de 30 días y propone horarios.
6. Si no sabe algo o piden hablar con una persona, deriva a Federico.

Nunca: da descuentos que no están en la ficha, promete funciones que no existen, ni cobra.

## Herramientas (las define nuestro backend, en C#)
| Herramienta | Qué hace |
|---|---|
| `calcular_plan(choferes)` | Devuelve el plan y el precio según la ficha |
| `registrar_lead(nombre, empresa, contacto, segmento, notas, consintio)` | Guarda el lead; rechaza si `consintio` es falso |
| `proponer_horarios()` | Devuelve 3 horarios libres para la demo |
| `agendar_demo(lead_id, horario)` | Reserva y te avisa por email |
| `derivar_a_humano(lead_id, motivo)` | Te notifica y le dice al visitante que lo vas a contactar |

## Ficha de producto
Archivo `ficha-producto.md` con el contenido de `saas/ventas/kit-ventas.md`. Va en el prompt del sistema
(se cachea, así que cuesta poco repetirlo). Cambiar de producto = cambiar la ficha: el mismo agente sirve
para Entregas o para Órdenes de trabajo.

## Arquitectura propuesta
- **Messages API con el SDK oficial de C# y un loop de herramientas propio**, dentro de la misma API de
  ASP.NET Core de Entregas: endpoint `POST /api/ventas/chat`, conversación guardada en SQLite.
  - Por qué no Managed Agents (la opción por defecto de Anthropic para agentes, en beta): ese servicio
    hospeda el loop y un contenedor por sesión y cobra el tiempo de sesión además de los tokens. Este
    asistente solo necesita 5 herramientas que ya viven en nuestro backend, así que el loop propio es
    más barato y más simple. Si después queremos que investigue o trabaje con archivos, lo migramos.
- Modelo: `claude-opus-5-5` (USD 4 por millón de tokens de entrada y 20 de salida), con pensamiento
  adaptativo y esfuerzo `low`, que alcanza para charlar.
- Límites: máximo 30 mensajes por conversación y rate limit por IP, igual que el login.

## Costo estimado
Una conversación de 10 idas y vueltas con la ficha cacheada ronda los 30.000 tokens de entrada y 3.000
de salida: unos **USD 0,10 a 0,15** por conversación. Con 100 conversaciones al mes, menos de USD 15.
(Estimación: se confirma midiendo `usage` en las primeras conversaciones reales.)

## Qué necesitamos de vos
1. Una cuenta en la Claude Console (console.anthropic.com), separada de claude.ai, con un límite de gasto
   mensual (sugerido: USD 20).
2. En tu compu: `ant auth login` (o, si preferís, una API key en la variable `ANTHROPIC_API_KEY`).
   Nunca pegues la key en el chat ni la subas al repo.
3. Decidir el segmento a validar primero (A distribuidoras o B servicio técnico).

## Plan de construcción
1. `ficha-producto.md` y el prompt del sistema.
2. Endpoint `/api/ventas/chat` con las 5 herramientas y tests (con respuestas simuladas, sin gastar).
3. Widget de chat en la landing.
4. Probar con 20 conversaciones de ejemplo antes de publicarlo.
