# Kit de ventas — Entregas (y su variante Órdenes de trabajo)

Lo usan Federico y el agente `vendedor`. Se actualiza después de cada conversación con un cliente.

## A quién le vendemos
- **Segmento A:** distribuidoras y comercios con reparto propio (2 a 15 vehículos) en Montevideo y Canelones.
- **Segmento B:** empresas de servicio técnico en la calle (fumigación, aire acondicionado, ascensores, alarmas).
- Quién decide: el dueño o el encargado de logística. Quién lo sufre: el que arma el reparto y atiende los reclamos.

## El problema, en sus palabras
- "No sé si el chofer pasó por lo del cliente hasta que el cliente me llama."
- "El remito firmado vuelve en papel, se pierde, y cuando hay un reclamo no tengo con qué probarlo."
- "Armo el reparto en un WhatsApp y a la tarde no sé qué quedó pendiente."

## Segmento B (el que validamos primero, desde dic-2026)
Servicio técnico en la calle: control de plagas, aire acondicionado, ascensores y alarmas.
- **Propuesta:** "Cada visita queda registrada con firma, fotos y hora, y el cliente recibe la constancia
  al momento."
- **Ganchos por rubro** (sacados de fuentes públicas, ver `prospectos.csv`):
  - Plagas: habilitaciones del MSP y las intendencias, constancia de servicio para el cliente.
  - Aire: garantía de las reparaciones y contratos de mantenimiento con empresas.
  - Ascensores: mantenimiento periódico obligatorio e informe anual a la Intendencia por cada ascensor.
  - Alarmas: instalaciones y services con firma del cliente.
  - Generadores y limpieza de tanques (tanda 3): mantenimiento preventivo mensual e historial por equipo; constancia por edificio.
  - Extintores (agregado en la tanda 2): retiro, recarga y devolución de equipos, e inspecciones con documentación para Bomberos.
- **Lo que ya muestra la demo:** lista de visitas del técnico, cierre con firma, fotos y GPS sin señal,
  y comprobante por WhatsApp. En la demo, "entrega" se dice "visita".
- **Lo que falta para B** (se programa si las charlas lo confirman): lista de tareas por tipo de servicio,
  historial por equipo o por ascensor, y visitas que se repiten todos los meses.

## Propuesta de valor (una línea)
**Sabés qué se entregó, a qué hora y con firma, sin llamar a nadie.**

- Para el dueño: el tablero del día y el comprobante con firma, foto y GPS de cada entrega.
- Para el chofer o técnico: una lista en el celular, funciona sin señal.
- Para el cliente final: un link de comprobante por WhatsApp.
- Complementa al e-Remito de DGI: el e-Remito prueba que la mercadería salió; esto prueba que llegó.

## Precios (a validar, en dólares + IVA, cobro mensual por transferencia)
| Plan | Incluye | Precio |
|---|---|---|
| Piloto | 30 días, hasta 3 choferes, todo incluido | Gratis |
| Básico | hasta 5 choferes | USD 40 / mes |
| Flota | hasta 15 choferes | USD 90 / mes |

Sin pagos en la web: factura electrónica y transferencia. Si no paga, la cuenta se suspende (los datos se conservan 90 días).

## Preguntas de descubrimiento
1. ¿Cuántas entregas o visitas hacen por día y con cuántos vehículos?
2. ¿Cómo se enteran hoy de que algo se entregó o quedó pendiente?
3. ¿Qué pasó la última vez que un cliente reclamó una entrega? ¿Cuánto tiempo les llevó resolverlo?
4. ¿Qué usan hoy? (papel, WhatsApp, planilla, otro sistema)
5. Si esto funcionara, ¿quién más en la empresa tendría que estar de acuerdo?

## Objeciones y respuestas
- **"Los choferes no van a usar una app."** La pantalla tiene un botón por entrega y firma con el dedo. En el piloto lo probamos con uno solo.
- **"Ya tenemos WhatsApp."** Seguilo usando para hablar; esto te deja el registro ordenado y el comprobante, que en WhatsApp se pierden.
- **"Es caro."** ¿Cuánto te cuesta un reclamo que no podés probar, o una hora por día llamando choferes?
- **"¿Y si dejás de existir?"** Tus datos se exportan a Excel cuando quieras.
- **"¿Mis datos están seguros?"** Cada empresa ve solo lo suyo; los datos personales se manejan según la Ley 18.331.

## Demo (10 minutos)
1. Tablero de hoy con entregas a medio hacer (datos de ejemplo).
2. Cargar una entrega e importar una planilla.
3. En el celular: cerrar una entrega con firma y foto, sin señal.
4. Abrir el comprobante público como lo vería el cliente.
5. Cerrar con: "¿Lo probamos 30 días con uno de tus choferes?"

## Plantilla de primer contacto (personalizar siempre)
> Hola, ¿cómo andan? Soy Federico, desarrollador de Montevideo. Vi que hacen reparto en [zona] y estoy
> armando una herramienta para que el dueño sepa qué se entregó y con firma, sin llamar al chofer.
> ¿Cómo lo resuelven hoy? Si no les interesa, me avisan y no insisto. ¡Gracias!

## Competencia detectada en las respuestas (dic 2026)

| Empresa | Qué usan | Lectura |
|---|---|---|
| Ambiental (plagas) | **IGEO ERP** | Hay un ERP del rubro plagas en uso: averiguar precio y qué le falta antes de seguir con plagas. |
| Voltia (solar) | Herramienta propia | Empresas con perfil técnico/ingeniería tienden a armar lo suyo. |
| Service de Calefones / calefon.uy | Backend propio (el dueño es desarrollador) | No compra la app; posible socio o piloto del bot de WhatsApp. |
| Grupo Gamma (alarmas) | — (no interesados) | Empresa grande con sistemas propios: no es el cliente ideal. |

Patrón: las que responden "ya lo tenemos" son las más organizadas. El cliente ideal es la que todavía
trabaja con papel, WhatsApp y planillas: preguntar eso primero en los seguimientos.

## Filtro de emails antes de armar borradores (desde la tanda 6)

En la tanda 6 rebotaron 2 de 11 (info@electricistas.com.uy y contacto@sanitariayaamontevideo.com.uy).
Antes de crear un borrador, cada email pasa estos filtros:

1. **Fuente:** solo emails visibles en la página de contacto del sitio propio de la empresa.
   No sirven: datos ocultos del sitio, directorios viejos, listados de terceros ni páginas espejo.
   Si el email solo aparece en un directorio, se anota como "dudoso" y se avisa a Federico.
2. **Dominio:** `python3 saas/ventas/verificar_emails.py <emails>`. Si da NO_EXISTE o SIN_MX, no se arma el
   borrador: se busca el WhatsApp comercial y va a `whatsapp-links.md`.
3. **Sin email publicado:** la empresa va directo a WhatsApp (nunca a un cel personal de un empleado).
4. **Después de enviar:** se buscan rebotes (`from:mailer-daemon newer_than:1d`). Los "Address not found" pasan a
   estado `email_invalido` en la planilla y se contactan por otro canal (otro email publicado o WhatsApp) si lo hay.
