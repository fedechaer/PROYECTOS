/* =========================================================
   Lista de webs del portfolio (la usan index.html y webs.html)
   - Para sumar una web: agregarla acá, en PROYECTOS o EJEMPLOS.
   - En la portada se muestran todos los PROYECTOS y los
     primeros EN_PORTADA ejemplos; el resto se ve en webs.html.
   - rubro: agrupa las webs en el filtro de webs.html.
   ========================================================= */
const EN_PORTADA = 6;

// Proyectos reales (carpeta en /proyectos)
const PROYECTOS = [
  {ruta:"proyectos/patterns/", img:"previews/patterns.jpg", tag:"Mi marca", rubro:"Tiendas", nombre:"PATTERNS", desc:"Tienda de remeras con fotos reales de la colección: catálogo con stock desde Google Sheets, carrito y pedidos por WhatsApp, Instagram o correo."},
  {ruta:"proyectos/colab-dental/", img:"previews/colab-dental.jpg", tag:"En curso", rubro:"Salud y deporte", nombre:"Colab Dental", desc:"Propuesta de web para un laboratorio dental: servicios, proceso, plazos y contacto directo para odontólogos."}
];

// Ejemplos por rubro (los primeros EN_PORTADA salen en la portada)
const EJEMPLOS = [
  {ruta:"proyectos/punto-criollo/", img:"previews/punto-criollo.jpg", tag:"Carnicería", rubro:"Comercios", nombre:"Punto Criollo", desc:"Ofertas de la semana, boxes, calculadora de asado, guía de cortes y zonas de reparto, con pedido por WhatsApp o llamada."},
  {ruta:"proyectos/desborde/", img:"previews/desborde.jpg", tag:"Pizzería", rubro:"Gastronomía", nombre:"Desborde", desc:"Pizza del mes, menú con fotos de producto, pizza al metro por tramos y \"armá el plan\", con pedido por WhatsApp o llamada."},
  {ruta:"proyectos/bosdandjian-rodriguez/", img:"previews/bosdandjian-rodriguez.jpg", tag:"Estudio jurídico", rubro:"Profesionales", nombre:"Bosdandjian Rodríguez", desc:"Servicios integrados, propiedades con filtro, galería y link propio, equipo y reseñas de Google."},
  {ruta:"proyectos/eme-training/", img:"previews/eme-training.jpg", tag:"Gimnasio", rubro:"Salud y deporte", nombre:"EME Training", desc:"Grilla de clases con cupos, planes con comparador, equipo, el gym y reserva de clase de prueba."},
  {ruta:"proyectos/kogan-training/", img:"previews/kogan-training.jpg", tag:"Entrenamiento", rubro:"Salud y deporte", nombre:"Kogan Training", desc:"Preguntas previas para agendar la entrevista presencial, planes con cuponera, horarios, reto del mes y progresos."},
  {ruta:"proyectos/amalu-cakes/", img:"previews/amalu-cakes.jpg", tag:"Pastelería", rubro:"Gastronomía", nombre:"Amalú Cakes", desc:"Diseñador de torta en vivo: pisos, colores, chorreado y nombre, con encargo por WhatsApp y fecha mínima."},
  {ruta:"proyectos/marras/", img:"previews/marras.jpg", tag:"Viandas y ensaladas", rubro:"Gastronomía", nombre:"Marra's", desc:"Armá tu bowl con dibujo en vivo y calorías aproximadas, menú de la semana y planes con ahorro."},
  {ruta:"proyectos/mi-vianda/", img:"previews/mi-vianda.jpg", tag:"Viandas", rubro:"Gastronomía", nombre:"Mi Vianda", desc:"Calculadora de qué plan conviene y calendario del mes para marcar los días, con el pedido armado."},
  {ruta:"proyectos/la-pasteleria/", img:"previews/la-pasteleria.jpg", tag:"Pastelería", rubro:"Gastronomía", nombre:"La Pastelería", desc:"Agenda de fechas libres, tamaño según invitados y pedido listo para mandar por Instagram."},
  {ruta:"proyectos/nails-0511/", img:"previews/nails-0511.jpg", tag:"Uñas", rubro:"Belleza", nombre:"Nails 0511", desc:"Probador de uñas (forma, largo, color y terminación), servicios con duración y turno por WhatsApp."},
  {ruta:"proyectos/the-faleros/", img:"previews/the-faleros.jpg", tag:"Barbería", rubro:"Belleza", nombre:"The Faleros", desc:"Test de 3 preguntas para elegir el corte y recordatorio del próximo corte en el calendario del celular."},
  {ruta:"proyectos/na-barber/", img:"previews/na-barber.jpg", tag:"Barbería", rubro:"Belleza", nombre:"N.A. Barber", desc:"Visualizador de fade (altura, largo, barba), galería de estilos y próximos turnos libres."},
  {ruta:"proyectos/peluqueria-bruno/", img:"previews/peluqueria-bruno.jpg", tag:"Peluquería", rubro:"Belleza", nombre:"Peluquería Bruno", desc:"Mapa de horarios con menos espera, pedir hora con recordatorio y aviso si no podés ir."},
  {ruta:"proyectos/veterinaria-rivera/", img:"previews/veterinaria-rivera.jpg", tag:"Veterinaria", rubro:"Mascotas", nombre:"Veterinaria Rivera", desc:"Semáforo de \"¿es urgencia?\", calendario de vacunas según la edad y datos de contacto oficiales."},
  {ruta:"proyectos/estetican/", img:"previews/estetican.jpg", tag:"Peluquería canina", rubro:"Mascotas", nombre:"Estetican", desc:"Cotizador por tamaño y pelaje con duración estimada, y ficha del perro que viaja con la reserva."},
  {ruta:"proyectos/cerrajeria-leo/", img:"previews/cerrajeria-leo.jpg", tag:"Cerrajería", rubro:"Servicios", nombre:"Cerrajería Leo", desc:"Página de urgencias: elegís qué pasó, compartís tu ubicación y sale el mensaje armado o la llamada."},
  {ruta:"proyectos/mathias-flores/", img:"previews/mathias-flores.jpg", tag:"Florería", rubro:"Comercios", nombre:"Mathías Flores", desc:"Armá tu ramo con dibujo en vivo (flor, color, tamaño, envoltorio), ideas por ocasión y precio en dólares para pedir desde el exterior."},
  {ruta:"proyectos/lavadero-espumamania/", img:"previews/lavadero-espumamania.jpg", tag:"Lavadero", rubro:"Servicios", nombre:"EspumaMania", desc:"Calculadora de lavado por prenda, express y retiro a domicilio con día y franja, todo armado para WhatsApp."},
  {ruta:"proyectos/el-charque-bicis/", img:"previews/el-charque-bicis.jpg", tag:"Taller de bicis", rubro:"Servicios", nombre:"El Charque Bicis", desc:"Diagnóstico tocando la bici: síntomas, semáforo de si podés seguir andando y service recomendado, con turno."},
  {ruta:"proyectos/depil-arte/", img:"previews/depil-arte.jpg", tag:"Depilación", rubro:"Belleza", nombre:"Depil Arte", desc:"Elegís las zonas en una figura, cera o láser, combo con descuento y agenda por WhatsApp."},
  {ruta:"proyectos/india-studio/", img:"previews/india-studio.jpg", tag:"Pilates y yoga", rubro:"Salud y deporte", nombre:"India Studio", desc:"Grilla semanal con cupos y filtro, test de qué plan te conviene y masajes por duración."},
  {ruta:"proyectos/carabele/", img:"previews/carabele.jpg", tag:"Pastelería sin TACC", rubro:"Gastronomía", nombre:"Carabele", desc:"Armá tu torta sin TACC con vista previa en vivo, fecha de retiro con anticipación y sección de garantía sin gluten."},
  {ruta:"proyectos/basilico-pane/", img:"previews/basilico-pane.jpg", tag:"Panadería", rubro:"Gastronomía", nombre:"Basilico Pane", desc:"¿Está abierto ahora?, qué sale del horno hoy y encargo del fin de semana con día y franja de retiro."},
  {ruta:"proyectos/club-del-pan/", img:"previews/club-del-pan.jpg", tag:"Masa madre", rubro:"Gastronomía", nombre:"Club del Pan", desc:"Línea de tiempo de la masa madre, el pan de cada día y suscripción semanal con cálculo del ahorro."},
  {ruta:"proyectos/veterinaria-nueva-uruguaya/", img:"previews/veterinaria-nueva-uruguaya.jpg", tag:"Veterinaria", rubro:"Mascotas", nombre:"Veterinaria Nueva Uruguaya", desc:"Consulta con aviso de urgencia, precio de peluquería por tamaño y pelaje, y reserva de pensión por noches."},
  {ruta:"proyectos/croof-industries/", img:"previews/croof-industries.jpg", tag:"Ropa urbana", rubro:"Tiendas", nombre:"CROOF Industries", desc:"Drop con cuenta regresiva, prendas con color, talle y vista de espalda, calculadora de talle y bolsa que se manda por Instagram o WhatsApp."},
  {ruta:"ejemplos/viandas/", img:"previews/ejemplo-viandas.jpg", tag:"Viandas", rubro:"Gastronomía", nombre:"Vianda Casera", desc:"Menú de la semana día por día, planes y pedido armado por WhatsApp."},
  {ruta:"ejemplos/panaderia/", img:"previews/ejemplo-panaderia.jpg", tag:"Panadería y pastelería", rubro:"Gastronomía", nombre:"Horno de Barrio", desc:"Productos del día y encargos de tortas para cumpleaños y eventos."},
  {ruta:"ejemplos/peluqueria/", img:"previews/ejemplo-peluqueria.jpg", tag:"Peluquería", rubro:"Belleza", nombre:"Studio Bruma", desc:"Servicios con precio y duración, turno guiado paso a paso y galería de antes y después."},
  {ruta:"ejemplos/barberia/", img:"previews/ejemplo-barberia.jpg", tag:"Barbería", rubro:"Belleza", nombre:"Filo Barbería", desc:"Precios con combos, turno exprés al próximo lugar libre y galería de estilos."},
  {ruta:"ejemplos/restaurante/", img:"previews/ejemplo-restaurante.jpg", tag:"Restaurante", rubro:"Gastronomía", nombre:"Parrilla El Fogón", desc:"Momentos del día y cartel de \"Abierto ahora\" en vivo."},
  {ruta:"ejemplos/parrilla-pizzeria/", img:"previews/ejemplo-parrilla-pizzeria.jpg", tag:"Parrilla y pizzería", rubro:"Gastronomía", nombre:"Parrilla Don Aurelio", desc:"Parrilla de barrio con menú por categorías, pedido por WhatsApp, horarios, cómo llegar y QR para reseñas en Google."},
  {ruta:"ejemplos/cerveceria/", img:"previews/ejemplo-cerveceria.jpg", tag:"Bar y cervecería", rubro:"Gastronomía", nombre:"Patio Lúpulo", desc:"Días de apertura, canillas y reserva de mesa por WhatsApp."}
];

const tarjetaWeb = (p, real) => `<a class="card" href="${p.ruta}" target="_blank" rel="noopener">
    <div class="shot"><img src="${p.img}" alt="Vista de ${p.nombre}" loading="lazy"></div>
    <div class="body"><span class="tag ${real ? "real" : ""}">${p.tag}</span><h3>${p.nombre}</h3><p>${p.desc}</p><span class="go">${real ? "Ver web ↗" : "Ver ejemplo ↗"}</span></div>
  </a>`;
