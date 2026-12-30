; Instalador de Gestión de Antimicrobianos (Inno Setup 6)
; Antes de compilar este archivo, ejecuta CrearInstalador.bat o el comando dotnet publish que contiene.
[Setup]
AppId={{7C1B6F2A-4D3E-4A8B-9E51-2B6D0C9A7F14}
AppName=Gestión de Antimicrobianos
AppVersion=2.11.1
AppPublisher=Brandon Goldberg
DefaultDirName=C:\Gestion de Antimicrobianos
DefaultGroupName=Gestión de Antimicrobianos
OutputDir=Salida
OutputBaseFilename=Instalar_Antimicrobianos_2.11.1
SetupIconFile=favicon.ico
UninstallDisplayIcon={app}\Antibioticos.exe
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
CloseApplications=yes
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Dirs]
; La base de datos vive aquí: los usuarios necesitan poder escribir
Name: "{app}"; Permissions: users-modify; Flags: uninsneveruninstall

[Files]
; Nunca se copian bases de datos: así no se sobrescriben tus registros
Source: "publicado\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.db,*.db-wal,*.db-shm,*.pdb"

[Tasks]
Name: "escritorio"; Description: "Crear acceso directo en el escritorio"

[Icons]
Name: "{group}\Gestión de Antimicrobianos"; Filename: "{app}\Antibioticos.exe"
Name: "{autodesktop}\Gestión de Antimicrobianos"; Filename: "{app}\Antibioticos.exe"; Tasks: escritorio

[Run]
Filename: "{app}\Antibioticos.exe"; Description: "Abrir el programa"; Flags: nowait postinstall skipifsilent
