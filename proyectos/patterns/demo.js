/* =========================================================
   PATTERNS · Datos de DEMO
   Solo se usan si en config.js no hay una planilla configurada.
   Los datos reales viven en la planilla de Google.
   ========================================================= */
const TIENDA_DEMO = {
  "config": {
    "marca": "PATTERNS",
    "whatsapp": "59899075625",
    "instagram": "patterns.uy",
    "email": "hola.patterns@gmail.com",
    "moneda": "$",
    "pocasUnidades": 2,
    "promo": ["Envíos a todo Uruguay", "Nueva colección disponible", "Cambios de talle sin costo", "Hecho en Uruguay"]
  },
  "talles": ["S", "M", "L", "XL"],
  "productos": [
    {"id":"bee-yourself","nombre":"BEE YOURSELF","precio":1000,"patron":"puntos","cat":"Remeras","tag":"Nuevo","desc":"Estampa inspirada en la abeja, frente y espalda.",
     "colores":[{"nombre":"Blanco","tee":"#fafafa","tinta":"#111111","img":"img/white.bee.front.png|img/white.bee.back.png","stock":{"S":3,"M":4,"L":4,"XL":2}},
                {"nombre":"Negro","tee":"#1a1a1a","tinta":"#ffffff","img":"img/black.bee.front.png|img/black.bee.back.png","stock":{"S":3,"M":4,"L":4,"XL":2}}]},
    {"id":"stingray","nombre":"STINGRAY","precio":1000,"patron":"ondas","cat":"Remeras","tag":"","desc":"Estampa inspirada en la raya, frente y espalda.",
     "colores":[{"nombre":"Blanco","tee":"#fafafa","tinta":"#111111","img":"img/white.sting.front.png|img/white.sting.back.png","stock":{"S":3,"M":4,"L":4,"XL":2}},
                {"nombre":"Negro","tee":"#1a1a1a","tinta":"#ffffff","img":"img/black.sting.front.png|img/black.sting.back.png","stock":{"S":3,"M":4,"L":4,"XL":2}}]},
    {"id":"snake-in","nombre":"SNAKE IN","precio":1000,"patron":"zigzag","cat":"Remeras","tag":"","desc":"Estampa inspirada en la piel de serpiente, frente y espalda.",
     "colores":[{"nombre":"Blanco","tee":"#fafafa","tinta":"#111111","img":"img/white.snake.front.png|img/white.snake.back.png","stock":{"S":3,"M":4,"L":4,"XL":2}},
                {"nombre":"Negro","tee":"#1a1a1a","tinta":"#ffffff","img":"img/black.snake.front.png|img/black.snake.back.png","stock":{"S":3,"M":4,"L":4,"XL":2}}]}
  ]
};
