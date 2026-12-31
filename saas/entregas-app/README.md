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

Abrí **http://localhost:5080**. La primera vez se crean `datos/central.db` y una base por empresa en
`datos/empresas/<empresa>/datos.db`, con datos de prueba (contraseña de todos: `demo1234`):

| Usuario | Empresa | Rol | Qué ve |
|---|---|---|---|
| `service@demo.uy` | Service Ejemplo (servicio técnico) | Oficina | Agenda, clientes con historial, importar planilla, Excel, personalizar |
| `pablo@demo.uy`, `sofia@demo.uy` | Service Ejemplo | Técnico | Sus visitas, lo que se le hizo antes al cliente, cierre con fotos |
| `admin@demo.uy` | Distribuidora Ejemplo (reparto) | Dueño | Reparto, tablero, incidencias, choferes, importar |
| `martin@demo.uy`, `lucia@demo.uy`, `diego@demo.uy` | Distribuidora Ejemplo | Chofer | Sus paradas y el cierre con firma |
| `super@demo.uy` | — | Súper administrador | Todas las empresas: alta, módulos, campos propios, vocabulario, marca, suspender, entrar como soporte, respaldo |

Para probar la importación hay una planilla "sucia" de ejemplo en
[`ejemplos/planilla-historial-ejemplo.csv`](ejemplos/planilla-historial-ejemplo.csv) (clientes repetidos con
otro formato, teléfonos con y sin 598, fechas mezcladas, una fecha que no se entiende).

Para probar el celular desde la PC: F12 → modo dispositivo, o abrí dos navegadores (uno admin y otro chofer).
Para probarlo **en tu celular de verdad** en la misma red WiFi: `dotnet run --urls http://0.0.0.0:5080` y entrá a
`http://IP-DE-TU-PC:5080`. La ubicación GPS solo la da el navegador en `https` o en `localhost`; por WiFi la
entrega se guarda igual, sin coordenadas.

Para empezar de cero: borrá la carpeta `datos/`. **Si lo habías corrido con una versión anterior a la de "una
base por empresa", borrala una vez**. De acá en adelante las bases se actualizan solas con migraciones de EF Core
al arrancar (la central y cada empresa la primera vez que se abre).

Para arrancar **sin** datos de prueba: `Demo:Sembrar = false` en `appsettings.json`. Tu usuario de súper
administrador real se define **fuera del repositorio** (user-secrets en tu PC, variables de entorno en el servidor):

```bash
dotnet user-secrets set "Super:Email" "tu-email"
```

```bash
dotnet user-secrets set "Super:Clave" "una-clave-larga"
```

En el servidor: `Super__Email` y `Super__Clave` como variables de entorno. Si ya existe, no se toca.
Con `Registro:Abierto = false` nadie puede darse de alta solo: las empresas las creás vos desde el panel.

### Demo a medida para un prospecto

Para mostrarle a una empresa "su" sistema (su nombre, color, vocabulario, campos y clientes de ejemplo con
historial y la agenda de hoy), armá un JSON como [`ejemplos/demo-personalizada-ejemplo.json`](ejemplos/demo-personalizada-ejemplo.json)
y levantá la app con:

```bash
dotnet run --Demo:Archivo=ruta/al/archivo.json
```

Se carga una sola vez (si la empresa ya existe no se toca) y convive con las empresas de prueba. **El archivo de
cada prospecto se guarda fuera del repositorio**: es información comercial. El logo se sube después desde
"Personalizar".

Tests (37 pruebas de punta a punta contra la API real):

```bash
cd saas/entregas-app
dotnet test
```

## Qué hace

**Una base por empresa y configuración a medida (súper administrador, `/super.html`)**
- **Datos separados físicamente**: cada empresa tiene su carpeta `datos/empresas/<empresa>/` con su base
  `datos.db` y sus `archivos/` (fotos, firmas, logo). `datos/central.db` solo guarda la lista de empresas, su
  configuración y qué email pertenece a qué empresa (para el login). Sincronizando esas carpetas con la nube
  (rclone, Drive, S3...) cada cliente queda respaldado por separado.
- **Respaldo diario automático** a las 3 AM en `datos/respaldos/<empresa>/AAAA-MM-DD.db` (copia consistente
  aunque se esté usando), se guardan 14 días (`Respaldos:Dias`, `Respaldos:Hora`). Además, desde el panel bajás
  un **ZIP por empresa** con su base y sus archivos.
- **Módulos que se prenden y apagan por empresa**: firma (obligatoria / opcional / no), fotos, fotos de antes y
  después, GPS, trabajo realizado, equipo, garantía, ver visitas anteriores, WhatsApp, orden del recorrido,
  importar, exportar Excel. Lo apagado no se ve en las pantallas y el servidor lo ignora o lo rechaza.
- **Campos propios** (hasta 20): texto, número, sí/no, lista de opciones o fecha; se cargan al agendar (oficina) o
  al terminar (celular), pueden ser obligatorios y salir en el comprobante. Salen en la ficha y en el Excel como
  columnas, y si la planilla histórica tiene una columna con el mismo nombre se carga ahí.
- **Vocabulario**: cada empresa llama las cosas como quiere ("orden de trabajo", "instalador", "Cerrada"...).
  Cambia en todas las pantallas y en el Excel.
- **Marca** (nombre, color, tipografía, encabezado, esquinas, logo) y rubro.
- **Suspender** una empresa (por ejemplo si deja de pagar): nadie entra, se le corta la sesión a quien estaba
  adentro y los links de comprobantes dejan de abrir. Los datos quedan intactos.
- **Entrar como soporte** al panel de cualquier empresa (con una banda amarilla que lo avisa y botón para volver);
  lo que hagas queda en el historial como "(soporte)".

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
├── Program.cs                  arranque: SQLite, cookies de sesión, roles, migraciones, semilla, respaldos
├── Infra.cs                    tenant (empresa actual), validaciones, almacén de archivos, hora de Uruguay, claves
├── Configuracion.cs            campos propios y vocabulario: validación y lectura
├── Respaldos.cs                respaldo diario de cada base + ZIP por empresa
├── Datos/
│   ├── Central.cs              base central: Empresa (marca, módulos, campos, vocabulario), Cuenta, SuperAdmin
│   ├── Modelos.cs              Usuario, Cliente, Entrega, Foto, Movimiento (historial) — van en la base de cada empresa
│   ├── AppDb.cs                EF Core de la base de una empresa
│   ├── FabricaDb.cs            abre la base de la empresa del usuario logueado (y la migra la primera vez)
│   └── Semilla.cs              datos de prueba
├── Migraciones/                Central/ y Empresa/ (dotnet ef migrations add ... --context CentralDb | AppDb)
├── Endpoints/
│   ├── AuthEndpoints.cs        /api/auth: login, registro de empresa, logout, yo, cambio de clave
│   ├── AdminEndpoints.cs       /api/entregas, /api/tablero, /api/choferes, /api/clientes   (rol Admin)
│   ├── ChoferEndpoints.cs      /api/chofer/entregas, cerrar con firma/foto                 (rol Chofer)
│   ├── ComprobanteEndpoints.cs /api/comprobantes/{token}, fotos, firma, logo               (público)
│   ├── EmpresaEndpoints.cs     /api/empresa (marca), ficha de cliente, fotos, exportar Excel
│   ├── ImportarHistorial.cs    /api/importar/historial: planilla vieja → clientes y visitas
│   └── SuperEndpoints.cs       /api/super: empresas, configuración, soporte, respaldo      (rol Super)
└── wwwroot/                    pantallas en HTML + JS sin frameworks ni build
    ├── index.html              login y alta de empresa
    ├── panel.html              panel del dueño
    ├── chofer.html             app del chofer
    ├── comprobante.html        comprobante público
    └── super.html              panel del súper administrador
tests/Entregas.Tests/           tests de integración con WebApplicationFactory
```

Decisiones de diseño:
- **Una base SQLite por empresa** (`FabricaDb` abre la de la empresa del usuario logueado). Una consulta mal
  escrita no puede traer datos de otra empresa porque esos datos no están en ese archivo. Igual se mantiene el
  filtro global por `EmpresaId` como segunda barrera. El link público del comprobante lleva `<empresa>-<token>`.
- **El login pasa por la base central** (`Cuentas`: email → empresa y usuario), por eso un email no se puede
  repetir entre empresas. En cada request se revisa que la empresa siga activa y el usuario también.
- **Contraseñas** con el `PasswordHasher` de ASP.NET Identity (PBKDF2). Sesión con cookie `HttpOnly` +
  `SameSite=Strict`.
- **Fotos y firmas** en disco (`datos/empresas/<empresa>/archivos/`), con nombre único: si una entrega se corrige,
  la firma original no se pisa.
- **Historial que no se edita**: cada cambio importante de una entrega agrega un `Movimiento`; ninguna pantalla
  ni endpoint los modifica.
- **Errores de validación** como excepción (`ValidacionException`) que un middleware convierte en 400 con el
  mensaje para el usuario: los endpoints quedan cortos y todos responden igual.
- **Hora de Uruguay** siempre, aunque el servidor esté en otra zona.
- **Migraciones de EF Core**: al cambiar el modelo, `dotnet ef migrations add <Nombre> --context AppDb
  --output-dir Migraciones/Empresa` (o `CentralDb` → `Migraciones/Central`). Cada base se pone al día sola.

## Qué falta para salir a producción

1. **Publicarlo**: el kit ya está listo y probado en [`despliegue/`](despliegue/README.md) (VPS Ubuntu con HTTPS
   automático, servicio, respaldo a la nube cifrado, actualizaciones con vuelta atrás). Falta correrlo en el VPS.
2. **Copiar los respaldos fuera del servidor**: sincronizar `datos/respaldos` y `datos/empresas/*/archivos` con
   la nube (rclone con un cron, por ejemplo). El respaldo diario ya se genera solo.
3. **App instalable (PWA)**: que la app del chofer abra aunque el celular arranque sin señal. Hoy ya guarda las
   entregas sin señal, pero la página se tiene que haber abierto con conexión.
4. **Recuperar contraseña por email** (hoy la resetea el dueño desde el panel).
5. **Control de abonos** (sin pagos online): el cobro es por transferencia y factura. Activa/suspendida ya está;
   falta anotar la fecha de vencimiento y un aviso unos días antes.
6. **Reporte mensual** armado (el Excel ya se exporta).
7. Marca por subdominio (`araujo.tuapp.uy`) para que también la pantalla de login salga con su logo.
8. Términos de uso y política de privacidad, y registro de las bases de datos ante la URCDP (Ley 18.331).

## Prueba y producción

Cada empresa tiene **dos bases separadas**: la de prueba (las semanas gratis) y la de producción.

- Toda empresa nueva arranca **en prueba** por 28 días y trabaja contra `datos/prueba/empresas/<carpeta>/`. Arriba
  de cada pantalla ve el aviso "Período de prueba hasta …".
- Desde el panel de súper administrador (**Configurar → Acciones**) se extiende la fecha o se aprieta **Pasar a
  producción**. Ahí se elige qué se lleva: usuarios, clientes e historial importado (lo normal), todo, o solo los
  usuarios. Se crea la base real en `datos/empresas/<carpeta>/` y la empresa la usa al instante, sin volver a
  loguearse. La base de prueba queda guardada.
- Las carpetas se configuran en `Datos:Carpeta` (producción) y `Datos:CarpetaPrueba` (prueba; puede ser otro disco).
- Las empresas creadas antes de esto quedaron en producción.

Se usa desde el navegador (PC o celular), sin instalar nada. En el celular se puede "Agregar a pantalla de inicio".
La guía para mandarle a la empresa está en [`manual/`](manual/).

## Web de gestión (solo para el súper administrador)

`gestion.html` es la pantalla de inicio del súper administrador:
- **Grilla de empresas:** estado (prueba con días restantes o vencida, producción, suspendida), cuánto hace que son
  clientes, mensualidad, si están al día o cuántos meses deben, último pago, uso de los últimos 30 días y
  mensajes sin responder.
- **Arriba:** totales (en producción, en prueba, ingreso mensual, deudores, mensajes) y filtros.
- **Ficha de cada empresa:** contacto, mensualidad acordada y notas. Ahí también se anotan los pagos a mano (no hay
  cobros online) y se responden las consultas que la empresa manda desde **Ayuda** en su panel. La configuración
  técnica (módulos, marca, prueba y pase a producción) sigue en `super.html` ("Configuración").

En el servidor responde en **otra dirección** (`Gestion__Host`, por defecto `admin.<dominio>`). En la dirección
de las empresas no existe: ni las pantallas, ni la API, ni el login del súper administrador. En la PC, sin
`Gestion:Host`, responde en `localhost`.

### Prospectos (`prospectos.html`)
Pestaña de la gestión para la venta: todas las empresas a las que se les escribió, con su estado (por enviar,
contactado, respondió, propuesta, en prueba, cliente, dijo que no, rebotó, no contactar), el último contacto y la
fecha de seguimiento. **La app no manda correos:** "Armar mail en Gmail" abre el mail listo en tu Gmail, lo revisás
y lo mandás vos, y con "Ya lo mandé" queda contactado con seguimiento a 7 días. Se importa y exporta con el mismo
formato que `saas/ventas/prospectos.csv` (importar no duplica, actualiza por contacto, y nunca saca a nadie de
"no contactar").
