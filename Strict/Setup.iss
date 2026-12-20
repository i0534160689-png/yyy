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

[Code]
function RemovePolicy(): Boolean;
var
  ResultCode: Integer;
begin
  Result := False;
  if not FileExists(ExpandConstant('{app}\Policy.ps1')) then
    exit;
  if not Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -Command " & { $ErrorActionPreference = ''Stop''; $p = Get-ScheduledTask -TaskName ''TorahStationRecovery'' -ErrorAction SilentlyContinue; if ($p) { throw ''Recovery task already exists'' }; $a = New-ScheduledTaskAction -Execute ''powershell.exe'' -Argument ''-NoProfile -File ""' + ExpandConstant('{app}\Policy.ps1') + '"" -Action Remove''; Register-ScheduledTask -TaskName ''TorahStationRecovery'' -Action $a -User ''SYSTEM'' -RunLevel Highest | Out-Null; try { Start-ScheduledTask -TaskName ''TorahStationRecovery''; Start-Sleep -Seconds 3; for ($i=0; $i -lt 60 -and (Get-ScheduledTask -TaskName ''TorahStationRecovery'').State -eq ''Running''; $i++) { Start-Sleep -Seconds 1 }; if ((Get-ScheduledTaskInfo -TaskName ''TorahStationRecovery'').LastTaskResult -ne 0) { throw ''Recovery failed'' } } finally { Unregister-ScheduledTask -TaskName ''TorahStationRecovery'' -Confirm:$false } }"',
    '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then exit;
  Result := ResultCode = 0;
end;

function InitializeUninstall(): Boolean;
begin
  Result := RemovePolicy();
  if not Result then
    MsgBox('Policy removal could not be verified. Uninstall stopped to preserve recovery files.', mbError, MB_OK);
end;
