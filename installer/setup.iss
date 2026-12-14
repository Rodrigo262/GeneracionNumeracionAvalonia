; Instalador de Windows (Inno Setup 6.3 o posterior).
; Compilar tras package/Win/publish.sh:
;   ISCC /DAppVersion=1.1.0 installer\setup.iss
; El CI pasa la versión del .csproj; sin /DAppVersion se usa 0.0.0.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

#define AppName "Generador Numeración"
#define AppExe "GeneracionNumeracion.exe"

[Setup]
; AppId igual que en versiones anteriores para que el nuevo instalador actualice la instalación existente.
AppId=GeneracionNumeracion
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Artes Gráficas Díaz-Hellín
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\GeneracionNumeracion
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=output
OutputBaseFilename=GeneracionNumeracionSetup
SetupIconFile=..\GeneracionNumeracionAvalonia\Assets\counter.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; Windows 10 (1607 o posterior) y Windows 11, x64; en Windows 11 ARM se instala la versión x64 (emulada).
MinVersion=10.0.14393
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Cierra la app si está abierta durante una actualización.
CloseApplications=yes

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; El instalador anterior dejaba un ejecutable con otro nombre.
Type: files; Name: "{app}\GeneracionNumeracionAvalonia.exe"
Type: files; Name: "{app}\GeneracionNumeracion-*.exe"

[Files]
Source: "..\artifacts\win-x64\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
