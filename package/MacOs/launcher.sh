#!/bin/sh
# Ejecutable principal del .app: arranca la versión nativa para la CPU del Mac.
DIR="$(cd "$(dirname "$0")" && pwd)"

# hw.optional.arm64 vale 1 en Apple Silicon, aunque este script corra bajo Rosetta.
if [ "$(sysctl -n hw.optional.arm64 2>/dev/null)" = "1" ]; then
    exec "$DIR/GeneracionNumeracion-arm64" "$@"
else
    exec "$DIR/GeneracionNumeracion-x64" "$@"
fi
