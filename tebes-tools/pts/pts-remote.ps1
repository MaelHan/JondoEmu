# Run from Thragg after the server's SSH host key has been independently verified.
# No credentials are embedded, no scheduled Windows task is created.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)]
    [ValidateSet('Deploy','Backup','FetchBackup','Status','Open','Close')]
    [string]$Action,
    [Parameter(Mandatory=$true)] [string]$ServerIp,
    [ValidateRange(1,65535)] [int]$SshPort = 22,
    [string]$IdentityFile = (Join-Path $env:USERPROFILE '.ssh\dofus_infinite_pts_ed25519'),
    [string]$Manifest = (Join-Path $PSScriptRoot 'dist\manifest-linux-x64.json'),
    [string]$Package,
    [string]$SourceSha
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$address = $null
if (-not [Net.IPAddress]::TryParse($ServerIp, [ref]$address)) {
    throw 'ServerIp must be the actual IPv4 or IPv6 address delivered by netcup.'
}
$ServerIp = $address.ToString()
if (-not (Test-Path -LiteralPath $IdentityFile -PathType Leaf)) { throw 'SSH identity file missing.' }
$null = Get-Command ssh.exe -ErrorAction Stop
$null = Get-Command scp.exe -ErrorAction Stop
$IdentityFile = (Resolve-Path -LiteralPath $IdentityFile).Path
$script:SshOptions = @('-i', $IdentityFile, '-p', "$SshPort", '-o', 'BatchMode=yes', '-o', 'StrictHostKeyChecking=yes')
$script:ScpOptions = @('-i', $IdentityFile, '-P', "$SshPort", '-o', 'BatchMode=yes', '-o', 'StrictHostKeyChecking=yes')
$script:SshTarget = "root@$ServerIp"
$script:ScpTarget = if ($ServerIp.Contains(':')) { "root@[$ServerIp]" } else { "root@$ServerIp" }

function Invoke-Remote([string]$Command) {
    $Command = $Command.Replace("`r`n", "`n")
    & ssh.exe @script:SshOptions $script:SshTarget $Command
    if ($LASTEXITCODE -ne 0) { throw "SSH operation failed (exit $LASTEXITCODE)." }
}
function Copy-ToRemote([string]$Local, [string]$Remote) {
    & scp.exe @script:ScpOptions -- $Local "${script:ScpTarget}:$Remote"
    if ($LASTEXITCODE -ne 0) { throw "SCP upload failed (exit $LASTEXITCODE)." }
}
function Copy-FromRemote([string]$Remote, [string]$Local) {
    & scp.exe @script:ScpOptions -- "${script:ScpTarget}:$Remote" $Local
    if ($LASTEXITCODE -ne 0) { throw "SCP download failed (exit $LASTEXITCODE)." }
}

switch ($Action) {
    'Deploy' {
        if ($SourceSha -cnotmatch '^[0-9a-f]{40}$') { throw 'Supply the expected commit using -SourceSha (40 lowercase hexadecimal characters).' }
        $Manifest = (Resolve-Path -LiteralPath $Manifest).Path
        $info = Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json
        if ($info.version -cnotmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,79}$' -or
            $info.full -cnotmatch '^[A-Za-z0-9][A-Za-z0-9._-]*\.zip$' -or
            $info.source_commit -cne $SourceSha -or $info.platform -cne 'linux-x64') {
            throw 'Manifest version, archive name, platform or source commit is invalid.'
        }
        if (-not $Package) { $Package = Join-Path (Split-Path -Parent $Manifest) $info.full }
        $Package = (Resolve-Path -LiteralPath $Package).Path
        if ([IO.Path]::GetFileName($Package) -cne $info.full) { throw 'Package name differs from the manifest.' }
        $checkArgs = @((Join-Path $PSScriptRoot 'pts-deploy.py'), '--version', $info.version,
            '--source-sha', $SourceSha, '--package', $Package, '--manifest', $Manifest, '--check-package')
        if (Get-Command py.exe -ErrorAction SilentlyContinue) { & py.exe -3 @checkArgs }
        else { & python.exe @checkArgs }
        if ($LASTEXITCODE -ne 0) { throw 'Local package validation failed; nothing uploaded.' }
        $remote = '/tmp/dofus-pts-upload-' + [Guid]::NewGuid().ToString('N')
        Invoke-Remote "umask 077`nmkdir -m 700 -- $remote"
        try {
            Copy-ToRemote $Package "$remote/$($info.full)"
            Copy-ToRemote $Manifest "$remote/manifest-linux-x64.json"
            Invoke-Remote "/usr/local/sbin/pts-deploy --version $($info.version) --source-sha $SourceSha --package $remote/$($info.full) --manifest $remote/manifest-linux-x64.json"
            Write-Output 'Deployment finished in maintenance. Validate the real game client before -Action Open.'
        }
        finally {
            # Only the two files uploaded by this invocation are removed.
            try { Invoke-Remote "rm -f -- $remote/$($info.full) $remote/manifest-linux-x64.json`nrmdir -- $remote" }
            catch { Write-Warning "Temporary upload cleanup failed: $remote" }
        }
    }
    'Backup' { Invoke-Remote '/usr/local/sbin/pts-deploy --backup' }
    'Open' { Invoke-Remote '/usr/local/sbin/pts-access open' }
    'Close' { Invoke-Remote '/usr/local/sbin/pts-access close' }
    'Status' {
        Invoke-Remote @'
systemctl --no-pager --full --lines=0 status dofus-pts.service dofus-pts-backup.timer || true
/usr/local/sbin/pts-access status
df -h /opt/dofus-pts
'@
    }
    'FetchBackup' {
        $probe = @'
python3 - <<'PY'
import json, pathlib
root = pathlib.Path('/opt/dofus-pts/backups')
paths = sorted(root.glob('*.tar.gz'), key=lambda p: p.stat().st_mtime, reverse=True)
for path in paths:
    sidecar = pathlib.Path(str(path) + '.json')
    if path.is_file() and not path.is_symlink() and sidecar.is_file():
        record = json.loads(sidecar.read_text())
        print(json.dumps({'name': path.name, 'sha256': record['sha256']}))
        break
else:
    raise SystemExit('No completed backup is available')
PY
'@
        $info = ((Invoke-Remote $probe) -join "`n") | ConvertFrom-Json
        if ($info.name -cnotmatch '^(daily|before)-[A-Za-z0-9._-]+\.tar\.gz$' -or
            $info.sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'Invalid backup metadata.' }
        $folder = Join-Path $PSScriptRoot 'backups'
        $null = New-Item -ItemType Directory -Path $folder -Force
        # Snapshot contents include accounts/configuration. Limit the local folder
        # to this Windows user, SYSTEM and Administrators before transferring it.
        $acl = [Security.AccessControl.DirectorySecurity]::new()
        $acl.SetAccessRuleProtection($true, $false)
        $owner = [Security.Principal.WindowsIdentity]::GetCurrent().User
        # Preserve owner and audit rules; only the DACL is changed.
        foreach ($sid in @($owner.Value, 'S-1-5-18', 'S-1-5-32-544')) {
            $principal = [Security.Principal.SecurityIdentifier]::new($sid)
            $rule = [Security.AccessControl.FileSystemAccessRule]::new($principal, 'FullControl',
                'ContainerInherit,ObjectInherit', 'None', 'Allow')
            $acl.AddAccessRule($rule)
        }
        [IO.Directory]::SetAccessControl($folder, $acl)
        $target = Join-Path $folder $info.name
        $partial = "$target.partial"
        $jsonPartial = "$target.json.partial"
        try {
            Copy-FromRemote "/opt/dofus-pts/backups/$($info.name)" $partial
            Copy-FromRemote "/opt/dofus-pts/backups/$($info.name).json" $jsonPartial
            $downloaded = Get-Content -LiteralPath $jsonPartial -Raw | ConvertFrom-Json
            if ((Get-FileHash -LiteralPath $partial -Algorithm SHA256).Hash.ToLowerInvariant() -cne $info.sha256 -or
                $downloaded.sha256 -cne $info.sha256) { throw 'Downloaded backup checksum mismatch.' }
            Move-Item -LiteralPath $partial -Destination $target -Force
            Move-Item -LiteralPath $jsonPartial -Destination "$target.json" -Force
            Write-Output "Verified backup saved: $target"
        }
        finally {
            Remove-Item -LiteralPath $partial, $jsonPartial -ErrorAction SilentlyContinue
        }
    }
}
