# Desborde · pizza de barrio

Propuesta de web para **Desborde**, pizzería de pizza napolitana y al metro en horno de barro ([@desborde.pizzeria](https://www.instagram.com/desborde.pizzeria/)).

**Menú, precios, pizza del mes y zonas de delivery son de ejemplo** hasta tener los reales.

**La web no toma pedidos:** deriva a **WhatsApp** (con el mensaje ya escrito) o a **llamar**. El WhatsApp está en modo demo (`CONFIG.whatsapp = ""`): muestra el mensaje en lugar de abrir el chat. El botón Llamar marca `CONFIG.telefono`.

## Qué tiene

- **Pizza del mes**: bien arriba, con el nombre del mes automático y botones para pedirla.
- **D1 · Menú fijo** con filtro (clásicas, especiales, veggie, sin carne), precio y botones "Pedir" (WhatsApp) y "Llamar".
- **Fotos de producto**: cada foto está unida a su pizza y aparece en el menú, en la galería "Así salen del horno" y en la ficha (con varias fotos por pizza).
- **D2 · Pedir por WhatsApp o llamar**: cada pizza, el metro armado y el plan sugerido tienen su botón, y hay una barra fija abajo con WhatsApp y Llamar.
- **D3 · Abierto ahora**: miércoles a domingos de 20 a 00 h. Si está cerrado avisa cuándo abre.
- **D4 · Armá el plan**: cuántos son y qué plan (cena tranqui, previa, cumple) → sugerencia de pizzas o metros con el total, para pedirla por WhatsApp.
- **D5 · Pizza al metro**: medio metro, 1 o 1,5 m, con un sabor distinto en cada tramo de 25 cm y la tira dibujada.
- **D6 · Zona de delivery**: escribís el barrio y te dice si llegan y cuánto sale el envío.
- **D7 · Mitos de la napolitana**: tarjetas que se dan vuelta.

## Cómo cambiar la pizza del mes

En `index.html`, cambiar el bloque `PIZZA_DEL_MES` (nombre, descripción, precio y foto). El nombre del mes ("la pizza de noviembre") se pone solo.

## Cómo cargar las fotos

1. Subir las fotos a `img/productos/` (por ejemplo `margherita.jpg`, `margherita-2.jpg`).
2. En `index.html`, en la lista `PRODUCTOS`, poner las rutas en `fotos`:
   ```js
   {id:"margherita", n:"Margherita", ..., fotos:["img/productos/margherita.jpg", "img/productos/margherita-2.jpg"]}
   ```
3. Listo: aparecen solas en el menú, la galería y la ficha. Mientras una pizza no tenga foto, se muestra una ilustración.

Recomendado: fotos de al menos 1200 px de ancho, en JPG o WebP de menos de 300 KB cada una.

## Para completar

- Menú real con precios (y si hay más de una medida).
- Fotos de producto y el logo (el dibujo del pibe con las cajas).
- Precio del metro y de los sabores especiales (`CONFIG.precioMetro` y `SABORES`).
- Barrios con delivery y costo de envío (`ZONAS`).
- Dirección del local.
- Número de WhatsApp para pedidos (`CONFIG.whatsapp`) y teléfono para llamar (`CONFIG.telefono`).
- La pizza del mes de cada mes.
