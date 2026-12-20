[Setup]
AppId=TorahStationLab
AppName=Torah Station LAB
AppVersion=0.2.0-test
DefaultDirName={autopf}\TorahStation
DisableDirPage=yes
UsePreviousAppDir=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
OutputDir=out
OutputBaseFilename=TorahStation-Lab
Compression=zip
[Files]
Source: "bin-publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
Source: "Policy.ps1"; DestDir: "{app}"
[Icons]
Name: "{commonprograms}\TorahStation"; Filename: "{app}\TorahStation.exe"
