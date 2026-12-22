#!/usr/bin/env bash
# Copia a la nube los respaldos diarios y los archivos (fotos, firmas, logos) de cada empresa.
# Lo corre solo un timer de systemd todos los días a las 04:30. Para probarlo a mano: sudo /opt/entregas/respaldo-nube.sh
#
# Configuración (una vez): sudo rclone config  → crear un remoto llamado "nube" (Google Drive, Backblaze B2, S3...).
# Para usar otro nombre o carpeta: REMOTO=otro:carpeta en /etc/entregas/respaldo-nube.env
set -euo pipefail

DATOS=/var/lib/entregas/datos
REMOTO="nube:entregas"
[[ -f /etc/entregas/respaldo-nube.env ]] && . /etc/entregas/respaldo-nube.env

if ! grep -qx "${REMOTO%%:*}:" <<<"$(rclone listremotes 2>/dev/null || true)"; then
  echo "$(date '+%F %T') rclone todavía no tiene el remoto '${REMOTO%%:*}': no copio nada (ver la guía, paso 5)."
  exit 0
fi

echo "$(date '+%F %T') copiando a $REMOTO"
# Respaldos: "copy" no borra en la nube lo que el servidor ya rotó (en la nube quedan más días).
rclone copy "$DATOS/respaldos" "$REMOTO/respaldos" --transfers 4 --checkers 8
# Archivos de cada empresa, sin las bases vivas (de esas va el respaldo consistente de arriba).
rclone copy "$DATOS/empresas" "$REMOTO/empresas" --exclude "*.db" --exclude "*.db-wal" --exclude "*.db-shm" --exclude "*.antes-de-restaurar-*"
echo "$(date '+%F %T') listo"
