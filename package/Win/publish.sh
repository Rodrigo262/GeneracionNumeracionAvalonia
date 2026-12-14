#!/bin/bash
# Publica artifacts/win-x64/GeneracionNumeracion.exe: un único .exe autocontenido (no necesita
# instalar .NET) para Windows 10 y 11 de 64 bits. En Windows 11 ARM se ejecuta con la emulación x64.
# Funciona desde macOS (Makefile) y desde Windows con Git Bash (GitHub Actions).
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
PROJECT="$ROOT/GeneracionNumeracionAvalonia/GeneracionNumeracionAvalonia.csproj"
OUT="$ROOT/artifacts/win-x64"
DOTNET="${DOTNET:-dotnet}"

rm -rf "$OUT"

# Sin PublishTrimmed: el recorte rompe librerías que usan reflexión (Avalonia, ClosedXML).
"$DOTNET" publish "$PROJECT" -c Release -r win-x64 --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:EnableCompressionInSingleFile=true \
    -p:DebugType=none \
    -o "$OUT"

echo "Ejecutable generado: $OUT/GeneracionNumeracion.exe"
