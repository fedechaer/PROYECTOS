"""Filtro de emails antes de armar borradores.

Uso:
    python3 verificar_emails.py info@empresa.com.uy otro@dominio.uy
    python3 verificar_emails.py --csv prospectos.csv      # revisa los que están en 'borrador' con canal email

Para cada dirección dice:
    OK        el dominio tiene servidor de correo (registro MX)
    SIN_MX    el dominio existe pero no recibe correo  -> no mandar, buscar WhatsApp
    NO_EXISTE el dominio no existe                     -> no mandar
    GRATUITO  gmail/hotmail/etc.: el dominio recibe correo, la casilla no se puede comprobar
    MAL       la dirección está mal escrita

Limitación: un MX válido no garantiza que la casilla exista (así rebotaron
info@electricistas.com.uy y contacto@sanitariayaamontevideo.com.uy si su dominio
tenía MX). Para eso está la regla del kit: solo usar emails visibles en la
página de contacto del propio sitio, y revisar rebotes a los 5 minutos de enviar.

Consulta DNS por HTTPS a dns.google (el host tiene que estar permitido en la red).
"""
import csv
import json
import re
import sys
import urllib.parse
import urllib.request

GRATUITOS = {"gmail.com", "hotmail.com", "outlook.com", "live.com", "yahoo.com",
             "yahoo.com.ar", "adinet.com.uy", "icloud.com", "hotmail.es", "outlook.es"}
PATRON = re.compile(r"^[A-Za-z0-9._%+-]+@([A-Za-z0-9-]+\.)+[A-Za-z]{2,}$")


def consultar(nombre: str, tipo: str) -> dict:
    url = "https://dns.google/resolve?" + urllib.parse.urlencode({"name": nombre, "type": tipo})
    with urllib.request.urlopen(url, timeout=10) as r:
        return json.load(r)


def verificar(email: str) -> tuple[str, str]:
    email = email.strip()
    if not PATRON.match(email):
        return "MAL", "formato inválido"
    dominio = email.split("@", 1)[1].lower()
    if dominio in GRATUITOS:
        return "GRATUITO", "no se puede comprobar la casilla"
    try:
        mx = consultar(dominio, "MX")
    except Exception as e:  # red bloqueada, timeout
        return "SIN_DATO", f"no se pudo consultar DNS ({type(e).__name__})"
    if mx.get("Status") == 3:
        return "NO_EXISTE", "el dominio no existe"
    respuestas = [a["data"] for a in mx.get("Answer", []) if a.get("type") == 15]
    if respuestas:
        return "OK", ", ".join(sorted(respuestas))[:80]
    return "SIN_MX", "el dominio no tiene servidor de correo"


def desde_csv(ruta: str) -> list[tuple[str, str]]:
    with open(ruta, encoding="utf-8") as f:
        filas = csv.DictReader(f, delimiter=";")
        return [(r["empresa"], r["contacto_publico"]) for r in filas
                if r["estado"] == "borrador" and "@" in r["contacto_publico"]]


def main(args: list[str]) -> int:
    if args[:1] == ["--csv"]:
        items = desde_csv(args[1] if len(args) > 1 else "prospectos.csv")
    else:
        items = [("", a) for a in args]
    malos = 0
    for empresa, email in items:
        estado, detalle = verificar(email)
        if estado in ("MAL", "NO_EXISTE", "SIN_MX"):
            malos += 1
        print(f"{estado:9} {email:45} {empresa} {detalle}")
    return 1 if malos else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
