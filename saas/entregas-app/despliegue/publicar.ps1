<#
  Compila la app y la sube al servidor, desde Windows (PowerShell). Usa ssh, scp y tar, que ya vienen con Windows 10/11.

  La primera vez (prepara el servidor y sube la app):
    .\publicar.ps1 -Servidor root@IP-DEL-SERVIDOR -Instalar
    .\publicar.ps1 -Servidor root@IP-DEL-SERVIDOR -Instalar -Dominio app.tudominio.uy

  Cada vez que haya una versión nueva:
    .\publicar.ps1 -Servidor root@IP-DEL-SERVIDOR

  Si PowerShell no deja correr scripts:  powershell -ExecutionPolicy Bypass -File .\publicar.ps1 -Servidor ...
#>
param(
  [Parameter(Mandatory = $true)][string]$Servidor,
  [switch]$Instalar,
  [string]$Dominio = "",
  [switch]$SinTests
)
$ErrorActionPreference = "Stop"
$aqui = $PSScriptRoot
$proyecto = Join-Path $aqui "..\src\Entregas.Api\Entregas.Api.csproj"
$sello = Get-Date -Format "yyyyMMdd-HHmmss"
$tmp = Join-Path ([IO.Path]::GetTempPath()) "entregas-$sello"
New-Item -ItemType Directory -Path $tmp | Out-Null

function Correr([string]$exe, [string[]]$argumentos) {
  & $exe @argumentos
  if ($LASTEXITCODE -ne 0) { throw "Falló: $exe $($argumentos -join ' ')" }
}

try {
  if ($Instalar) {
    Write-Host "==> Copiando los scripts de instalación al servidor" -ForegroundColor Green
    Correr ssh @($Servidor, "mkdir -p ~/entregas-despliegue")
    $archivos = "instalar.sh", "actualizar.sh", "restaurar.sh", "respaldo-nube.sh", "entregas.service", "Caddyfile.plantilla" |
      ForEach-Object { Join-Path $aqui $_ }
    # Los .sh tienen que llegar con saltos de línea de Linux aunque git los haya convertido en Windows.
    foreach ($a in $archivos) {
      $destino = Join-Path $tmp (Split-Path $a -Leaf)
      $texto = [IO.File]::ReadAllText($a) -replace "`r`n", "`n"
      [IO.File]::WriteAllText($destino, $texto, (New-Object Text.UTF8Encoding $false))
    }
    Correr scp (@("-q") + ($archivos | ForEach-Object { Join-Path $tmp (Split-Path $_ -Leaf) }) + @("${Servidor}:~/entregas-despliegue/"))
    Correr ssh @("-t", $Servidor, "sudo bash ~/entregas-despliegue/instalar.sh $Dominio")
  }

  if (-not $SinTests) {
    Write-Host "==> Probando antes de publicar" -ForegroundColor Green
    Correr dotnet @("test", (Join-Path $aqui ".."), "--nologo", "-v", "q")
  }
  Write-Host "==> Compilando" -ForegroundColor Green
  $salida = Join-Path $tmp "app"
  Correr dotnet @("publish", $proyecto, "-c", "Release", "-r", "linux-x64", "--self-contained", "false", "-o", $salida, "--nologo", "-v", "q")
  Remove-Item -Recurse -Force (Join-Path $salida "datos") -ErrorAction SilentlyContinue
  Get-ChildItem $salida -Filter *.pdb | Remove-Item

  $paquete = Join-Path $tmp "entregas-$sello.tar.gz"
  Correr tar @("-czf", $paquete, "-C", $salida, ".")
  Write-Host ("==> Subiendo ({0:N1} MB)" -f ((Get-Item $paquete).Length / 1MB)) -ForegroundColor Green
  Correr scp @("-q", $paquete, "${Servidor}:/tmp/")
  Correr ssh @("-t", $Servidor, "sudo /opt/entregas/actualizar.sh /tmp/entregas-$sello.tar.gz")
}
finally {
  Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
}
