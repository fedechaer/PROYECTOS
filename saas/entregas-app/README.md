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

Para empezar de cero: borrá la carpeta `datos/`. Para arrancar **sin** datos de prueba: `Demo:Sembrar = false`
en `appsettings.json`.

Tests (10 pruebas de punta a punta contra la API real):

```bash
cd saas/entregas-app
dotnet test
```

## Qué hace

**Panel (dueño)**
- Reparto por día: alta manual (los clientes nuevos se crean solos), reasignar chofer, borrar pendientes.
- **Importar** pegando filas de Excel o subiendo CSV: `cliente; dirección; detalle; chofer`.
- Tablero: KPIs del día, avance por chofer, incidencias (parciales/rechazos con motivo), últimos 7 días.
- Choferes: alta con usuario y contraseña, dar de baja (le corta la sesión al instante).
- Se actualiza solo cada 30 s para ver lo que van cerrando los choferes.

**App del chofer (celular)**
- Lista de paradas del día en orden.
- Cierre: Entregado / Parcial / Rechazado → motivo → quién recibe → **firma en pantalla** → foto opcional
  (se achica en el celular para ahorrar datos) → guarda hora y GPS.
- Botón para mandar el comprobante por WhatsApp al teléfono del cliente.

**Comprobante público**: `/comprobante.html?t=<token>`. Se puede abrir sin login, imprimir o guardar como PDF.
El link usa un token aleatorio de 32 caracteres, no el número de entrega, para que no se pueda adivinar.

## Cómo está armado

```
src/Entregas.Api/
├── Program.cs                  arranque: SQLite, cookies de sesión, roles, semilla
├── Infra.cs                    tenant (empresa actual), almacén de archivos, hora de Uruguay, claves, DTO
├── Datos/
│   ├── Modelos.cs              Empresa, Usuario, Cliente, Entrega
│   ├── AppDb.cs                EF Core + filtro automático por empresa
│   └── Semilla.cs              datos de prueba
├── Endpoints/
│   ├── AuthEndpoints.cs        /api/auth: login, registro de empresa, logout, yo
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
- **Fotos y firmas** en disco (`datos/archivos/<empresa>/`). Solo se aceptan PNG/JPG/WebP de hasta 5 MB.
- **Hora de Uruguay** siempre, aunque el servidor esté en otra zona.
- `EnsureCreated` en vez de migraciones: alcanza para el MVP local. Antes de tener clientes reales, pasar a
  migraciones de EF.

## Qué falta para salir a producción

1. **Base de datos**: PostgreSQL y migraciones de EF Core (el código casi no cambia; es un proveedor).
2. **Archivos** en almacenamiento de objetos (S3 o similar) en vez de disco.
3. **Modo sin señal** para el chofer: PWA con cola local que sincroniza después (hoy necesita conexión al confirmar).
4. **HTTPS + dominio** y hosting (ej. Azure App Service, Railway, Fly.io).
5. **Límite de intentos de login** y recuperación de contraseña por email.
6. **Control de abonos** (sin pagos online): el cobro es por transferencia y factura; en el sistema solo marcar cada empresa como activa o suspendida y su fecha de vencimiento.
7. Términos de uso y política de privacidad, y registro de las bases de datos ante la URCDP (Ley 18.331).
