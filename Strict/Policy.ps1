[CmdletBinding()]
param([ValidateSet('Preview','Apply','Remove','Test')]$Action='Preview',[switch]$RecoveryVerified)
$ErrorActionPreference='Stop'
$id='{F8698A00-14F2-4B49-97AB-68D5AD11F919}'
$exe="$env:ProgramFiles\TorahStation\TorahStation.exe"

# Only modify the dedicated, loaded standard-user profile. Never HKLM.
$backup=Join-Path (Split-Path $exe) 'SeatPolicies.json'
function Set-SeatPolicies([string]$Sid){
  $root="Registry::HKEY_USERS\$Sid"
  if(!(Test-Path $root)){throw 'Sign in to TorahSeat once and keep its profile loaded'}
  if(Test-Path $backup){throw 'Existing recovery backup; remove first'}
  $entries=@(
    @{Key='Software\Microsoft\Windows\CurrentVersion\Policies\System';Name='DisableTaskMgr'},
    @{Key='Software\Microsoft\Windows\CurrentVersion\Policies\System';Name='DisableLockWorkstation'},
    @{Key='Software\Microsoft\Windows\CurrentVersion\Policies\System';Name='DisableChangePassword'},
    @{Key='Software\Microsoft\Windows\CurrentVersion\Policies\Explorer';Name='NoClose'},
    @{Key='Software\Microsoft\Windows\CurrentVersion\Policies\Explorer';Name='NoWinKeys'}
  )
  $records=@(foreach($entry in $entries){
    $key=Join-Path $root $entry.Key
    $item=Get-Item -LiteralPath $key -ErrorAction SilentlyContinue
    $exists=$null -ne $item -and $item.GetValueNames() -contains $entry.Name
    if($exists -and $item.GetValueKind($entry.Name) -ne 'DWord'){throw 'Unexpected existing policy type'}
    @{Key=$entry.Key;Name=$entry.Name;Exists=$exists;Value=if($exists){$item.GetValue($entry.Name)}else{0}}
  })
  @{Sid=$Sid;Records=$records} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $backup -Encoding UTF8
  foreach($record in $records){
    $key=Join-Path $root $record.Key
    New-Item -Path $key -Force | Out-Null
    New-ItemProperty -LiteralPath $key -Name $record.Name -Value 1 -PropertyType DWord -Force | Out-Null
  }
}
function Restore-SeatPolicies {
  if(!(Test-Path $backup)){return}
  $data=Get-Content -LiteralPath $backup -Raw | ConvertFrom-Json
  $root="Registry::HKEY_USERS\$($data.Sid)"
  if(!(Test-Path $root)){throw 'Seat profile must be loaded for recovery; backup retained'}
  foreach($record in $data.Records){
    $key=Join-Path $root $record.Key
    if($record.Exists){
      New-Item -Path $key -Force | Out-Null
      New-ItemProperty -LiteralPath $key -Name $record.Name -Value ([int]$record.Value) -PropertyType DWord -Force | Out-Null
    }elseif(Test-Path $key){
      Remove-ItemProperty -LiteralPath $key -Name $record.Name -ErrorAction SilentlyContinue
      if((Get-Item -LiteralPath $key).GetValueNames() -contains $record.Name){throw 'Policy restore failed'}
    }
  }
  Remove-Item -LiteralPath $backup
}

function New-StationXml([int]$Build){
  $layout=if($Build -ge 22621){
    '<v5:StartPins><![CDATA[{"pinnedList":[{"desktopAppLink":"%ALLUSERSPROFILE%\\Microsoft\\Windows\\Start Menu\\Programs\\TorahStation.lnk"}]}]]></v5:StartPins>'
  } elseif($Build -ge 18363 -and $Build -lt 22000){
    '<StartLayout><![CDATA[<LayoutModificationTemplate xmlns="http://schemas.microsoft.com/Start/2014/LayoutModification" xmlns:defaultlayout="http://schemas.microsoft.com/Start/2014/FullDefaultLayout" xmlns:start="http://schemas.microsoft.com/Start/2014/StartLayout" Version="1"><DefaultLayoutOverride><StartLayoutCollection><defaultlayout:StartLayout GroupCellWidth="6"><start:Group Name="Torah"><start:DesktopApplicationTile Size="2x2" Column="0" Row="0" DesktopApplicationLinkPath="%ALLUSERSPROFILE%\Microsoft\Windows\Start Menu\Programs\TorahStation.lnk"/></start:Group></defaultlayout:StartLayout></StartLayoutCollection></DefaultLayoutOverride></LayoutModificationTemplate>]]></StartLayout>'
  } else {throw 'Unsupported Windows build'}
  $ns=if($Build -ge 22621){'xmlns:v5="http://schemas.microsoft.com/AssignedAccess/2022/config"'}else{''}
  $path=[Security.SecurityElement]::Escape($exe)
  return @"
<AssignedAccessConfiguration xmlns="http://schemas.microsoft.com/AssignedAccess/2017/config" xmlns:rs5="http://schemas.microsoft.com/AssignedAccess/201810/config" $ns>
<Profiles><Profile Id="$id"><AllAppsList><AllowedApps>
<App DesktopAppPath="$path" rs5:AutoLaunch="true"/>
</AllowedApps></AllAppsList>
$layout
<Taskbar ShowTaskbar="false"/></Profile></Profiles>
<Configs><Config><Account>.\TorahSeat</Account><DefaultProfile Id="$id"/></Config></Configs>
</AssignedAccessConfiguration>
"@
}
if($Action -eq 'Test'){
  foreach($build in 19045,22631,26100){
    [xml]$doc=New-StationXml $build
    $apps=$doc.SelectNodes("//*[local-name()='App']")
    if($apps.Count -ne 1 -or $apps[0].DesktopAppPath -ne $exe -or $doc.AssignedAccessConfiguration.Configs.Config.Account -ne '.\TorahSeat'){throw 'Allowlist mismatch'}
    $profile=$doc.AssignedAccessConfiguration.Profiles.Profile
    if($build -ge 22621){$profile.StartPins.InnerText | ConvertFrom-Json | Out-Null}
    else{[xml]$tiles=$profile.StartLayout.InnerText}
  }
  return
}
if(![Environment]::Is64BitProcess){throw 'Use x64 PowerShell'}
if($Action -ne 'Remove'){
  $os=Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
  if($os.EditionID -notin 'Professional','Education','Enterprise','EnterpriseS','IoTEnterprise'){throw 'Unsupported edition'}
  $xml=New-StationXml ([int]$os.CurrentBuildNumber)
  if($Action -eq 'Preview'){return $xml}
}
if(![Security.Principal.WindowsIdentity]::GetCurrent().IsSystem){throw 'LocalSystem required for WMI Bridge'}
$bridge=@{Namespace='root\cimv2\mdm\dmmap';ClassName='MDM_AssignedAccess'}
$obj=Get-CimInstance @bridge
if(@($obj).Count -ne 1 -or !$obj){throw 'No unique provider'}
if($Action -eq 'Remove'){
  if(!$obj.Configuration){Restore-SeatPolicies;return}
  if($obj.Configuration -notlike "*$id*"){throw 'Not our profile'}
  Restore-SeatPolicies
  $obj.Configuration=$null
}else{
  if(!$RecoveryVerified -or $obj.Configuration -or $obj.KioskModeApp -or $obj.ShellLauncher){throw 'Verify recovery and absence of existing policy'}
  $seat=Get-LocalUser -Name TorahSeat
  if(!$seat.Enabled -or $seat.SID.Value -match '-500$'){throw 'Invalid seat'}
  $groups=@(Get-LocalGroup | Where-Object { (Get-LocalGroupMember -Group $_).SID.Value -contains $seat.SID.Value })
  if($groups.Count -ne 1 -or $groups[0].SID.Value -ne 'S-1-5-32-545'){throw 'Seat must only belong to Users'}
  if(!(Test-Path -LiteralPath $exe -PathType Leaf)){throw 'Install station first'}
  Set-SeatPolicies $seat.SID.Value
  $obj.Configuration=[Net.WebUtility]::HtmlEncode($xml)
}
Set-CimInstance -CimInstance $obj
$state=(Get-CimInstance @bridge).Configuration
if(($Action -eq 'Apply' -and $state -notlike "*$id*") -or ($Action -eq 'Remove' -and $state)){throw 'Readback failed'}
'Configuration read back. Verify enforcement separately.'
