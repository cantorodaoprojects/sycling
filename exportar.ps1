# Genera build\SYCLING.exe con sus datos
$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force build | Out-Null
godot --headless --path game --export-release "Windows Desktop" ..\build\SYCLING.exe | Out-Host
if (-not (Test-Path build\SYCLING.exe)) { throw "No se ha generado el ejecutable." }
Copy-Item -Recurse -Force data build
Write-Host "Listo: build\SYCLING.exe"
