# Kit de despliegue

Todo lo necesario para poner la app en un VPS (Contabo u otro) con HTTPS, respaldos y actualizaciones con vuelta
atrás automática. Está pensado para hacerlo **el día que se confirma el primer trial**, en unos 30 minutos.

| Archivo | Qué hace | Dónde corre |
|---|---|---|
| `publicar.ps1` | Prueba, compila y sube la app. Con `-Instalar` además prepara el servidor | Tu PC (Windows) |
| `publicar.sh` | Lo mismo para Linux, Mac o WSL | Tu PC |
| `instalar.sh` | Instala .NET 8, Caddy (HTTPS), rclone; crea usuario, carpetas, servicio y respaldo a la nube | Servidor, una vez |
| `actualizar.sh` | Respalda las bases, cambia de versión, chequea que ande y si no **vuelve sola a la anterior** | Servidor (lo llama publicar) |
| `restaurar.sh` | Vuelve **una** empresa a un respaldo diario, sin tocar las demás | Servidor, a mano |
| `respaldo-nube.sh` | Copia respaldos y fotos a la nube con rclone (todos los días 04:30) | Servidor, automático |
| `entregas.service` | Servicio de systemd (arranca solo, se reinicia si se cae, solo escribe en su carpeta) | Servidor |
| `Caddyfile.plantilla` | HTTPS automático + cabeceras de seguridad | Servidor |

## Costos

**Cero extra** si ya tenés el VPS: el HTTPS es gratis (Let's Encrypt) y al principio no hace falta dominio, se
usa uno gratuito con la IP del servidor (`203-0-113-10.sslip.io`). El dominio propio (`app.tuempresa.uy`) se
compra cuando haya un cliente pagando; cambiarlo después es un comando (ver paso 7).

## Antes de empezar (5 minutos)

1. **El VPS tiene que ser Ubuntu 22.04 o 24.04.** Fijate en el panel de Contabo. Con 1 vCPU y 2 GB de RAM sobra
   para varias empresas.
2. **Que no tenga otro sitio web andando** en los puertos 80/443. Si ya lo usás para otra cosa con nginx o
   apache, `instalar.sh` lo detecta y frena sin tocar nada: avisame y lo adaptamos a ese servidor web.
3. **Entrar por SSH desde tu PC** sin que te pida contraseña cada vez (en PowerShell):

   ```powershell
   ssh-keygen -t ed25519
   ```

   ```powershell
   type $env:USERPROFILE\.ssh\id_ed25519.pub | ssh root@IP-DEL-SERVIDOR "mkdir -p ~/.ssh && cat >> ~/.ssh/authorized_keys"
   ```

   Probá `ssh root@IP-DEL-SERVIDOR`: tiene que entrar directo.
4. Tener el repo en tu PC con el .NET 8 SDK (el mismo con el que ya lo corrés).

## 1. Instalar y publicar (la primera vez)

Desde PowerShell, en la carpeta `saas/entregas-app/despliegue`:

```powershell
.\publicar.ps1 -Servidor root@IP-DEL-SERVIDOR -Instalar
```

Si Windows no deja correr scripts:

```powershell
powershell -ExecutionPolicy Bypass -File .\publicar.ps1 -Servidor root@IP-DEL-SERVIDOR -Instalar
```

Qué pasa:
1. Copia los scripts al servidor y corre `instalar.sh`. Te pide **tu nombre, email y contraseña de súper
   administrador** (mínimo 12 caracteres). Quedan solo en el servidor, nunca en git.
2. Corre los tests en tu PC (si alguno falla, no sube nada).
3. Compila, sube y arranca la app. Cuando confirma que anda, **borra tu contraseña del archivo de
   configuración** (ya quedó cifrada en la base).

Al final te muestra la dirección: `https://203-0-113-10.sslip.io`. La primera visita puede tardar unos segundos
mientras Caddy saca el certificado.

En producción **no hay datos de prueba** y **nadie puede registrarse solo**: las empresas las creás vos.

## 2. Primer ingreso

1. Entrá con tu email de súper administrador → te lleva a `/super.html`.
2. **+ Nueva empresa**: nombre, rubro y el email/contraseña inicial de su administrador.
3. **Configurar**: logo, color, módulos, campos propios, vocabulario.
4. **Entrar** (modo soporte) para cargarle la planilla histórica y dejarle todo listo antes de pasarle el acceso.
5. Pasale el usuario y la contraseña inicial por un canal seguro (no por el mismo mail que el link) y pedile que
   la cambie.

## 3. Actualizar (cada versión nueva)

```powershell
.\publicar.ps1 -Servidor root@IP-DEL-SERVIDOR
```

Antes de cambiar respalda **todas** las bases en `datos/respaldos/_antes-de-actualizar/<fecha>/` (guarda las
últimas 10). Si la versión nueva no responde en 60 segundos, vuelve sola a la anterior y te muestra el error.
Guarda las últimas 5 versiones. Las sesiones abiertas no se cortan al actualizar.

## 4. Día a día en el servidor

```bash
journalctl -u entregas -f
```

```bash
systemctl status entregas
```

```bash
systemctl restart entregas
```

Dónde está cada cosa:

| Qué | Dónde |
|---|---|
| App (versión actual) | `/opt/entregas/actual` → `/opt/entregas/versiones/<fecha>` |
| Datos | `/var/lib/entregas/datos/` (`central.db`, `empresas/<empresa>/`, `claves/`) |
| Respaldos diarios (03:00, 14 días) | `/var/lib/entregas/datos/respaldos/<empresa>/AAAA-MM-DD.db` |
| Configuración | `/etc/entregas/entregas.env` (solo root) |

## 5. Copia de respaldos a la nube (recomendado antes del primer trial)

Los respaldos diarios ya se generan solos, pero si se rompe el VPS se pierden con él. Una vez configurado rclone,
todos los días a las 04:30 se copian los respaldos y las fotos de cada empresa.

**Cifralo**: son datos personales de los clientes de tus clientes (Ley 18.331). Con un remoto `crypt` de rclone
en la nube solo se ven archivos ilegibles. Ejemplo con Google Drive (15 GB gratis):

1. En el servidor: `sudo rclone config`
   - `n` (nuevo) → nombre `drive` → tipo `drive` → client_id y secret vacíos → scope `drive.file`
   - "Use auto config?" → **`n`**: te muestra un comando `rclone authorize "drive" "..."`.
2. En tu PC: instalá rclone (`winget install Rclone.Rclone`), corré ese comando, se abre el navegador, autorizás
   y te da un código que pegás en el servidor.
3. De nuevo en `sudo rclone config`: `n` → nombre **`nube`** → tipo `crypt` → remote `drive:entregas` →
   cifrar nombres: `standard` → contraseña: **generá una larga y guardala fuera del servidor** (gestor de
   contraseñas). Sin ella los respaldos no se pueden leer.
4. Probalo:

   ```bash
   sudo /opt/entregas/respaldo-nube.sh
   ```

Sirve cualquier nube que soporte rclone (Backblaze B2, S3, OneDrive...). Si la llamás distinto de `nube:entregas`,
poné `REMOTO=otro:carpeta` en `/etc/entregas/respaldo-nube.env`.

## 6. Restaurar una empresa

```bash
sudo /opt/entregas/restaurar.sh
```

lista empresas y fechas disponibles;

```bash
sudo /opt/entregas/restaurar.sh reparaciones-araujo 2027-01-15
```

vuelve esa empresa a ese día (pide confirmación, chequea que el respaldo esté sano y guarda la base actual al
lado). Las demás empresas no se tocan. Para traer un respaldo desde la nube: `rclone copy nube:entregas/respaldos/<empresa>/<fecha>.db /tmp/`
y pasarle la ruta del archivo en vez de la fecha.

## 7. Pasar a un dominio propio

1. Comprá el dominio y creá un registro **A** `app` → IP del servidor.
2. Esperá a que resuelva (`nslookup app.tudominio.uy`).
3. En el servidor:

   ```bash
   sudo bash ~/entregas-despliegue/instalar.sh app.tudominio.uy
   ```

   No toca datos ni configuración: solo cambia el dominio de Caddy. Los links de comprobantes viejos
   (`sslip.io`) dejan de abrir; avisale a las empresas.

## Seguridad

- La app escucha solo en `127.0.0.1:5080`; desde afuera solo se llega por Caddy (HTTPS).
- El servicio corre con un usuario sin permisos (`entregas`) que solo puede escribir en `/var/lib/entregas`.
- Cookie de sesión `Secure`, `HttpOnly`, `SameSite=Strict`; HSTS y cabeceras anti-clickjacking.
- Las claves que firman las sesiones se guardan en `datos/claves/`: entran en los respaldos de la carpeta. No las
  compartas.
- Recomendado (a mano, con cuidado de no quedarte afuera): una vez que entrás por SSH con clave, desactivar el
  login por contraseña (`PasswordAuthentication no` en `/etc/ssh/sshd_config`) y prender `ufw` con
  `ufw allow OpenSSH && ufw allow 80,443/tcp && ufw enable`.

## Problemas

| Síntoma | Qué hacer |
|---|---|
| `instalar.sh` dice que el puerto 80/443 está ocupado | Hay otro servidor web. No sigas; lo integramos a ese. |
| `No encontré aspnetcore-runtime-8.0` | Ubuntu muy viejo: reinstalá el VPS con 24.04 desde el panel de Contabo, o agregá el repositorio de Microsoft. |
| El navegador dice que el certificado no es válido | Esperá 1 minuto. Si sigue: `journalctl -u caddy -n 50` (el puerto 80 tiene que estar abierto para Let's Encrypt). |
| "La versión nueva no respondió" | Ya volvió a la anterior. El error está en el mensaje; mandámelo. |
| El celular no da el GPS | Tiene que entrar por `https://`. |
| Te olvidaste la contraseña de súper administrador | En el servidor: agregá `Super__Email=otro-email` y `Super__Clave=...` a `/etc/entregas/entregas.env` y `systemctl restart entregas`: crea un súper administrador nuevo. Después borrá la línea de la clave. |

## Checklist del día del trial

- [ ] VPS Ubuntu 22.04/24.04 y SSH con clave funcionando
- [ ] `publicar.ps1 -Instalar` terminó con "está andando"
- [ ] Entrás a `https://...` y a `/super.html`
- [ ] rclone configurado y `respaldo-nube.sh` copió algo
- [ ] Empresa creada, con logo, color, módulos y campos
- [ ] Planilla histórica importada (modo soporte)
- [ ] Técnicos creados; probaste un cierre desde un celular real (GPS, fotos, firma) y el comprobante por WhatsApp
- [ ] Acceso entregado y fecha de fin del trial anotada
