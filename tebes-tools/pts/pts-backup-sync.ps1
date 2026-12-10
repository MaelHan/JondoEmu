# Copy the newest completed VPS backup to this workstation.
# PrepareOnly validates local prerequisites and protects local folders; it makes no SSH/SCP call.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$ServerIp,
    [ValidateRange(1,65535)][int]$SshPort=22,
    [string]$IdentityFile=(Join-Path $env:USERPROFILE '.ssh\dofus_infinite_pts_ed25519'),
    [switch]$PrepareOnly
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'

$address=$null
if (-not [System.Net.IPAddress]::TryParse($ServerIp,[ref]$address)) {
    throw 'ServerIp must be a numeric IPv4 or IPv6 address.'
}
$helper=Join-Path $PSScriptRoot 'pts-remote.ps1'
if (-not (Test-Path -LiteralPath $helper -PathType Leaf)) { throw 'pts-remote.ps1 is missing.' }
if (-not (Test-Path -LiteralPath $IdentityFile -PathType Leaf)) { throw 'The SSH identity file is missing.' }
foreach ($binary in @('ssh.exe','scp.exe')) { $null=Get-Command $binary -ErrorAction Stop }

$currentIdentity=[System.Security.Principal.WindowsIdentity]::GetCurrent()
$trustedSids=@(
    $currentIdentity.User,
    [System.Security.Principal.SecurityIdentifier]::new('S-1-5-18'),
    [System.Security.Principal.SecurityIdentifier]::new('S-1-5-32-544')
)
function Set-PrivateDirectory([string]$Path) {
    if (Test-Path -LiteralPath $Path) {
        $item=Get-Item -LiteralPath $Path -Force
        if (-not $item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Refusing a non-directory or redirected backup path: $Path"
        }
    } else {
        $null=New-Item -ItemType Directory -Path $Path
    }
    $acl=[System.Security.AccessControl.DirectorySecurity]::new()
    $acl.SetAccessRuleProtection($true,$false)
    foreach ($sid in $trustedSids) {
        $rule=[System.Security.AccessControl.FileSystemAccessRule]::new(
            $sid,
            [System.Security.AccessControl.FileSystemRights]::FullControl,
            [System.Security.AccessControl.InheritanceFlags]'ContainerInherit,ObjectInherit',
            [System.Security.AccessControl.PropagationFlags]::None,
            [System.Security.AccessControl.AccessControlType]::Allow
        )
        $acl.AddAccessRule($rule)
    }
    # Change the DACL only; preserve owner and audit rules, so no SACL privilege is needed.
    [IO.Directory]::SetAccessControl($Path,$acl)
}
$backupDirectory=Join-Path $PSScriptRoot 'backups'
$logDirectory=Join-Path $backupDirectory 'sync-logs'
Set-PrivateDirectory $backupDirectory
Set-PrivateDirectory $logDirectory

if ($PrepareOnly) {
    [ordered]@{
        Mode='LocalPreparationOnly'
        ServerIp=$ServerIp
        User=$currentIdentity.Name
        BackupDirectory=$backupDirectory
        LogDirectory=$logDirectory
        TrustedPrincipalSids=@($trustedSids | ForEach-Object { $_.Value })
        RemoteTransferStarted=$false
    } | ConvertTo-Json
    exit 0
}

# The lock also protects against two manual wrapper invocations.
$lockPath=Join-Path $backupDirectory '.sync.lock'
try {
    $lock=[IO.File]::Open($lockPath,[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
} catch [IO.IOException] {
    throw 'Another backup copy is already running, or the local lock cannot be opened.'
}
$started=[DateTimeOffset]::UtcNow
$runName=$started.ToString('yyyyMMddTHHmmssfffZ')+'-'+$PID
$logPath=Join-Path $logDirectory ($runName+'.log')
$statusPath=Join-Path $backupDirectory 'sync-status.json'
$statusTemporary=Join-Path $backupDirectory ('sync-status-'+$PID+'.partial')
$exitCode=1
$status=[ordered]@{
    StartedUtc=$started.ToString('o')
    FinishedUtc=$null
    ServerIp=$ServerIp
    Status='Running'
    LogFile=$logPath
    Error=$null
}
function Save-SyncStatus {
    $status | ConvertTo-Json | Set-Content -LiteralPath $statusTemporary -Encoding UTF8
    Move-Item -LiteralPath $statusTemporary -Destination $statusPath -Force
}
try {
    Save-SyncStatus
    ('Started UTC: '+$started.ToString('o')) | Set-Content -LiteralPath $logPath -Encoding UTF8
    & $helper -Action FetchBackup -ServerIp $ServerIp -SshPort $SshPort -IdentityFile $IdentityFile *>&1 |
        Out-File -LiteralPath $logPath -Append -Encoding UTF8
    $status.Status='Succeeded'
    $exitCode=0
} catch {
    $status.Status='Failed'
    $status.Error=$_.Exception.Message
    ('Failed: '+$status.Error) | Add-Content -LiteralPath $logPath -Encoding UTF8
} finally {
    $status.FinishedUtc=[DateTimeOffset]::UtcNow.ToString('o')
    try {
        Save-SyncStatus
    } finally {
        $lock.Dispose()
        if (Test-Path -LiteralPath $statusTemporary) {
            Remove-Item -LiteralPath $statusTemporary -Force
        }
    }
}
if ($exitCode -eq 0) {
    Write-Output "Backup copy verified. Local status: $statusPath"
} else {
    Write-Error "Backup copy failed. Read the private log: $logPath" -ErrorAction Continue
}
exit $exitCode
