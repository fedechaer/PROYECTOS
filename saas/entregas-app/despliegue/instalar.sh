#!/usr/bin/env bash
# Prepara un VPS Ubuntu (22.04 o 24.04) para la app: .NET, Caddy (HTTPS), usuario, carpetas, servicio y respaldos.
# Se corre UNA vez, como root, en el servidor:   sudo bash instalar.sh [dominio] [dominio-de-gestion]
# La web de gestión (solo para vos) queda en otra dirección: por defecto admin.<dominio>.
# Sin dominio usa uno gratis con la IP del servidor (ej: 203-0-113-10.sslip.io), también con HTTPS.
# Se puede volver a correr: no borra datos ni pisa la configuración existente.
set -euo pipefail

DOMINIO="${1:-}"
GESTION="${2:-}"
APP=/opt/entregas
DATOS=/var/lib/entregas/datos
CONF=/etc/entregas
AQUI="$(cd "$(dirname "$0")" && pwd)"

paso() { printf '\n\033[1;32m==> %s\033[0m\n' "$*"; }
error() { printf '\n\033[1;31mERROR: %s\033[0m\n' "$*" >&2; exit 1; }

[[ $EUID -eq 0 ]] || error "Correlo como root: sudo bash instalar.sh"
. /etc/os-release
[[ "${ID:-}" == "ubuntu" ]] || error "Este script es para Ubuntu (encontré: ${PRETTY_NAME:-desconocido})."

# ---------- Puertos: no pisar lo que ya esté andando en el VPS ----------
paso "Revisando que los puertos 80, 443 y 5080 estén libres"
for puerto in 80 443 5080; do
  uso="$(ss -Htlnp "sport = :$puerto" 2>/dev/null || true)"
  if [[ -n "$uso" && "$uso" != *caddy* && "$uso" != *dotnet* ]]; then
    error "El puerto $puerto ya lo usa otro programa:
$uso
Si en este VPS ya tenés otro sitio (nginx, apache...), no sigas: hay que agregar la app a ese servidor web en vez de instalar Caddy."
  fi
done

# ---------- Dominio ----------
if [[ -z "$DOMINIO" ]]; then
  IP="$(curl -fsS4 https://api.ipify.org || curl -fsS4 https://ifconfig.me || true)"
  [[ -n "$IP" ]] || error "No pude averiguar la IP pública. Pasá el dominio: sudo bash instalar.sh tu-dominio"
  DOMINIO="${IP//./-}.sslip.io"
fi
GESTION="${GESTION:-admin.$DOMINIO}"
paso "Dominio: $DOMINIO · gestión: $GESTION"

# ---------- Paquetes ----------
paso "Instalando .NET 8 (runtime de ASP.NET Core), Caddy, rclone y sqlite3"
export DEBIAN_FRONTEND=noninteractive
apt-get update -q
apt-get install -y -q debian-keyring debian-archive-keyring apt-transport-https curl gnupg ca-certificates sqlite3 rclone
apt-get install -y -q aspnetcore-runtime-8.0 \
  || error "No encontré aspnetcore-runtime-8.0 en los repositorios de Ubuntu ${VERSION_ID}. Ver la guía (sección Problemas)."
if ! command -v caddy >/dev/null; then
  curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/gpg.key' | gpg --dearmor -o /usr/share/keyrings/caddy-stable-archive-keyring.gpg
  curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/debian.deb.txt' > /etc/apt/sources.list.d/caddy-stable.list
  apt-get update -q
  apt-get install -y -q caddy
fi

# ---------- Usuario y carpetas ----------
paso "Usuario 'entregas' y carpetas"
id entregas >/dev/null 2>&1 || useradd --system --home-dir /var/lib/entregas --shell /usr/sbin/nologin entregas
install -d -o entregas -g entregas -m 750 /var/lib/entregas "$DATOS" /var/lib/entregas/prueba
install -d -o root -g root -m 755 "$APP" "$APP/versiones"
install -d -o root -g entregas -m 750 "$CONF"
install -m 755 "$AQUI/actualizar.sh" "$APP/actualizar.sh"
install -m 755 "$AQUI/restaurar.sh" "$APP/restaurar.sh"
install -m 755 "$AQUI/respaldo-nube.sh" "$APP/respaldo-nube.sh"

# ---------- Configuración (fuera del repositorio) ----------
if [[ ! -f "$CONF/entregas.env" ]]; then
  paso "Tu usuario de súper administrador (queda solo en este servidor)"
  read -rp "Tu nombre (así aparece en el historial cuando entrás como soporte): " SUPER_NOMBRE
  read -rp "Email: " SUPER_EMAIL
  while true; do
    read -rsp "Contraseña (mínimo 12 caracteres): " SUPER_CLAVE; echo
    [[ ${#SUPER_CLAVE} -ge 12 ]] && break
    echo "Muy corta, probá de nuevo."
  done
  umask 027
  cat > "$CONF/entregas.env" <<ENV
# Configuración de producción. NO subir a git.
Datos__Carpeta=$DATOS
Datos__CarpetaPrueba=/var/lib/entregas/prueba
Gestion__Host=$GESTION
Demo__Sembrar=false
Registro__Abierto=false
Super__Nombre=${SUPER_NOMBRE:-Soporte}
Super__Email=$SUPER_EMAIL
Super__Clave=$SUPER_CLAVE
ENV
  chown root:entregas "$CONF/entregas.env"
  chmod 640 "$CONF/entregas.env"
  unset SUPER_CLAVE
else
  echo "Ya existe $CONF/entregas.env: lo dejo como está."
fi

# ---------- Servicio y Caddy ----------
paso "Servicio de la app y HTTPS"
install -m 644 "$AQUI/entregas.service" /etc/systemd/system/entregas.service
systemctl daemon-reload
systemctl enable entregas >/dev/null
sed "s/__DOMINIO__/$DOMINIO/; s/__GESTION__/$GESTION/" "$AQUI/Caddyfile.plantilla" > /etc/caddy/Caddyfile
caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile >/dev/null
systemctl enable caddy >/dev/null
systemctl reload-or-restart caddy

# ---------- Copia de respaldos a la nube (se activa cuando configures rclone) ----------
# Todos los días a las 04:30 de Uruguay, después del respaldo de las 03:00 que hace la app (sin tocar la zona
# horaria del servidor). Mientras rclone no esté configurado, el script avisa y no hace nada.
cat > /etc/systemd/system/entregas-respaldo-nube.service <<'UNIT'
[Unit]
Description=Copia los respaldos de Entregas a la nube
[Service]
Type=oneshot
ExecStart=/opt/entregas/respaldo-nube.sh
UNIT
cat > /etc/systemd/system/entregas-respaldo-nube.timer <<'UNIT'
[Unit]
Description=Copia diaria de respaldos de Entregas a la nube
[Timer]
OnCalendar=*-*-* 04:30:00 America/Montevideo
Persistent=true
[Install]
WantedBy=timers.target
UNIT
systemctl daemon-reload
systemctl enable --now entregas-respaldo-nube.timer >/dev/null

# ---------- Firewall: solo si ya estaba activo (no lo prendo para no cortar otros servicios) ----------
if grep -q "Status: active" <<<"$(ufw status 2>/dev/null || true)"; then
  paso "Abriendo 80 y 443 en el firewall"
  ufw allow 80/tcp >/dev/null; ufw allow 443/tcp >/dev/null
fi

paso "Listo"
cat <<FIN
Servidor preparado para https://$DOMINIO (empresas) y https://$GESTION (tu gestión)
Si usás dominio propio, el DNS de $GESTION tiene que apuntar a este servidor igual que $DOMINIO.

Falta subir la app. Desde TU computadora (carpeta saas/entregas-app/despliegue):
  Windows:   .\\publicar.ps1 -Servidor root@IP-DEL-SERVIDOR
  Linux/Mac: ./publicar.sh root@IP-DEL-SERVIDOR

Comandos útiles en el servidor:
  journalctl -u entregas -f          ver lo que pasa en la app
  systemctl restart entregas         reiniciar la app
  /opt/entregas/restaurar.sh         volver una empresa a un respaldo
FIN
