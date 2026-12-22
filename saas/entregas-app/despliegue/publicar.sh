#!/usr/bin/env bash
# Compila la app y la sube al servidor (Linux, Mac o WSL). En Windows usá publicar.ps1.
#   ./publicar.sh root@IP-DEL-SERVIDOR               sube una versión nueva
#   ./publicar.sh root@IP-DEL-SERVIDOR --instalar [dominio]   la primera vez: prepara el servidor y sube la app
set -euo pipefail

SERVIDOR="${1:?Uso: ./publicar.sh usuario@servidor [--instalar [dominio]]}"
AQUI="$(cd "$(dirname "$0")" && pwd)"
PROYECTO="$AQUI/../src/Entregas.Api/Entregas.Api.csproj"
SELLO="$(date +%Y%m%d-%H%M%S)"
TMP="$(mktemp -d)"; trap 'rm -rf "$TMP"' EXIT

if [[ "${2:-}" == "--instalar" ]]; then
  echo "==> Copiando los scripts de instalación al servidor"
  ssh "$SERVIDOR" "mkdir -p ~/entregas-despliegue"
  scp -q "$AQUI"/{instalar.sh,actualizar.sh,restaurar.sh,respaldo-nube.sh,entregas.service,Caddyfile.plantilla} "$SERVIDOR:~/entregas-despliegue/"
  ssh -t "$SERVIDOR" "sudo bash ~/entregas-despliegue/instalar.sh ${3:-}"
fi

echo "==> Probando antes de publicar"
dotnet test "$AQUI/.." --nologo -v q
echo "==> Compilando"
dotnet publish "$PROYECTO" -c Release -r linux-x64 --self-contained false -o "$TMP/app" --nologo -v q
rm -rf "$TMP/app/datos" "$TMP/app"/*.pdb
tar -czf "$TMP/entregas-$SELLO.tar.gz" -C "$TMP/app" .
echo "==> Subiendo ($(du -h "$TMP/entregas-$SELLO.tar.gz" | cut -f1))"
scp -q "$TMP/entregas-$SELLO.tar.gz" "$SERVIDOR:/tmp/"
ssh -t "$SERVIDOR" "sudo /opt/entregas/actualizar.sh /tmp/entregas-$SELLO.tar.gz"
