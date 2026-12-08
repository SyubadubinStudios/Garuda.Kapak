; Inno Setup Script for Garuda Kapak: Legenda Nusantara
; Created by Ariana Mischa Fadhila — Syubadubin Studios

#define MyAppName "Garuda Kapak - Legenda Nusantara"
#define MyAppVersion "1.0.2"
#define MyAppPublisher "Syubadubin Studios (Ariana Mischa Fadhila)"
#define MyAppURL "https://github.com/SyubadubinStudios/Garuda.Kapak"
#define MyAppExeName "GarudaKapak.Desktop.exe"

[Setup]
AppId={{8E9D44F1-6C77-4F4B-B212-2026A01F4D91}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
DefaultDirName={autopf}\SyubadubinStudios\GarudaKapak
DefaultGroupName={#MyAppName}
PrivilegesRequired=lowest
OutputDir=..\dist\releases
OutputBaseFilename=GarudaKapak-v{#MyAppVersion}-Setup-win-x64
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &Desktop shortcut"; GroupDescription: "Additional icons:"

[Files]
Source: "..\dist\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
