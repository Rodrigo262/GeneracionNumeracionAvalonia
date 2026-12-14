#!/bin/bash
# Genera artifacts/GeneracionNumeracion-<versión>-<hash>.pkg: un .app universal (Apple Silicon + Intel).
#
# .NET no puede crear un único binario universal autocontenido, así que el .app lleva los dos
# ejecutables (arm64 y x64) y un pequeño lanzador que arranca el de la arquitectura del Mac.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
PROJECT="$ROOT/GeneracionNumeracionAvalonia/GeneracionNumeracionAvalonia.csproj"
PACKAGE_DIR="$ROOT/package/MacOs"
OUT="$ROOT/artifacts"
STAGE="$OUT/macos"
APP="$STAGE/root/GeneracionNumeracion.app"
BUNDLE_ID="com.rodrigo.GeneradorNumeracion"
DOTNET="${DOTNET:-dotnet}"

VERSION="$("$DOTNET" msbuild "$PROJECT" -getProperty:Version)"
HASH="$(git -C "$ROOT" rev-parse --short HEAD)"
echo "Versión $VERSION ($HASH)"

rm -rf "$STAGE"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

for RID in osx-arm64 osx-x64; do
    "$DOTNET" publish "$PROJECT" -c Release -r "$RID" --self-contained true \
        -p:PublishSingleFile=true \
        -p:IncludeNativeLibrariesForSelfExtract=true \
        -p:EnableCompressionInSingleFile=true \
        -p:DebugType=none \
        -o "$STAGE/publish/$RID"
    cp "$STAGE/publish/$RID/GeneracionNumeracion" "$APP/Contents/MacOS/GeneracionNumeracion-${RID#osx-}"
done

cp "$PACKAGE_DIR/launcher.sh" "$APP/Contents/MacOS/GeneracionNumeracion"
chmod +x "$APP/Contents/MacOS/"*
cp "$PACKAGE_DIR/Info.plist" "$APP/Contents/Info.plist"
cp "$PACKAGE_DIR/Counter.icns" "$APP/Contents/Resources/"
/usr/libexec/PlistBuddy -c "Set :CFBundleShortVersionString $VERSION" "$APP/Contents/Info.plist"
/usr/libexec/PlistBuddy -c "Set :CFBundleVersion $VERSION" "$APP/Contents/Info.plist"

# Quita atributos extendidos (cuarentena, etc.) para que no acaben en el .pkg como archivos ._*
xattr -cr "$APP"

# Firma ad hoc del bundle completo (obligatoria para ejecutar en Apple Silicon).
# No sustituye a una firma Developer ID: ver README, sección macOS.
codesign --force --deep --sign - "$APP"

# Sin esto, el instalador "reubica" la app si encuentra otra copia con el mismo
# identificador en el disco (por ejemplo, una compilación local) y no la instala en /Applications.
pkgbuild --analyze --root "$STAGE/root" "$STAGE/component.plist"
/usr/libexec/PlistBuddy -c "Set :0:BundleIsRelocatable false" "$STAGE/component.plist"

PKG="$OUT/GeneracionNumeracion-$VERSION-$HASH.pkg"
pkgbuild --root "$STAGE/root" \
    --component-plist "$STAGE/component.plist" \
    --install-location /Applications \
    --identifier "$BUNDLE_ID" \
    --version "$VERSION" \
    "$PKG"

echo "Paquete generado: $PKG"
