# Investigación: bots de WhatsApp para pymes en Uruguay (21/12/2026)

Disparador: Juan (Service de Calefones / calefon.uy) respondió el primer mail y recomendó ir por
"chatbots por suscripción + mejoras mensuales". Esta investigación lo compara con lo que ya estamos haciendo.

## Resumen

- **Hay demanda y hay precio**, pero **hay mucha competencia**: plataformas con plan mensual desde USD 15
  hasta USD 150, y servicios a medida en Uruguay desde USD 300 por mes más la implementación.
- **El bot genérico ("tu WhatsApp con IA") no conviene**: compite por precio con herramientas que ya existen.
- **Lo que sí conviene es un bot vertical para servicio técnico** que tome el pedido y lo convierta en
  visita, conectado a la app de órdenes de trabajo. Es el mismo cliente (las 55 empresas contactadas)
  y le suma una puerta de entrada fácil de vender.
- **Prueba barata:** ya está armado el flujo de n8n (`automatizaciones/bot-pedidos-whatsapp/`).
  Juan / calefon.uy sería el piloto ideal.

## Qué hay en el mercado (precios de lista, a verificar)

| Opción | Precio | Comentario |
|---|---|---|
| ManyChat | desde ~USD 15/mes; avanzados USD 50–200 | Genérico, lo arma el propio negocio. |
| WhatBoti (apunta a pymes uruguayas) | USD 59 / 99 / 149 por mes (2.500 a 7.500 mensajes) | Prueba de 7 días. |
| AnswerForMe | packs desde USD 10 o planes desde USD 29/mes (sus páginas no coinciden) | Pago por uso. |
| Enia (LatAm, clientes en Uruguay) | desde ~USD 90/mes | Integración con ERP / e-commerce. |
| Pronet (Uruguay) | a medida desde USD 300 + IVA por mes, implementación aparte | Servicio llave en mano. |
| Agencias con n8n (España / LatAm) | setup de EUR 890 a 5.000 + EUR 99/mes; o planes de USD 59 a 299/mes | Referencia, no hay agencias de Montevideo en los resultados. |
| Desarrollo a medida (nota local) | bot básico desde USD 500; con IA e integraciones desde USD 1.250 | Pago único. |

## Costos de WhatsApp (API oficial de Meta)

Uruguay entra en "Resto de América Latina". Valores publicados por agregadores desde el 1/10/2026
(**no encontré la tabla oficial de Meta en la búsqueda: confirmar antes de presupuestar**):

| Tipo de mensaje | Precio aproximado por mensaje entregado |
|---|---|
| Marketing | USD 0,074 |
| Utilidad (avisos, confirmaciones) | USD 0,0113 |
| Servicio (respuestas del bot) | **1.000 gratis por número por mes**, después USD 0,0113 |
| Mensajes que manda el cliente | gratis |

Para un negocio que recibe 200–500 consultas por mes, el costo de Meta es bajo o nulo. Lo caro es la IA
(Claude) y el tiempo de implementación y soporte.

## Licencia de n8n (importante para venderlo)

- **Permitido:** armar, correr y mantener flujos para clientes y cobrar por desarrollo y soporte.
- **Zona gris:** una sola instancia de n8n para varios clientes. La FAQ oficial lo permite **si los clientes
  no entran a n8n**; algunas fuentes son más estrictas.
- **Requiere licencia comercial:** darle acceso a n8n al cliente o venderlo con tu marca (white label).
- **Recomendación:** una instancia de n8n **por cliente, en su propio servidor o cuenta**, o pedirle
  aclaración por escrito a n8n antes de compartir instancia.

## Ranking (mismos criterios que la investigación del 10/12)

| Idea | Dolor | Pago | Ventaja | Competencia | Velocidad | Venta 1 persona | **Total /30** |
|---|---|---|---|---|---|---|---|
| A. Entregas | 5 | 4 | 5 | 3 | 5 | 4 | **26** |
| B. Órdenes de trabajo | 4 | 4 | 4 | 4 | 5 | 4 | **25** |
| **H. Bot de pedidos para servicio técnico + órdenes de trabajo** | 5 | 4 | 4 | 3 | 4 | 4 | **24** (supuesto) |
| I. Bot de WhatsApp genérico para pymes | 4 | 3 | 2 | 1 | 4 | 3 | 17 |

Puntajes razonados, no medidos. El "dolor" de H es más alto que el de B porque el dueño lo siente todos
los días (contestar WhatsApp), pero la ventaja baja porque el bot en sí es fácil de copiar: lo que lo
hace difícil de copiar es que esté conectado a las órdenes de trabajo.

## Propuesta comercial (borrador)

- **Bot + órdenes de trabajo:** instalación USD 150–300 (única) + USD 40–90 por mes según volumen,
  dentro del rango del mercado y por debajo de Pronet.
- **Piloto gratis de 30 días** igual que Entregas; los costos de IA y Meta del piloto los absorbemos (son bajos).
- Cobro manual con factura, como el resto (sin pagos online).

## Riesgos

- **Costo de la IA por conversación**: con Claude Opus 5.5 y esfuerzo bajo, una charla de 8–10 mensajes debería
  costar centavos de dólar, pero **hay que medirlo en el piloto** antes de fijar precio.
- **Trámite de Meta**: verificar la empresa, el número y las plantillas puede llevar días. El número que se usa
  con la API deja de funcionar en la app común de WhatsApp.
- **Responsabilidad**: el bot no da precios ni confirma horarios fijos, para no comprometer a la empresa.
- **Privacidad (Ley 18.331)**: el bot solo responde a quien escribe primero y pide los datos para coordinar
  el service. Nada de mensajes masivos.

## Próximos pasos

1. Ofrecerle a Juan el piloto del bot (ya está en el mail que le mandamos: "un bot que tome los pedidos de
   service por WhatsApp y los cargue en tu backend").
2. En los seguimientos del 28/12, preguntar cuánto tiempo les lleva contestar WhatsApp: mide el dolor.
3. Si 2 o más empresas muestran interés, conectar el bot con la API de Entregas / órdenes de trabajo.

## Fuentes

- [WhatBoti](https://whatboti.com/) · [Pronet: Chatbot de WhatsApp con IA](https://pronet.uy/categoria-producto/serviciospronet-uruguay/chatbot-whatsapp-ia/) · [Enia](https://enia.io/chatbot-empresas/)
- [AnswerForMe Uruguay](https://answerforme.io/es/soluciones/uruguay) · [Guía WhatsApp Business Uruguay 2026](https://answerforme.io/es/blog/whatsapp-business-empresas-uruguay-guia-2026)
- [La Onda Digital: herramientas de IA en Uruguay](https://www.laondadigital.uy/top-herramientas-de-ia-para-empresas-en-uruguay-precios-ventajas-y-casos-reales/) · [La Onda Digital: crear un chatbot en Uruguay](https://www.laondadigital.uy/como-crear-un-chatbot-con-inteligencia-artificial-para-whatsapp-en-uruguay/)
- Precios de Meta: [Plivo Uruguay](https://www.plivo.com/whatsapp/pricing/uy/) · [whautomate](https://whautomate.com/whatsapp-pricing-updates) · [usewhapi](https://usewhapi.com/whatsapp-api-pricing/) · [página oficial de Meta](https://whatsappbusiness.com/products/platform-pricing/)
- Licencia de n8n: [FAQ oficial](https://docs.n8n.io/n8n-community-license/community-license/license-faq) · [Comunidad n8n](https://community.n8n.io/t/can-i-use-n8n-cloud-to-manage-workflows-for-multiple-consulting-clients/236130) · [Nordflux](https://nordflux.de/en/guides/the-n8n-sustainable-use-license-explained)
- Agencias: [Grupo Oro](https://grupooro.es/cuanto-cuesta-un-chatbot-de-whatsapp/) · [Lion CRM](https://lioncrm.site/es/agencia-de-automatizacion/) · [Plazbot](https://plazbot.com/blog/n8n-whatsapp-vs-plataforma-todo-en-uno)
