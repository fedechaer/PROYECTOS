# Equipo de agentes

Agentes que trabajan sobre la planilla **"Prospección - Webs para negocios"** (Google Sheets, privada) y este repo.
Los datos de prospectos y clientes viven **solo en la planilla**, nunca en este repo (es público).

## Etapa 1 (activa)

| Agente | Qué hace | Cuándo |
|---|---|---|
| **Mesa de contacto** | Página privada en claude.ai con las fichas del día: mensaje listo, abrir Instagram/WhatsApp, marcar hecho (actualiza la planilla). Federico la usa a las 22 h o algún día a las 18 h. | Cuando Federico quiera |
| **RRHH** (`.claude/agents/rrhh.md`) | Lee respuestas en Gmail y actualiza estados. Manda por mail los primeros contactos **aprobados en la Mesa** y un único seguimiento. Busca emails oficiales de los prospectos con demo. | Lunes a viernes, 10:47 |
| **Coordinador** (`.claude/agents/coordinador.md`) | Un mail con "tus 10 minutos": qué aprobar, a quién escribir y qué decidir. | Lunes y jueves, 21:33 |

## Próximas etapas

- **Ventas y cierre** + **Marketing y Comercial** (estrategia, rubros, precios, contenido): cuando haya respuestas.
- **Prospección** (activo, lunes y jueves 17:12): arma 2 o 3 demos nuevas de negocios reales por turno, las sube al repo y deja el mensaje listo.
- **Clientes y postventa** (web real, contador de consultas, informe mensual): con el primer cliente.

## Reglas para todos

1. **Tono**: formal pero distendido. Mensajes de presentación, no de venta: "soy Federico, hago páginas web para emprendimientos como el tuyo; si te interesa te muestro ejemplos sin compromiso". Nada de marcarles problemas ni presionar.
2. **Horarios hacia prospectos**:
   - Mail automático: lunes a viernes de 10 a 16 h.
   - WhatsApp: de 10 a 21 h.
   - Instagram: a cualquier hora.
   - Domingos nunca.
   - **Mensajes en 2 pasos** por Instagram y WhatsApp: el primero se presenta y pregunta "¿te lo paso?", **sin link**. La demo se manda cuando la piden (botón "Pidió el link" de la Mesa, que pasa la fila a Interesado). Por mail el link va directo.
3. **Mails**: solo los aprobados en la Mesa, máximo **5 primeros contactos por día**, cada uno con la línea "si no te interesa, avisame y no te escribo más". Un único seguimiento a los 4 días hábiles. Sin respuesta después del seguimiento, el prospecto pasa a "No interesado".
4. **Nunca** escribir a filas marcadas AMIGO en notas: esas las maneja Federico en persona.
5. **No inventar**: ni datos del negocio, ni reseñas, ni emails. Un email se usa solo si sale de una fuente oficial del negocio (su web, su ficha de Google, su Facebook o Instagram); se anota la fuente en la columna Z.
6. **Datos personales**: no se guardan en el repo ni se mandan a servicios externos.
7. **Fechas en la planilla**: se escriben con `=DATE(año,mes,día)` porque está en formato en_US.

## Columnas de la pestaña Prospectos

| Columna | Contenido |
|---|---|
| A | negocio |
| B | rubro |
| C | zona |
| E | link o usuario |
| I | señal de necesidad |
| N | puntaje |
| P | demo hecha |
| Q | estado (Por contactar / Contactado / Interesado / Propuesta enviada / Cliente / No interesado) |
| R | notas |
| S | contacto |
| T | canal |
| U | mensaje |
| V | fecha de contacto |
| W | próximo contacto |
| X | link de la demo |
| Y | email |
| Z | fuente del email |
