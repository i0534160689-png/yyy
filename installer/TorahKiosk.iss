[Setup]
AppId=TorahKiosk
AppName=Torah Kiosk
AppVersion=0.1.0-preview
DefaultDirName={localappdata}\Programs\TorahKiosk
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=TorahKiosk-Setup-preview
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\TorahKiosk.exe
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\Torah Kiosk"; Filename: "{app}\TorahKiosk.exe"
[Run]
Filename: "{app}\TorahKiosk.exe"; Description: "Launch Torah Kiosk preview"; Flags: postinstall nowait skipifsilent
