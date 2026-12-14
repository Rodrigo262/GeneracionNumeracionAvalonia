![Estado del último GitHub Action](https://github.com/Rodrigo262/GeneracionNumeracionAvalonia/workflows/Build%20and%20Package/badge.svg)

# Generación Numeración

Aplicación de escritorio (Avalonia UI 11 y .NET 11) que usa Artes Gráficas Díaz-Hellín para generar
las bases de datos de numeración: reparte un rango de números (Inicio a Fin) entre varios numeradores
y lo guarda en Excel (`.xlsx`) o CSV (separado por `;`).

Ejemplo: del 1 al 100 con 2 numeradores salen dos columnas: 1–50 y 51–100.

## Requisitos para desarrollar

- SDK de .NET 11 (la versión mínima está fijada en `global.json`).
- macOS para generar el `.pkg`; Windows con [Inno Setup 6.3+](https://jrsoftware.org/isinfo.php) para el instalador `.exe`.

## Comandos

```bash
make restore    # restaurar paquetes
make build      # compilar
make test       # comprobar el formato y ejecutar los tests
make package    # .pkg de macOS y .exe portable de Windows, en artifacts/
make all        # todo lo anterior
```

Si el SDK no está en el `PATH`: `make test DOTNET=~/.dotnet/dotnet`.

## Versión

La única fuente de la versión es `<Version>` en
`GeneracionNumeracionAvalonia/GeneracionNumeracionAvalonia.csproj`. De ahí la leen el menú
Ayuda → Versión, el instalador de Windows y el `.pkg` de macOS.

## Instaladores

GitHub Actions genera los instaladores en cada push a `main`, en la pestaña *Actions* → *Artifacts*:

| Sistema | Archivo | Notas |
|---|---|---|
| Windows 10 (1607+) y 11, x64 | `GeneracionNumeracionSetup-<versión>-<commit>.exe` | Instalador. En Windows 11 ARM funciona con la emulación x64. |
| Windows | `GeneracionNumeracion-<versión>-<commit>.exe` | Versión portable, sin instalar. |
| macOS 14+ (Apple Silicon e Intel) | `GeneracionNumeracion-<versión>-<commit>.pkg` | Instala en `/Applications`. |

No hace falta instalar .NET: los ejecutables lo llevan incluido.

### Avisos de seguridad (la app no está firmada)

- **Windows**: SmartScreen puede mostrar «Windows protegió su PC». Pulsa *Más información* → *Ejecutar de todas formas*.
- **macOS**: al abrir el `.pkg` aparece «no se puede abrir porque Apple no puede comprobarlo». Ve a
  *Ajustes del Sistema* → *Privacidad y seguridad* y pulsa *Abrir igualmente*. Solo hace falta la primera vez.

Para quitar estos avisos hacen falta un certificado de firma de código para Windows y una cuenta de
Apple Developer (firma Developer ID y notarización).

## Registro

La app guarda un log diario en `Documentos/GeneradorNumeracion/` y conserva los 7 últimos días.

## Usado por

- Artes Gráficas Díaz-Hellín

## Autores

- [@Rodrigo262](https://www.github.com/Rodrigo262)
