#define AppName "WinIsland"
#define AppVersion "0.1.0"
#define AppPublisher "WinIsland"
#define AppExeName "WinIsland.exe"
#define SourceDir "..\\artifacts\\WinIsland"

[Setup]
AppId={{B1A2F1D4-2A31-4A9D-9F1A-5A6E7C8D9B10}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\\Programs\\WinIsland
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\\artifacts
OutputBaseFilename=WinIsland-Setup
SetupIconFile=
UninstallDisplayIcon={app}\\{#AppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Дополнительные ярлыки:"; Flags: unchecked

[Files]
Source: "{#SourceDir}\\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\\WinIsland"; Filename: "{app}\\{#AppExeName}"
Name: "{autodesktop}\\WinIsland"; Filename: "{app}\\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\\{#AppExeName}"; Description: "Запустить WinIsland"; Flags: postinstall nowait skipifsilent
