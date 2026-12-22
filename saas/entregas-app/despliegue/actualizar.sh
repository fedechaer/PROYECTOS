#!/usr/bin/env bash
# Pone en marcha una versión nueva de la app (lo llama publicar.ps1 / publicar.sh; no hace falta correrlo a mano).
#   sudo /opt/entregas/actualizar.sh /tmp/entregas-AAAAMMDD-HHMMSS.tar.gz
# Antes de cambiar: respalda todas las bases. Si la versión nueva no arranca en 60 segundos, vuelve sola a la anterior.
set -euo pipefail

PAQUETE="${1:?Falta el paquete .tar.gz}"
APP=/opt/entregas
DATOS=/var/lib/entregas/datos
ENV=/etc/entregas/entregas.env
SELLO="$(date +%Y%m%d-%H%M%S)"
NUEVA="$APP/versiones/$SELLO"

paso() { printf '\033[1;32m==> %s\033[0m\n' "$*"; }
[[ $EUID -eq 0 ]] || { echo "Correlo como root" >&2; exit 1; }
[[ -f "$PAQUETE" ]] || { echo "No existe $PAQUETE" >&2; exit 1; }

paso "Descomprimiendo la versión $SELLO"
mkdir -p "$NUEVA"
tar -xzf "$PAQUETE" -C "$NUEVA"
[[ -f "$NUEVA/Entregas.Api.dll" ]] || { echo "El paquete no tiene Entregas.Api.dll" >&2; rm -rf "$NUEVA"; exit 1; }
chown -R root:root "$NUEVA"; chmod -R go-w "$NUEVA"
rm -f "$PAQUETE"

# Respaldo de todas las bases antes de que la versión nueva aplique sus migraciones.
if [[ -f "$DATOS/central.db" ]]; then
  paso "Respaldando las bases antes de actualizar"
  DEST="$DATOS/respaldos/_antes-de-actualizar/$SELLO"
  mkdir -p "$DEST"
  sqlite3 "$DATOS/central.db" ".backup '$DEST/central.db'"
  for db in "$DATOS"/empresas/*/datos.db; do
    [[ -f "$db" ]] || continue
    sqlite3 "$db" ".backup '$DEST/$(basename "$(dirname "$db")").db'"
  done
  chown -R entregas:entregas "$DATOS/respaldos"
  # Se guardan los últimos 10.
  ls -1d "$DATOS"/respaldos/_antes-de-actualizar/*/ 2>/dev/null | sort | head -n -10 | xargs -r rm -rf
fi

ANTERIOR="$(readlink -f "$APP/actual" 2>/dev/null || true)"
paso "Cambiando a la versión nueva"
ln -sfn "$NUEVA" "$APP/actual.tmp" && mv -Tf "$APP/actual.tmp" "$APP/actual"
systemctl restart entregas

esta_viva() {
  for _ in $(seq 1 30); do
    sleep 2
    curl -fsS -m 3 http://127.0.0.1:5080/salud >/dev/null 2>&1 && return 0
  done
  return 1
}

if esta_viva; then
  paso "La versión $SELLO está andando"
  # El súper administrador ya quedó creado en la base: la contraseña no tiene por qué seguir en el archivo.
  if grep -q '^Super__Clave=' "$ENV" 2>/dev/null; then
    sed -i '/^Super__Clave=/d' "$ENV"
    echo "Borré la contraseña del súper administrador de $ENV (ya está guardada, cifrada, en la base)."
  fi
  # Se guardan las últimas 5 versiones para poder volver atrás.
  ls -1d "$APP"/versiones/*/ | sort | head -n -5 | xargs -r rm -rf
  exit 0
fi

echo "La versión nueva no respondió. Últimas líneas del registro:" >&2
journalctl -u entregas -n 40 --no-pager >&2 || true
if [[ -n "$ANTERIOR" && -d "$ANTERIOR" ]]; then
  echo "Volviendo a la versión anterior ($(basename "$ANTERIOR"))..." >&2
  ln -sfn "$ANTERIOR" "$APP/actual.tmp" && mv -Tf "$APP/actual.tmp" "$APP/actual"
  systemctl restart entregas
  rm -rf "$NUEVA"
  esta_viva && echo "La versión anterior quedó andando. Si la nueva llegó a cambiar las bases, están respaldadas en $DATOS/respaldos/_antes-de-actualizar/$SELLO" >&2
fi
exit 1
