# Investigación de mercado: qué SaaS B2B construir en Uruguay (10/12/2026)

> Primer informe del agente `investigador-mercado` (`.claude/agents/investigador-mercado.md`).
> **Dato** = sale de la fuente citada. ***Estimación*** = cálculo propio, explicado. Precios de competidores
> sacados de directorios (Capterra, etc.): **confirmarlos en la web de cada uno antes de usarlos en una venta**.

## Resumen

1. El mercado son **~206.000 empresas activas**, el 99,6 % mipymes. Es chico: hay que apuntar a un nicho
   con un dolor caro y venderlo de a uno.
2. **Ganan dos ideas que usan el mismo sistema que ya está hecho** (visita → firma → foto → comprobante):
   **A. Entregas** para distribuidoras y **B. Órdenes de trabajo** para empresas de servicio técnico
   (fumigación, aire acondicionado, mantenimiento, ascensores).
3. **B no tiene el problema de conflicto de interés con tu empleo** y la competencia es casi toda extranjera
   y en inglés. A tiene un argumento nuevo: el **e-Remito ya es obligatorio** pero no prueba que la mercadería llegó.
4. Agenda de turnos y pedidos por WhatsApp para gastronomía: **descartadas**. Hay demasiada competencia barata o gratis.
5. Próximo paso: **2 semanas, 10 charlas por segmento** con la demo. Gana el segmento donde primero aparezcan
   3 empresas que digan "pagaría USD 40/mes" y 1 que acepte un piloto.

## Contexto del mercado

| Dato | Valor | Fuente |
|---|---|---|
| Empresas activas (4.º trimestre 2025) | 206.415, +4,77 % interanual | [INE, Demografía de empresas](https://www.gub.uy/instituto-nacional-estadistica/comunicacion/publicaciones/demografia-empresas-cuarto-trimestre-2025) |
| Peso de las mipymes | 99,58 % de las empresas, 67,72 % del empleo privado formal | [MIEM](https://www.gub.uy/ministerio-industria-energia-mineria/comunicacion/noticias/dia-nacional-mipymes-son-corazon-productivo-del-pais-dijo-cardona) |
| Microempresas (2023) | 161.202 | [INE, densidad empresarial](https://www.gub.uy/instituto-nacional-estadistica/comunicacion/noticias/6152-empresas-cada-1000-habitantes-densidad-empresarial-poblacion) |
| Densidad por sector (2023) | Comercio 20,47 y Transporte y almacenamiento 6,26 empresas cada 1.000 habitantes | [INE](https://www.gub.uy/instituto-nacional-estadistica/comunicacion/noticias/6152-empresas-cada-1000-habitantes-densidad-empresarial-poblacion) |
| Comercio (mayorista + minorista) | ***~71.600 empresas*** | *Estimación:* 20,47 × 3.499 miles de habitantes |
| Transporte y almacenamiento | ***~21.900 empresas*** | *Estimación:* 6,26 × 3.499 |
| Principal freno a digitalizarse en las más chicas | **Falta de tiempo**, ligada a debilidades de gestión | [BID, dic. 2025](https://publications.iadb.org/publications/spanish/document/Obstaculos-y-facilitadores-para-la-adopcion-de-tecnologias-digitales-por-parte-de-las-mipymes-en-Uruguay.pdf) |

**Lectura:** que el freno principal sea el tiempo confirma que el producto se tiene que poder usar sin
capacitación, con 2 toques en el celular, y que la venta tiene que ser con demo y no con manuales.

## Candidatos evaluados

### A. Entregas: prueba de entrega para distribuidoras (ya hay MVP)

- **Dolor:** reclamos de "no llegó" o "llegó incompleto" sin prueba, remitos en papel que se pierden y
  ninguna idea de cómo va el reparto.
- **Nuevo argumento regulatorio:** el **e-Remito** (comprobante fiscal electrónico) documenta el traslado y es
  obligatorio para los emisores electrónicos que mueven mercadería. Necesita autorización de DGI (CAE) antes
  de salir ([YoFacturo](https://yo-facturo.com/blog/e-remito-dgi-obligatorio-como-emitir/),
  [EDICOM](https://edicomgroup.com/es/factura-electronica/uruguay); fuentes de proveedores, falta confirmar en DGI).
  **El e-Remito prueba que la mercadería salió, no que llegó, quién la recibió ni en qué estado.** Ese hueco
  es el que cubre Entregas.
  → Mejora para el producto: un campo "N.º de e-Remito" en cada entrega, que aparezca en el comprobante.

| Competidor | Origen | Precio | Comentario |
|---|---|---|---|
| SimpliRoute | Chile, con clientes en Uruguay | ~USD 40/vehículo/mes ([Capterra](https://www.capterra.es/software/148072/simpliroute)); oficial [no publicado](https://simpliroute.com/precios) | Fuerte en rutas. Tenía unos 60 clientes en Uruguay en una nota sin fecha clara, probablemente de 2020 ([Montevideo Portal](https://www.montevideo.com.uy/Negocios-y-Tendencias/SimpliRoute-cumple-2-000-000-de-entregas-en-Uruguay-uc801624)) |
| Track-POD | Internacional | USD 49–79 por chofer/mes, mínimo 3 ([Capterra](https://www.capterra.com/p/178880/Track-POD/pricing), [Upper](https://www.upperinc.com/blog/track-pod-pricing/)) | En inglés, sin e-Remito |
| Aptean ePOD | Internacional | no publicado ([Aptean](https://www.aptean.com/es/solutions/tms/products/aptean-proof-of-delivery)) | Para empresas grandes |
| Papel + WhatsApp + Excel | — | "gratis" | **El competidor real** |

**Precio propuesto:** USD 9–12 por vehículo/mes, con un mínimo de USD 39. Es **3 a 6 veces más barato** que SimpliRoute o Track-POD, en español y con e-Remito.

⚠️ **Conflicto de interés:** sigue en pie. Hay que revisar tu contrato antes de venderlo.

### B. Órdenes de trabajo para servicio técnico (mismo motor que Entregas)

- **Cliente:** empresas de 2 a 20 técnicos que visitan clientes (fumigación y control de plagas, aire acondicionado,
  mantenimiento edilicio, ascensores, alarmas, informática).
- **Dolor:** probar que la visita se hizo, qué se hizo y con qué producto, que el cliente firme, y mandar el
  comprobante. Hoy se hace con talonario en papel, fotos sueltas por WhatsApp y una planilla.
- **Por qué importa en Uruguay:** las empresas de fumigación tienen que estar registradas en la Intendencia y
  en el MSP, y entregar una cartilla informativa al cliente
  ([Intendencia de Montevideo](https://tramites.montevideo.gub.uy/print/pdf/node/24613),
  [MSP](https://www.gub.uy/tramites/habilitacion-registro-empresas-control-plagas-domisanitarios)).
  *Hipótesis a validar:* sus clientes (restaurantes, fábricas de alimentos) les piden constancias de cada servicio
  para sus propias inspecciones, y por eso un comprobante digital con firma, foto y producto aplicado vale plata.
- **Técnicamente es casi lo mismo** que Entregas: "entrega" → "visita", "mercadería" → "trabajo realizado".
  Reutiliza ~80 % del código (*estimación*).

| Competidor | Origen | Precio | Comentario |
|---|---|---|---|
| Jobber | EE. UU./Canadá | USD 29–49/mes un usuario, ~USD 29 por usuario extra ([Capterra](https://capterra.com/p/127994/Jobber/pricing/), [G2](https://www.g2.com/products/jobber/pricing)) | En inglés, sin factura uruguaya, pensado para EE. UU. |
| OutSmart | Países Bajos | plan gratis y "Essential" USD 8,49 ([App Store](https://apps.apple.com/py/app/outsmart-field-service/id1314341924)) | Genérico |
| Odoo (módulo de servicio de campo) | Bélgica, con partners en Uruguay | no publicado para Uruguay ([Odoo](https://www.odoo.com/es/partners/opensur-692315)) | ERP grande: implementarlo es un proyecto |
| Fixner | — | no publicado ([ComparaSoftware](https://www.comparasoftware.com/fixner-cmms)) | Sin presencia local visible |

**Precio propuesto:** USD 10–15 por técnico/mes, con un mínimo de USD 39.

**Ventaja:** no se cruza con tu empleador, casi no hay competencia local, y el comprobante con firma y foto
también sirve como marketing ("así trabajamos").

### C. Agenda de turnos (peluquerías, barberías)

- Tenés los contactos de las webs de Malvín, pero el mercado está **saturado**. AgendaPro tiene planes de
  USD 9 a 199/mes según terceros ([Pabau](https://pabau.com/es/blog/agendapro-precios/); la
  [página de Uruguay](https://agendapro.com/uy/planes) no muestra precios). También hay alternativas globales con plan gratis.
- El ticket es bajo y la rotación de clientes alta. **Descartada** como producto principal; a lo sumo, un módulo
  dentro de las webs.

### D. Pedidos por WhatsApp para gastronomía

- OlaClick tiene versión gratis y planes baratos, y no cobra comisión por pedido
  ([Meniu](https://meniuapp.com/en/blog/alternativa-gratuita-olaclick-software-restaurantes),
  [Take.app](https://www.take.app/alternatives/olaclick)). PedidosYa domina el delivery.
- **Descartada:** competir contra algo gratis y bien hecho no cierra.

### E. Control de asistencia del personal

- Hay obligación legal de llevar registros: Libro de Registro Laboral y Planilla de Control de Trabajo
  ([MTSS](https://www.gub.uy/ministerio-trabajo-seguridad-social/tematica/documentos-control-trabajo)).
  GeoVictoria ya vende en Uruguay y dice cumplir el Decreto 278/017
  ([GeoVictoria UY](https://www.geovictoria.com/es-uy/)); su precio no está publicado.
- Tiene mucha complejidad legal (convenios, horas extra) y un competidor regional bien instalado. **Más adelante.**

### F. Mantenimiento y vencimientos de flota

- Fleetio cuesta USD 4–10 por vehículo/mes ([Fleetio](https://fleetio.com/pricing)): barato y completo.
  El ticket sería muy bajo y vuelve a rozar el conflicto de interés. **Como módulo de Entregas, no como producto.**

### G. Tableros de datos (BI) para pymes

- Es tu fuerte, pero cada cliente usa un sistema distinto, así que es **consultoría con abono, no SaaS**.
  Sirve como servicio extra y para sumarle reportes a A o B.

## Ranking

Puntaje de 1 a 5 en cada criterio (5 es lo mejor; en competencia, 5 = poca competencia).

| Idea | Dolor | Pago | Ventaja | Competencia | Velocidad | Venta 1 persona | **Total /30** |
|---|---|---|---|---|---|---|---|
| **A. Entregas** | 5 | 4 | 5 | 3 | 5 | 4 | **26** |
| **B. Órdenes de trabajo** | 4 | 4 | 4 | 4 | 5 | 4 | **25** |
| G. Tableros BI | 4 | 4 | 5 | 3 | 2 | 2 | 20 |
| D. Pedidos gastronomía | 3 | 2 | 4 | 1 | 4 | 3 | 17 |
| E. Asistencia | 4 | 3 | 3 | 2 | 2 | 3 | 17 |
| F. Flota | 3 | 2 | 4 | 2 | 3 | 3 | 17 |
| C. Agenda de turnos | 3 | 2 | 3 | 1 | 4 | 3 | 16 |

A y B empatan en la práctica. **Si el contrato no te deja hacer A, B queda primera sin discusión.**

## Recomendación: un motor, dos pruebas de 2 semanas

El código es el mismo, así que no hace falta elegir antes de validar:

1. **Semana 1:** agregar a la app un "modo servicio técnico" (cambia los textos y suma el campo "trabajo realizado")
   y el campo "N.º de e-Remito" en entregas. Son cambios chicos.
2. **Semanas 1–2:** 10 charlas con distribuidoras y 10 con empresas de servicio técnico, con la demo en el celular.
   Las preguntas que deciden:
   - ¿Cómo prueban hoy que hicieron la entrega o la visita? ¿Cuántos reclamos tienen por mes?
   - ¿Cuánto les cuesta un reclamo que pierden?
   - ¿Pagarían USD 40/mes? ¿Lo probarían 30 días?
3. **Regla de decisión:** gana el primer segmento con **3 "pagaría" y 1 piloto aceptado**. Si ninguno llega,
   volver a este informe y probar G como servicio.

## Riesgos y preguntas abiertas

- **Conflicto de interés** con tu empleo (afecta sobre todo a A).
- **Ley 18.331:** la URCDP ya sancionó a un comercio por mandar una promoción por WhatsApp sin consentimiento
  ([Resolución 7/024](https://www.gub.uy/unidad-reguladora-control-datos-personales/institucional/normativa/resolucion-n-7024-denuncia)).
  **La prospección no puede ser mandar mensajes en masa a gente que no los pidió.** Esto condiciona al agente vendedor.
- **Pendiente de confirmar:** la normativa exacta del e-Remito en la web de DGI; si los clientes de las empresas de
  fumigación exigen constancias, y quién; los precios oficiales de los competidores.
- **Cantidad real de distribuidoras y empresas de servicio técnico:** se puede sacar del
  [visualizador del INE](https://www.gub.uy/instituto-nacional-estadistica/tematica/demografia-empresas)
  filtrando por actividad (CIIU). Queda para el próximo informe.

## Fuentes

- INE: [Demografía de empresas, 4.º trimestre 2025](https://www.gub.uy/instituto-nacional-estadistica/comunicacion/publicaciones/demografia-empresas-cuarto-trimestre-2025), [densidad empresarial](https://www.gub.uy/instituto-nacional-estadistica/comunicacion/noticias/6152-empresas-cada-1000-habitantes-densidad-empresarial-poblacion), [demografía de empresas (tema)](https://www.gub.uy/instituto-nacional-estadistica/tematica/demografia-empresas)
- [MIEM: Día de las Mipymes](https://www.gub.uy/ministerio-industria-energia-mineria/comunicacion/noticias/dia-nacional-mipymes-son-corazon-productivo-del-pais-dijo-cardona)
- [BID: obstáculos a la adopción digital en mipymes uruguayas](https://publications.iadb.org/publications/spanish/document/Obstaculos-y-facilitadores-para-la-adopcion-de-tecnologias-digitales-por-parte-de-las-mipymes-en-Uruguay.pdf)
- e-Remito: [YoFacturo](https://yo-facturo.com/blog/e-remito-dgi-obligatorio-como-emitir/), [EDICOM](https://edicomgroup.com/es/factura-electronica/uruguay)
- SimpliRoute: [precios](https://simpliroute.com/precios), [Capterra](https://www.capterra.es/software/148072/simpliroute), [Montevideo Portal](https://www.montevideo.com.uy/Negocios-y-Tendencias/SimpliRoute-cumple-2-000-000-de-entregas-en-Uruguay-uc801624)
- Track-POD: [Capterra](https://www.capterra.com/p/178880/Track-POD/pricing), [Upper](https://www.upperinc.com/blog/track-pod-pricing/)
- [Aptean ePOD](https://www.aptean.com/es/solutions/tms/products/aptean-proof-of-delivery)
- Jobber: [Capterra](https://capterra.com/p/127994/Jobber/pricing/), [G2](https://www.g2.com/products/jobber/pricing)
- [OutSmart (App Store)](https://apps.apple.com/py/app/outsmart-field-service/id1314341924), [Odoo partner Uruguay](https://www.odoo.com/es/partners/opensur-692315), [Fixner](https://www.comparasoftware.com/fixner-cmms)
- Fumigación: [Intendencia de Montevideo](https://tramites.montevideo.gub.uy/print/pdf/node/24613), [MSP](https://www.gub.uy/tramites/habilitacion-registro-empresas-control-plagas-domisanitarios)
- AgendaPro: [planes Uruguay](https://agendapro.com/uy/planes), [Pabau](https://pabau.com/es/blog/agendapro-precios/)
- OlaClick: [Meniu](https://meniuapp.com/en/blog/alternativa-gratuita-olaclick-software-restaurantes), [Take.app](https://www.take.app/alternatives/olaclick)
- Asistencia: [MTSS](https://www.gub.uy/ministerio-trabajo-seguridad-social/tematica/documentos-control-trabajo), [GeoVictoria Uruguay](https://www.geovictoria.com/es-uy/)
- [Fleetio](https://fleetio.com/pricing)
- URCDP: [Resolución 7/024](https://www.gub.uy/unidad-reguladora-control-datos-personales/institucional/normativa/resolucion-n-7024-denuncia), [Ley 18.331](https://impo.com.uy/bases/leyes/18331-2008)
- WhatsApp Business: [precios de Meta](https://developers.facebook.com/docs/whatsapp/pricing)
