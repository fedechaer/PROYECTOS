# Entregas: remito digital y servicio técnico (SaaS B2B)

Un mismo sistema para dos rubros, que se elige por empresa:

- **Reparto** (distribuidoras, fleteros): el dueño carga el reparto, el chofer lo cierra en el celular con firma,
  foto, hora y ubicación.
- **Servicio técnico** (estufas, cocinas, aires, electricistas...): la oficina arma la agenda, el técnico cierra cada
  visita con **trabajo realizado, fotos de antes y después, garantía y firma**, y la oficina tiene el **historial de
  cada cliente y equipo**. La planilla que la empresa ya usa se **importa** el primer día.

En los dos casos el cliente recibe el **comprobante por WhatsApp**, y cada empresa ve el sistema **con su marca**
(logo, color, tipografía, estilo del encabezado y de las esquinas).

Es un MVP que funciona de verdad: C# / ASP.NET Core 8, base SQLite local y **multi-empresa** (cada empresa que
se registra ve solo sus datos). Análisis de negocio en [`../viabilidad.md`](../viabilidad.md).

## Levantarlo en tu máquina

Necesitás el [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (en Windows viene con Visual Studio 2022).

```bash
cd saas/entregas-app/src/Entregas.Api
dotnet run
```

Abrí **http://localhost:5080**. La primera vez se crea la base `datos/entregas.db` con datos de prueba
(contraseña de todos: `demo1234`):

| Usuario | Empresa | Rol | Qué ve |
|---|---|---|---|
| `service@demo.uy` | Service Ejemplo (servicio técnico) | Oficina | Agenda, clientes con historial, importar planilla, Excel, personalizar |
| `pablo@demo.uy`, `sofia@demo.uy` | Service Ejemplo | Técnico | Sus visitas, lo que se le hizo antes al cliente, cierre con fotos |
| `admin@demo.uy` | Distribuidora Ejemplo (reparto) | Dueño | Reparto, tablero, incidencias, choferes, importar |
| `martin@demo.uy`, `lucia@demo.uy`, `diego@demo.uy` | Distribuidora Ejemplo | Chofer | Sus paradas y el cierre con firma |

Para probar la importación hay una planilla "sucia" de ejemplo en
[`ejemplos/planilla-historial-ejemplo.csv`](ejemplos/planilla-historial-ejemplo.csv) (clientes repetidos con
otro formato, teléfonos con y sin 598, fechas mezcladas, una fecha que no se entiende).

Para probar el celular desde la PC: F12 → modo dispositivo, o abrí dos navegadores (uno admin y otro chofer).
Para probarlo **en tu celular de verdad** en la misma red WiFi: `dotnet run --urls http://0.0.0.0:5080` y entrá a
`http://IP-DE-TU-PC:5080`. La ubicación GPS solo la da el navegador en `https` o en `localhost`; por WiFi la
entrega se guarda igual, sin coordenadas.

Para empezar de cero: borrá la carpeta `datos/`. **Si ya lo habías corrido con una versión anterior, borrala**:
la base se crea sola pero todavía no se actualiza sola cuando cambia la estructura (ver "Qué falta"). Para arrancar **sin** datos de prueba: `Demo:Sembrar = false`
en `appsettings.json`.

Tests (27 pruebas de punta a punta contra la API real):

```bash
cd saas/entregas-app
dotnet test
```

## Qué hace

**Panel (dueño)**
- Reparto por día: alta manual (los clientes nuevos se crean solos), reasignar chofer, borrar pendientes.
- **Orden del recorrido** con flechas ▲▼: el chofer ve las paradas en ese orden.
- **Importar** pegando filas de Excel o subiendo CSV: `cliente; dirección; detalle; chofer`.
- **Ficha de cada entrega** con su **historial** (quién la creó, asignó, cerró o corrigió, y cuándo).
- **Corregir una entrega cerrada**: se reabre con un motivo obligatorio, lo anterior (estado, quién recibió,
  firma, foto) queda en el historial y el comprobante muestra que fue corregido. Nada se borra.
- Tablero: KPIs del día, avance por chofer, incidencias (parciales/rechazos con motivo), últimos 7 días.
- Choferes: alta, edición, reseteo de contraseña y baja (le corta la sesión al instante).
- Clientes: buscador y edición de nombre, dirección y teléfono.
- Se actualiza solo cada 30 s para ver lo que van cerrando los choferes.

**App del chofer (celular)**
- Lista de paradas del día en el orden que armó el dueño.
- Cierre: Entregado / Parcial / Rechazado → motivo → quién recibe → **firma en pantalla** → foto opcional
  (se achica en el celular para ahorrar datos) → guarda hora y GPS.
- **Sin señal**: si al confirmar no hay conexión, la entrega (con firma y foto) queda guardada en el celular
  y se envía sola cuando vuelve la señal. Aparece como "Sin enviar" hasta que llega.
- **Sin duplicados**: cada confirmación lleva un id único; si llega dos veces por mala señal, el servidor la
  registra una sola vez.
- Botón para mandar el comprobante por WhatsApp al teléfono del cliente.
- Cada usuario (dueño o chofer) puede cambiar su contraseña.

**Servicio técnico**
- Vocabulario propio en todas las pantallas: visitas, técnicos, agenda, "Terminado / Queda pendiente / No se pudo".
- Cierre de la visita: **trabajo realizado** (obligatorio), equipo, **garantía** (1 a 24 meses), **hasta 8 fotos**
  de antes y de después (se achican en el celular), firma de quien recibe. Funciona sin señal igual que el reparto.
- El técnico ve, antes de entrar, **las visitas anteriores** de ese cliente, sus notas y si está en garantía.
- **Ficha del cliente**: equipos, garantía vigente, notas fijas y todas las visitas con fotos y comprobantes.
  Se busca por nombre, dirección o **teléfono** (al cargar una visita nueva, poniendo el teléfono aparece el cliente
  con lo último que se le hizo).
- **Importar la planilla histórica** (Excel `.xlsx`, CSV o pegado): reconoce las columnas por el título aunque se
  llamen distinto ("Cel", "Domicilio", "Artefacto", "Reparación"...), **une el mismo cliente** escrito de varias
  formas (por teléfono o nombre sin tildes), entiende fechas en cualquier formato, guarda en observaciones las
  columnas que no reconoce, muestra una **vista previa** antes de guardar y no duplica si se importa dos veces.
- **Exportar a Excel**: visitas (o entregas) y clientes, con filtro de fechas (`/api/exportar?desde=&hasta=`).
  Sirve para el reporte del mes y para devolverle los datos a una empresa que deja el sistema.

**Marca de cada empresa** (botón "Personalizar")
- Nombre, rubro, color principal, tipografía (9 opciones de Google Fonts o la del sistema), logo, encabezado
  oscuro / del color de la marca / claro, y esquinas redondeadas o rectas. Vista previa en vivo.
- Se aplica al panel, a la app del celular y al comprobante que recibe el cliente.

**Comprobante público**: `/comprobante.html?t=<token>`. Se puede abrir sin login, imprimir o guardar como PDF.
El link usa un token aleatorio de 32 caracteres, no el número de entrega, para que no se pueda adivinar.

**Validaciones y seguridad**
- Todo se valida en el servidor (no alcanza con el navegador): campos obligatorios, largo máximo de cada texto,
  email, teléfono uruguayo (`099 123 456`, `2600 1234` o con `598`), fechas dentro de ±1 año, imágenes
  PNG/JPG/WebP de hasta 5 MB.
- **Límite de intentos** en login, registro y cambio de contraseña: 10 por minuto por IP
  (`Seguridad:IntentosPorMinuto` en `appsettings.json`).

## Cómo está armado

```
src/Entregas.Api/
├── Program.cs                  arranque: SQLite, cookies de sesión, roles, semilla
├── Infra.cs                    tenant (empresa actual), validaciones, almacén de archivos, hora de Uruguay, claves
├── Datos/
│   ├── Modelos.cs              Empresa, Usuario, Cliente, Entrega, Movimiento (historial)
│   ├── AppDb.cs                EF Core + filtro automático por empresa
│   └── Semilla.cs              datos de prueba
├── Endpoints/
│   ├── AuthEndpoints.cs        /api/auth: login, registro de empresa, logout, yo, cambio de clave
│   ├── AdminEndpoints.cs       /api/entregas, /api/tablero, /api/choferes, /api/clientes   (rol Admin)
│   ├── ChoferEndpoints.cs      /api/chofer/entregas, cerrar con firma/foto                 (rol Chofer)
│   ├── ComprobanteEndpoints.cs /api/comprobantes/{token}, fotos, firma, logo               (público)
│   ├── EmpresaEndpoints.cs     /api/empresa (marca), ficha de cliente, fotos, exportar Excel
│   └── ImportarHistorial.cs    /api/importar/historial: planilla vieja → clientes y visitas
└── wwwroot/                    pantallas en HTML + JS sin frameworks ni build
    ├── index.html              login y alta de empresa
    ├── panel.html              panel del dueño
    ├── chofer.html             app del chofer
    └── comprobante.html        comprobante público
tests/Entregas.Tests/           tests de integración con WebApplicationFactory
```

Decisiones de diseño:
- **Multi-empresa con un filtro global de EF Core** (`HasQueryFilter` por `EmpresaId`). Ninguna consulta
  tiene que acordarse de filtrar: si alguien pide una entrega de otra empresa, recibe 404. Hay un test que lo
  verifica.
- **Contraseñas** con el `PasswordHasher` de ASP.NET Identity (PBKDF2). Sesión con cookie `HttpOnly` +
  `SameSite=Strict`.
- **Fotos y firmas** en disco (`datos/archivos/<empresa>/`), con nombre único: si una entrega se corrige,
  la firma original no se pisa.
- **Historial que no se edita**: cada cambio importante de una entrega agrega un `Movimiento`; ninguna pantalla
  ni endpoint los modifica.
- **Errores de validación** como excepción (`ValidacionException`) que un middleware convierte en 400 con el
  mensaje para el usuario: los endpoints quedan cortos y todos responden igual.
- **Hora de Uruguay** siempre, aunque el servidor esté en otra zona.
- `EnsureCreated` en vez de migraciones: alcanza para el MVP local. Antes de tener clientes reales, pasar a
  migraciones de EF.

## Qué falta para salir a producción

1. **Publicarlo**: VPS (Contabo) con HTTPS y dominio. Sin HTTPS el celular no da el GPS.
2. **Migraciones de EF Core antes del primer cliente real**: hoy se usa `EnsureCreated`, que no actualiza una base
   existente (esta versión agrega tablas y columnas: **borrá `datos/`** si ya lo habías corrido). Más **respaldo
   diario** de la base y de la carpeta de fotos.
3. **Archivos** en almacenamiento de objetos (S3 o similar) en vez de disco.
4. **App instalable (PWA)**: que la app del chofer abra aunque el celular arranque sin señal. Hoy ya guarda las
   entregas sin señal, pero la página se tiene que haber abierto con conexión.
5. **Recuperar contraseña por email** (hoy la resetea el dueño desde el panel).
6. **Control de abonos** (sin pagos online): el cobro es por transferencia y factura; en el sistema solo marcar
   cada empresa como activa o suspendida y su fecha de vencimiento.
7. **Reporte mensual** armado (el Excel ya se exporta).
8. Marca por subdominio (`araujo.tuapp.uy`) para que también la pantalla de login salga con su logo.
9. Términos de uso y política de privacidad, y registro de las bases de datos ante la URCDP (Ley 18.331).
