#define MyAppName "StockManager LAN Client"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "IEP EULMA"
#define MyAppExeName "StockManager.Client.WinForms.exe"

[Setup]
AppId={{3B10D6F6-7829-4F8B-9F9F-2B12AB1B7A10}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\StockManagerLanClient
DefaultGroupName=StockManager LAN Client
OutputDir=output
OutputBaseFilename=StockManagerLanClientSetup
Compression=lzma
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"

[Files]
Source: "..\src\StockManager.Client.WinForms\bin\Release\net48\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\StockManager LAN Client"; Filename: "{app}\{#MyAppExeName}"
Name: "{commondesktop}\StockManager LAN Client"; Filename: "{app}\{#MyAppExeName}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "تشغيل البرنامج"; Flags: nowait postinstall skipifsilent
