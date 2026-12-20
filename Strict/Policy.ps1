[CmdletBinding()]
param([ValidateSet('Preview','Apply','Remove','Test')]$Action='Preview',[switch]$RecoveryVerified)
$ErrorActionPreference='Stop'
$id='{F8698A00-14F2-4B49-97AB-68D5AD11F919}'
$exe="$env:ProgramFiles\TorahStation\TorahStation.exe"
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
  if(!$obj.Configuration){return}
  if($obj.Configuration -notlike "*$id*"){throw 'Not our profile'}
  $obj.Configuration=$null
}else{
  if(!$RecoveryVerified -or $obj.Configuration -or $obj.KioskModeApp -or $obj.ShellLauncher){throw 'Verify recovery and absence of existing policy'}
  $seat=Get-LocalUser -Name TorahSeat
  if(!$seat.Enabled -or $seat.SID.Value -match '-500$'){throw 'Invalid seat'}
  $groups=@(Get-LocalGroup | Where-Object { (Get-LocalGroupMember -Group $_).SID.Value -contains $seat.SID.Value })
  if($groups.Count -ne 1 -or $groups[0].SID.Value -ne 'S-1-5-32-545'){throw 'Seat must only belong to Users'}
  if(!(Test-Path -LiteralPath $exe -PathType Leaf)){throw 'Install station first'}
  $obj.Configuration=[Net.WebUtility]::HtmlEncode($xml)
}
Set-CimInstance -CimInstance $obj
$state=(Get-CimInstance @bridge).Configuration
if(($Action -eq 'Apply' -and $state -notlike "*$id*") -or ($Action -eq 'Remove' -and $state)){throw 'Readback failed'}
'Configuration read back. Verify enforcement separately.'
