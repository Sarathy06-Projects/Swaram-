#define AppName "Svaram"
#define AppVersion "0.2.3"
#define AppPublisher "Svaram"
#define AppExeName "Svaram.Desktop.exe"

[Setup]
AppId={{B1EDE901-7B7B-40D2-A16E-76B24AA36E3F}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\Svaram
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=artifacts\installer
OutputBaseFilename=Svaram-Setup-{#AppVersion}-x64
UninstallDisplayIcon={app}\{#AppExeName}
WizardStyle=modern

[Files]
Source: "..\desktop\Svaram.Desktop\bin\Release\net10.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Svaram"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\Svaram"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Launch Svaram"; Flags: postinstall nowait skipifsilent
