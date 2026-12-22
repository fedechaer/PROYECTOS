#!/usr/bin/env bash
# Vuelve la base de UNA empresa (o la central) a un respaldo. Las demás empresas no se tocan.
#   sudo /opt/entregas/restaurar.sh                       lista empresas y respaldos
#   sudo /opt/entregas/restaurar.sh <empresa> <AAAA-MM-DD>   restaura ese día ("_central" para la base central)
#   sudo /opt/entregas/restaurar.sh <empresa> /ruta/al/archivo.db
# La base que había queda guardada al lado como datos.db.antes-de-restaurar-<fecha>.
set -euo pipefail

DATOS=/var/lib/entregas/datos
[[ $EUID -eq 0 ]] || { echo "Correlo como root" >&2; exit 1; }

if [[ $# -lt 2 ]]; then
  echo "Respaldos diarios disponibles:"
  for d in "$DATOS"/respaldos/*/; do
    [[ -d "$d" ]] || continue
    nombre="$(basename "$d")"
    [[ "$nombre" == _antes-de-actualizar ]] && continue
    printf '  %-28s %s\n' "$nombre" "$(ls -1 "$d" 2>/dev/null | sed 's/\.db$//' | sort | tr '\n' ' ')"
  done
  echo
  echo "Uso: sudo $0 <empresa> <AAAA-MM-DD>"
  exit 0
fi

EMPRESA="$1"; ORIGEN="$2"
[[ "$EMPRESA" =~ ^[a-z0-9_-]+$ ]] || { echo "Nombre de empresa inválido" >&2; exit 1; }
[[ -f "$ORIGEN" ]] || ORIGEN="$DATOS/respaldos/$EMPRESA/$ORIGEN.db"
[[ -f "$ORIGEN" ]] || { echo "No encontré el respaldo $ORIGEN" >&2; exit 1; }
if [[ "$EMPRESA" == "_central" ]]; then DESTINO="$DATOS/central.db"; else DESTINO="$DATOS/empresas/$EMPRESA/datos.db"; fi
[[ -d "$(dirname "$DESTINO")" ]] || { echo "No existe la empresa $EMPRESA" >&2; exit 1; }
[[ "$(sqlite3 "$ORIGEN" 'PRAGMA integrity_check;')" == "ok" ]] || { echo "El respaldo está dañado: no lo uso" >&2; exit 1; }

read -rp "Voy a volver '$EMPRESA' a $(basename "$ORIGEN"). Lo cargado después se pierde (queda guardada la base actual). ¿Sigo? [s/N] " r
[[ "$r" =~ ^[sS]$ ]] || exit 0

systemctl stop entregas
SELLO="$(date +%Y%m%d-%H%M%S)"
if [[ -f "$DESTINO" ]]; then
  sqlite3 "$DESTINO" "PRAGMA wal_checkpoint(TRUNCATE);" >/dev/null 2>&1 || true
  mv "$DESTINO" "$DESTINO.antes-de-restaurar-$SELLO"
fi
rm -f "$DESTINO-wal" "$DESTINO-shm"
cp "$ORIGEN" "$DESTINO"
chown entregas:entregas "$DESTINO"
systemctl start entregas
echo "Listo. La base anterior quedó en $DESTINO.antes-de-restaurar-$SELLO"
echo "Ojo: las fotos subidas después del respaldo siguen en la carpeta archivos/, solo que la base ya no las nombra."
