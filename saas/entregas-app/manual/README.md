# Guía rápida (manual de usuario)

`Guia-rapida.pdf`: 5 páginas para mandarle a la empresa. Cubre cómo entrar, la oficina (agenda, visitas, ficha del
cliente, técnicos, planilla) y el celular del técnico (atender, cerrar, comprobante), más preguntas rápidas.

Para regenerarla (por ejemplo con la marca y los datos de demo de una empresa):

1. Levantar la app con datos de prueba: `dotnet run --urls http://127.0.0.1:5080` (en `src/Entregas.Api`).
2. Ejecutar `node capturas.js`. Saca las capturas en `img/`. Con otra dirección: `APP_URL=http://... node capturas.js`.
3. Ejecutar `node pdf.js`. Arma `Guia-rapida.pdf` a partir de `manual.html`.

Las capturas usan los usuarios de ejemplo (`service@demo.uy` para la oficina, `pablo@demo.uy` para el técnico).
