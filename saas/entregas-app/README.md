# Entregas: remito digital (SaaS B2B)

Sistema para distribuidoras y fleteros chicos. El dueño carga el reparto del día, el chofer lo cierra desde el
celular con **firma, foto, hora y ubicación**, y el cliente recibe el **comprobante por WhatsApp**.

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

| Usuario | Rol | Qué ve |
|---|---|---|
| `admin@demo.uy` | Dueño / despacho | Panel: reparto, tablero, incidencias, choferes, importar |
| `martin@demo.uy`, `lucia@demo.uy`, `diego@demo.uy` | Chofer | App del celular: sus paradas y el cierre con firma |

Para probar el celular desde la PC: F12 → modo dispositivo, o abrí dos navegadores (uno admin y otro chofer).
Para probarlo **en tu celular de verdad** en la misma red WiFi: `dotnet run --urls http://0.0.0.0:5080` y entrá a
`http://IP-DE-TU-PC:5080`. La ubicación GPS solo la da el navegador en `https` o en `localhost`; por WiFi la
entrega se guarda igual, sin coordenadas.

Para empezar de cero: borrá la carpeta `datos/`. **Si ya lo habías corrido con una versión anterior, borrala**:
la base se crea sola pero todavía no se actualiza sola cuando cambia la estructura (ver "Qué falta"). Para arrancar **sin** datos de prueba: `Demo:Sembrar = false`
en `appsettings.json`.

Tests (18 pruebas de punta a punta contra la API real):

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
│   └── ComprobanteEndpoints.cs /api/comprobantes/{token}                                   (público)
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

1. **Publicarlo**: hosting con HTTPS y dominio (Azure App Service, Railway o Fly.io). Sin HTTPS el celular no
   da el GPS.
2. **Base de datos**: PostgreSQL + **migraciones de EF Core** (hoy se usa `EnsureCreated`, que no actualiza una
   base existente) + **respaldo diario**.
3. **Archivos** en almacenamiento de objetos (S3 o similar) en vez de disco.
4. **App instalable (PWA)**: que la app del chofer abra aunque el celular arranque sin señal. Hoy ya guarda las
   entregas sin señal, pero la página se tiene que haber abierto con conexión.
5. **Recuperar contraseña por email** (hoy la resetea el dueño desde el panel).
6. **Control de abonos** (sin pagos online): el cobro es por transferencia y factura; en el sistema solo marcar
   cada empresa como activa o suspendida y su fecha de vencimiento.
7. **Exportar a Excel** y reporte mensual.
8. Términos de uso y política de privacidad, y registro de las bases de datos ante la URCDP (Ley 18.331).
