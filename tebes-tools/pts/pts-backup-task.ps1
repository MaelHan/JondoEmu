# Show the daily backup task definition. Registration requires the explicit -Register switch.
# Interactive logon: the workstation must be awake and this Windows user must remain logged in.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$ServerIp,
    [ValidateRange(1,65535)][int]$SshPort=22,
    [string]$IdentityFile=(Join-Path $env:USERPROFILE '.ssh\dofus_infinite_pts_ed25519'),
    [ValidatePattern('^([01][0-9]|2[0-3]):[0-5][0-9]$')][string]$At='05:25',
    [string]$ExpectedTimeZone='Romance Standard Time',
    [string]$TaskName='DofusInfinite-PTS-Backup',
    [switch]$Register
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'

$address=$null
if (-not [System.Net.IPAddress]::TryParse($ServerIp,[ref]$address)) {
    throw 'ServerIp must be a numeric IPv4 or IPv6 address.'
}
if ($TaskName -match '[\\/:*?"<>|]' -or [string]::IsNullOrWhiteSpace($TaskName)) {
    throw 'TaskName must be a single valid task name.'
}
$timeZone=(Get-TimeZone).Id
if ($timeZone -ne $ExpectedTimeZone) {
    throw "The workstation timezone is '$timeZone'; expected '$ExpectedTimeZone'. No task was registered."
}
$wrapper=Join-Path $PSScriptRoot 'pts-backup-sync.ps1'
$powerShellExe=Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
foreach ($path in @($wrapper,$powerShellExe,$IdentityFile)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Required file is missing: $path" }
    if ($path.Contains('"')) { throw 'A command argument contains an unsupported quote.' }
}
$identity=[System.Security.Principal.WindowsIdentity]::GetCurrent()
$time=[DateTime]::ParseExact($At,'HH:mm',[Globalization.CultureInfo]::InvariantCulture)
$scheduledTime=[DateTime]::Today.AddHours($time.Hour).AddMinutes($time.Minute)
$arguments='-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File "'+
    $wrapper+'" -ServerIp "'+$ServerIp+'" -SshPort '+$SshPort+' -IdentityFile "'+$IdentityFile+'"'

$action=New-ScheduledTaskAction -Execute $powerShellExe -Argument $arguments -WorkingDirectory $PSScriptRoot
$trigger=New-ScheduledTaskTrigger -Daily -At $scheduledTime
# No UTC suffix: keep 05:25 in the workstation's local timezone across DST changes.
$trigger.StartBoundary=$scheduledTime.ToString('yyyy-MM-ddTHH:mm:ss',[Globalization.CultureInfo]::InvariantCulture)
$principal=New-ScheduledTaskPrincipal -UserId $identity.Name -LogonType Interactive -RunLevel Limited
$settings=New-ScheduledTaskSettingsSet -StartWhenAvailable -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Minutes 45)
$definition=New-ScheduledTask -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Description 'Copy the newest completed Dofus Infinite PTS backup to this logged-in workstation. SHA256 is verified by pts-remote.ps1.'

$registered=$false
if ($Register) {
    $existing=@(Get-ScheduledTask -TaskName $TaskName -TaskPath '\' -ErrorAction SilentlyContinue)
    if ($existing.Count -ne 0) {
        throw "The task '$TaskName' already exists. It was not replaced."
    }
    $null=Register-ScheduledTask -TaskName $TaskName -TaskPath '\' -InputObject $definition -ErrorAction Stop
    $registered=$true
}
[ordered]@{
    TaskName=$TaskName
    Registered=$registered
    User=$identity.Name
    LogonType='Interactive'
    RunLevel='Limited'
    DailyLocalTime=$At
    StartBoundary=$trigger.StartBoundary
    TimeZone=$timeZone
    StartWhenAvailable=[bool]$settings.StartWhenAvailable
    MultipleInstances='IgnoreNew'
    ExecutionTimeLimit=$settings.ExecutionTimeLimit
    Executable=$action.Execute
    Arguments=$action.Arguments
    WorkingDirectory=$action.WorkingDirectory
    BackupDirectory=(Join-Path $PSScriptRoot 'backups')
    Prerequisite='VPS backup exists; workstation awake; this Windows user remains logged in.'
    Note='StartWhenAvailable can catch up a missed run when execution conditions allow. This is not an always-on backup destination.'
} | ConvertTo-Json
