# ¿Es viable armar SaaS B2B? — Análisis

> Borrador para decidir. Las cifras de mercado y precios de competidores son **estimaciones a verificar**
> (entrevistas + webs de cada competidor) antes de invertir más de un par de fines de semana.

## TL;DR

**Sí, es viable, pero como negocio de nicho y no como "startup unicornio".** Uruguay es chico, así que un SaaS
B2B acá funciona si:

1. resuelve un dolor **concreto y caro** (plata o tiempo que se pierde todas las semanas),
2. en un **vertical que conocés mejor que el resto** (logística/transporte, datos),
3. con un ticket mensual que justifique el soporte (≥ USD 30–50/mes por cliente),
4. y con canal de venta que ya tengas (tus contactos + la forma en que ya vendés webs: demo primero).

Mi recomendación: **apostar a "Entregas" — remito digital con firma y foto para distribuidoras y transportistas
chicos** (demo en [`entregas/`](entregas/)), y en paralelo pasar las webs de barrio a **abono mensual** para tener
ingreso recurrente desde ya.

Meta realista a 12 meses: **20–40 clientes pagos ≈ USD 1.000–2.000/mes de MRR**. No reemplaza un sueldo el
primer año, pero es un activo que crece y se vende.

---

## ⚠️ Antes que nada: conflicto de interés

Trabajás en la empresa de transporte más grande del país. Si el SaaS es de logística:

- **Revisá tu contrato**: cláusulas de no competencia, propiedad intelectual de lo que desarrolles y
  confidencialidad.
- **Nada de código, datos, clientes ni procesos internos** de la empresa. Todo se construye desde cero, en
  horario y equipos propios.
- Apuntar a un **segmento que tu empresa no atiende** (distribuidoras chicas que reparten con flota propia,
  fleteros de 1–10 vehículos) reduce el roce. Incluso puede terminar siendo un aliado/cliente.

Si esto no se puede resolver bien, la opción B (abajo) no tiene ese problema.

---

## Las 4 ideas evaluadas

Puntaje 1–5 (5 = mejor). "Ventaja" = cuánto te favorece tu experiencia.

| Idea | Dolor | Ticket | Ventaja tuya | Competencia (5 = poca) | Velocidad para validar | **Total** |
|---|---|---|---|---|---|---|
| **A. Entregas: remito digital + prueba de entrega** | 5 | 4 | 5 | 3 | 4 | **21** |
| **B. Web + panel de pedidos con abono mensual** (barrio) | 3 | 2 | 4 | 2 | 5 | **16** |
| **C. Tablero de datos para pymes** (BI enlatado) | 4 | 4 | 5 | 3 | 2 | **18** |
| **D. Agenda de turnos + recordatorios** (pelu/barber/vet) | 3 | 2 | 2 | 1 | 4 | **12** |

### A. Entregas — remito digital con firma, foto y GPS ⭐

**Para quién:** distribuidoras (bebidas, panificados, limpieza, ferretería mayorista, farmacéutica chica) y
fleteros que hacen reparto propio con 2–30 vehículos.

**Dolor:** el remito en papel se pierde, vuelve firmado días después (o no vuelve), hay reclamos de "no me
llegó" o "llegó incompleto" sin prueba, y el dueño no sabe en qué anda cada camioneta sin llamar.

**Qué hace (MVP):**
- Panel web: cargar el reparto del día (manual o importando Excel), asignar chofer/vehículo.
- App del chofer (web móvil, sin instalar): lista de paradas, botón "entregado / parcial / rechazado",
  **firma en pantalla + foto + ubicación y hora**.
- Comprobante PDF/enlace que se manda al cliente por WhatsApp.
- Tablero: entregas del día, rechazos y motivos, tiempos por chofer.

**Después del MVP:** vencimientos de flota (libreta, SOA, habilitaciones, service, cubiertas), optimización de
rutas, integración con el proveedor de e-Factura del cliente (CFE e-Remito), cobranza en ruta.

**Competencia a verificar:** soluciones regionales de última milla (DispatchTrack/Beetrack, SimpliRoute y
similares) — potentes pero pensadas para cuentas grandes y con precio acorde. El hueco está en la pyme
uruguaya que hoy usa papel + WhatsApp + Excel.

**Precio tentativo:** USD 9–12 por vehículo/mes, mínimo USD 39/mes. Una distribuidora con 5 camionetas = ~USD 50/mes.

**Por qué es la mejor:** el dolor tiene costo directo (mercadería en reclamo), el comprador es el dueño (decide
rápido), y vos entendés el dominio. Además el MVP es chico: es CRUD + una pantalla de firma.

### B. Webs de barrio → abono mensual

Ya tenés el canal (Malvín) y el producto a medias (carrito → WhatsApp en la rotisería, reservas en La Fábrica).
Pasar de "te cobro la web una vez" a "USD 10–20/mes con hosting, dominio, cambios de carta y panel para editar
precios" es SaaS liviano.

- ✅ Validación inmediata con clientes que ya tenés.
- ❌ Ticket bajo, mucha rotación (los comercios abren y cierran), mucho soporte por WhatsApp.
- 👉 **No es "el" SaaS, es la caja chica**: hacelo igual, cuesta poco.

### C. Tablero de datos para pymes

Tu fuerte (Power BI, Report Builder, SQL). Conectar la facturación electrónica / sistema de gestión de la pyme
y darle un tablero de ventas, cobranzas y stock.

- ✅ Ticket alto (USD 50–150/mes), sos realmente bueno en esto.
- ❌ Cada pyme usa un sistema distinto → cada alta es un proyecto de integración. Arranca como
  **consultoría con abono**, no como SaaS puro.
- 👉 Buen complemento de A: el tablero de entregas es exactamente esto, pero con datos que ya son tuyos.

### D. Agenda de turnos

Mercado saturado con jugadores regionales y globales con plan gratis. No compite bien. Descartada salvo como
módulo de B.

---

## Números (opción A)

### Costos mensuales estimados (MVP, primeros 50 clientes)

| Concepto | USD/mes |
|---|---|
| Hosting app + base de datos (plan chico de nube) | 15–40 |
| Almacenamiento de fotos/firmas | 1–5 |
| Dominio + correo | 2–5 |
| WhatsApp Business API (si se automatiza el envío; al inicio, enlace `wa.me` = gratis) | 0–30 |
| Contador / impuestos de la unipersonal o SAS | 50–100 |
| **Total** | **~70–180** |

**Punto de equilibrio:** 3–5 clientes. El costo real es **tu tiempo**.

### Escenario a 12 meses

| | Pesimista | Base | Optimista |
|---|---|---|---|
| Clientes pagos | 8 | 25 | 50 |
| Ticket promedio | USD 40 | USD 50 | USD 60 |
| **MRR** | **USD 320** | **USD 1.250** | **USD 3.000** |

Churn B2B logístico suele ser bajo una vez que el chofer se acostumbra: eso es lo que hace valioso al negocio.

---

## Stack recomendado (aprovechando C#)

- **Backend:** ASP.NET Core (Minimal API) + EF Core, **multi-tenant** por `TenantId` en cada tabla.
- **Base:** PostgreSQL (barata y estándar en la nube). Informix no tiene sentido acá.
- **Panel web:** Blazor (todo en C#) o HTML + JS simple como las demos actuales.
- **App del chofer:** PWA (web instalable, funciona sin señal y sincroniza después). Nada de tiendas de apps
  al principio.
- **Fotos/firmas:** almacenamiento de objetos (S3 o compatible).
- **Reportes:** Power BI embebido más adelante; al inicio, tablero propio simple.
- **Cobro:** manual, sin pagos online en la web: transferencia o depósito mensual + factura electrónica propia. En el sistema solo se marca si la empresa está al día (activa o suspendida).

## Lo legal / administrativo (Uruguay)

- Figura para facturar: unipersonal o SAS (consultar con contador cuál conviene por IVA/IRPF/BPS).
- **Ley 18.331 de protección de datos**: vas a guardar nombres, firmas, ubicación → registrar las bases ante la
  URCDP, tener términos de uso y política de privacidad.
- Contrato de servicio simple: disponibilidad, respaldo de datos, qué pasa si el cliente se va (exportación).

---

## Plan de 90 días

**Semanas 1–2 — Validar antes de programar**
- [ ] Resolver el tema contrato/no competencia.
- [ ] Mostrar la demo de [`entregas/`](entregas/) a **10 distribuidoras o fleteros**. Preguntas clave:
  ¿cómo controlan hoy las entregas?, ¿cuántos reclamos por mes?, ¿cuánto les cuesta uno?, ¿pagarían USD 50/mes?
- [ ] Criterio de "sigo": **3 de 10 dicen que pagarían** y al menos 1 acepta piloto.

**Semanas 3–8 — MVP real**
- [ ] Backend C# multi-tenant, login, carga de repartos, PWA del chofer con firma/foto offline.
- [ ] Piloto gratis 30 días con 1–2 clientes.

**Semanas 9–12 — Primeros cobros**
- [ ] Pasar pilotos a pago. Pedir 2 referidos a cada uno.
- [ ] Página de venta + precios en este repo (GitHub Pages).

**En paralelo (opción B):** ofrecer abono mensual a los comercios de Malvín que ya tienen web.

---

## Riesgos principales

| Riesgo | Mitigación |
|---|---|
| Conflicto con tu empleo actual | Revisar contrato, segmento distinto, todo desde cero |
| Choferes que no usan la app | Pantalla de 2 toques, funciona sin señal, letra grande |
| "Lo hacemos con WhatsApp" | Mostrar el costo de un reclamo sin prueba; el comprobante va igual por WhatsApp |
| Poco tiempo (trabajo + webs + estudio) | MVP mínimo, nada de features que nadie pidió |
| Mercado chico | Diseñar desde el día 1 para multi-país (moneda, idioma rioplatense neutro) → Argentina/Paraguay |
