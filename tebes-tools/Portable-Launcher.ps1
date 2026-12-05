param(
    [Parameter(Mandatory)]
    [ValidateSet('ReadMenu','WaitKey','StartServer','StopServer','StartClient','ChangeServerIP','ChangeClientIP','Status')]
    [string]$Action
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if ($Action -in @('ReadMenu', 'WaitKey')) {
    if ([Console]::IsInputRedirected) { exit 0 }
    if ($Action -eq 'WaitKey') {
        [Console]::Write('Press any key to return. ')
        [void][Console]::ReadKey($true)
        exit 0
    }
    [Console]::Write('Enter your choice: ')
    do { $inputKey = [Console]::ReadKey($true) } until ($inputKey.KeyChar -cmatch '^[1-7]$')
    [Console]::WriteLine($inputKey.KeyChar)
    exit ([int][string]$inputKey.KeyChar)
}

$serverRoot = $PSScriptRoot
$root = Split-Path -Parent $serverRoot
$clientRoot = Join-Path $root 'Client'
$serverExe = Join-Path $serverRoot 'Jondo Server.exe'
$launcherExe = Join-Path $clientRoot 'Login\Jondo Emulator Launcher.exe'
$serverRuntime = Join-Path $serverRoot 'Runtime'
$clientRuntime = Join-Path $clientRoot 'Runtime'
$serverIpFile = Join-Path $serverRoot 'config\mmopp-bind.txt'
$clientPreferences = Join-Path $clientRuntime 'Profile\Roaming\Jondo\lanzador.cfg'
$ports = @(5555, 5556, 6337, 8888, 15881)
$hash = [Security.Cryptography.SHA256]::Create()
try {
    $instance = -join ($hash.ComputeHash([Text.Encoding]::UTF8.GetBytes($root.ToUpperInvariant())) |
        ForEach-Object { $_.ToString('x2') })
} finally { $hash.Dispose() }

function Get-Application([string]$Executable) {
    $name = [IO.Path]::GetFileNameWithoutExtension($Executable)
    foreach ($process in [Diagnostics.Process]::GetProcessesByName($name)) {
        try {
            if ($process.HasExited) { continue }
            $location = $process.MainModule.FileName
            if ([string]::IsNullOrEmpty($location)) { throw 'Windows returned no executable location.' }
            $started = $process.StartTime.ToUniversalTime().Ticks
            [pscustomobject]@{ Process = $process; Id = $process.Id; Started = $started; Owned = ($location -ieq $Executable); Path = $location }
        } catch {
            if ($process.HasExited) { continue }
            throw "Cannot verify $name process $($process.Id). $($_.Exception.Message)"
        }
    }
}

function Get-Listeners {
    $output = & (Join-Path $env:SystemRoot 'System32\netstat.exe') -ano 2>&1
    if ($LASTEXITCODE -ne 0) { throw "Windows could not inspect TCP listeners (netstat exit $LASTEXITCODE)." }
    foreach ($line in $output) {
        # A listening TCP socket has an unspecified remote endpoint and port zero.
        if ($line -match '^\s*TCP\s+\S+:(\d+)\s+(?:0\.0\.0\.0|\[::\]):0\s+\S+\s+(\d+)\s*$') {
            $port = [int]$Matches[1]
            if ($port -in $ports) { [pscustomobject]@{ Port = $port; Id = [int]$Matches[2] } }
        }
    }
}

function Get-OwnedServer {
    $seen = @(Get-Application $serverExe)
    $owned = @($seen | Where-Object Owned)
    if ($owned.Count -gt 1) { throw 'More than one server is running from this folder. Resolve that conflict before continuing.' }
    if ($owned.Count -eq 1) { return $owned[0] }
    if ($seen.Count -gt 0) { throw "Another Jondo server is running from $($seen[0].Path) (PID $($seen[0].Id))." }
}

function Test-ServerReady($Server) {
    # HttpListener registers 8888 through Windows HTTP.sys (PID 4). Verify its actual
    # application identity through /api/estado rather than attributing the kernel socket to Jondo.
    $listeners = @(Get-Listeners)
    $directPorts = @($ports | Where-Object { $_ -ne 8888 })
    $ownedPorts = @($listeners | Where-Object Id -eq $Server.Id | Select-Object -ExpandProperty Port -Unique)
    if (@($directPorts | Where-Object { $_ -notin $ownedPorts }).Count -ne 0) { return $false }
    if (@($listeners | Where-Object { $_.Port -eq 8888 -and $_.Id -in @($Server.Id,4) }).Count -eq 0) { return $false }
    try {
        $health = Invoke-RestMethod -Uri 'http://127.0.0.1:8888/api/estado' -TimeoutSec 3
        return ($health.proceso -eq $Server.Id -and $health.enLinea -eq $true -and $health.base_ -eq $true)
    } catch { return $false }
}

function Stop-OwnedServer($Server) {
    $null = $Server.Process.Handle
    $eventName = "Local\JondoEmuServidor.Stop"
    $signal = [Threading.EventWaitHandle]::OpenExisting($eventName)
    try {
        $current = Get-OwnedServer
        if (!$current -or $current.Id -ne $Server.Id -or $current.Started -ne $Server.Started) {
            throw 'Server identity changed while preparing shutdown.'
        }
        [void]$signal.Set()
    } finally { $signal.Dispose() }
    if (!$Server.Process.WaitForExit(45000)) { throw 'Jondo did not finish shutting down. See Server\logs\emulator_debug.log.' }
    if ($Server.Process.ExitCode -ne 0) { throw "Jondo exited with code $($Server.Process.ExitCode). Check the server log." }
    if (@(Get-Listeners | Where-Object Id -eq $Server.Id).Count) { throw 'Windows still shows listeners for the stopped process.' }
}

function Set-LaunchEnvironment([string]$Runtime) {
    $profile = Join-Path $Runtime 'Profile'
    $env:MMOPP_JONDO_PROFILE = $profile
    $env:MMOPP_JONDO_INSTANCE = $instance
    $env:JONDO_EMULATOR_ROOT = $serverRoot
    $env:JONDO_CLIENT_EXECUTABLE = Join-Path $clientRoot 'Dofus.exe'
    $env:JONDO_CONTENT_ROOT = Join-Path $serverRoot 'content'
    $env:JONDO_RESTART_MODE = 'exit'
    Remove-Item -Path Env:JONDO_TEST_KEY,Env:JONDO_INPUT_PORT,Env:DOTNET_STARTUP_HOOKS -ErrorAction SilentlyContinue
    $env:USERPROFILE = $profile
    $env:APPDATA = Join-Path $profile 'Roaming'
    $env:LOCALAPPDATA = Join-Path $profile 'Local'
    $env:TEMP = Join-Path $Runtime 'Temp'
    $env:TMP = $env:TEMP
    $env:DOTNET_BUNDLE_EXTRACT_BASE_DIR = Join-Path $Runtime 'Extract'
    $env:DOTNET_CLI_HOME = $profile
    $env:DOTNET_ROOT = Join-Path $clientRoot 'dotnet'
    $env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
    $env:DOTNET_MULTILEVEL_LOOKUP = '0'
    $env:PATH = "$env:DOTNET_ROOT;$env:SystemRoot\System32;$env:SystemRoot"
    foreach ($directory in @($env:APPDATA, $env:LOCALAPPDATA, $env:TEMP, $env:DOTNET_BUNDLE_EXTRACT_BASE_DIR)) {
        [void][IO.Directory]::CreateDirectory($directory)
    }
}

function Get-ServerBind {
    if (!(Test-Path -LiteralPath $serverIpFile -PathType Leaf)) { return '127.0.0.1' }
    $address = (Get-Content -LiteralPath $serverIpFile -Raw).Trim()
    if ($address -notin @('127.0.0.1','0.0.0.0')) { throw 'Server bind configuration must be 127.0.0.1 or 0.0.0.0.' }
    $address
}

function Get-ClientAddress {
    if (Test-Path -LiteralPath $clientPreferences -PathType Leaf) {
        $entry = Get-Content -LiteralPath $clientPreferences | Where-Object { $_ -match '^\s*servidor\s*=' } | Select-Object -Last 1
        if ($entry) {
            $address = ($entry -split '=',2)[1].Trim()
            if ($address) { return $address }
        }
    }
    '127.0.0.1'
}

function Write-SettingFile([string]$Path, [string[]]$Lines) {
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $Path))
    $temporary = "$Path.new"
    [IO.File]::WriteAllLines($temporary, $Lines, (New-Object Text.UTF8Encoding($false)))
    if ([IO.File]::Exists($Path)) { [IO.File]::Replace($temporary, $Path, [NullString]::Value) }
    else { [IO.File]::Move($temporary, $Path) }
}

function Read-Address([string]$Prompt) {
    if ([Console]::IsInputRedirected) { return [string][Console]::ReadLine() }
    [Console]::Write("$Prompt`: ")
    $value = New-Object Text.StringBuilder
    while ($true) {
        $key = [Console]::ReadKey($true)
        if ($key.Key -eq [ConsoleKey]::Enter) {
            [Console]::WriteLine()
            return $value.ToString()
        }
        if ($key.Key -eq [ConsoleKey]::Backspace -and $value.Length -gt 0) {
            $value.Length--
            [Console]::Write("`b `b")
        } elseif ($value.Length -lt 15 -and $key.KeyChar -cmatch '^[0-9.]$') {
            [void]$value.Append($key.KeyChar)
            [Console]::Write($key.KeyChar)
        }
    }
}

$guard = New-Object Threading.Mutex($false, 'Local\MMOPP.Dofus.Actions')
$held = $false
try {
    try { $held = $guard.WaitOne([TimeSpan]::FromSeconds(2)) }
    catch [Threading.AbandonedMutexException] { $held = $true }
    if (!$held) { throw 'Another Dofus operation is in progress. Try again after it finishes.' }

    switch ($Action) {
        'StartServer' {
            if (!(Test-Path -LiteralPath $serverExe -PathType Leaf)) { throw 'Server\Jondo Server.exe is missing.' }
            $running = Get-OwnedServer
            if ($running) {
                if (Test-ServerReady $running) { Write-Host "Server is already ready (PID $($running.Id))."; break }
                throw "This server is still running (PID $($running.Id)) but is not ready. Check the server log or choose Stop Server."
            }
            $busy = @(Get-Listeners)
            if ($busy.Count) { throw "TCP port $($busy[0].Port) is already in use by PID $($busy[0].Id)." }
            $bind = Get-ServerBind
            Set-LaunchEnvironment $serverRuntime
            # Jondo v1.0.47 is a .NET 10 framework-dependent server; the private Unity client still needs .NET 6.
            $env:DOTNET_ROOT = Join-Path $env:ProgramFiles "dotnet"
            $env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
            $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
            $env:JONDO_PUBLIC_BIND = if ($bind -eq '0.0.0.0') { '1' } else { '0' }
            $process = Start-Process -FilePath $serverExe -ArgumentList '--headless' -WorkingDirectory $serverRoot -WindowStyle Hidden -PassThru
            $deadline = [DateTime]::UtcNow.AddMinutes(3)
            $ready = $false
            do {
                if ($process.HasExited) { throw "Jondo stopped during startup (exit $($process.ExitCode)). See Server\logs\emulator_debug.log." }
                $owned = Get-OwnedServer
                if (!$owned -or $owned.Id -ne $process.Id -or $owned.Started -ne $process.StartTime.ToUniversalTime().Ticks) {
                    throw 'Windows could not verify the server just started.'
                }
                $ready = Test-ServerReady $owned
                if ($ready) { Write-Host "Server ready at $bind (PID $($process.Id))."; break }
                Start-Sleep -Milliseconds 850
            } while ([DateTime]::UtcNow -lt $deadline)
            if (!$ready) {
                try { Stop-OwnedServer $owned }
                catch { [Console]::Error.WriteLine("Startup cleanup failed. $($_.Exception.Message)") }
                throw 'The server did not report readiness. Check Server\logs\emulator_debug.log before retrying.'
            }
        }
        'StopServer' {
            $running = Get-OwnedServer
            if (!$running) { Write-Host 'Server is stopped.'; break }
            Stop-OwnedServer $running
            Write-Host 'Server stopped.'
        }
        'StartClient' {
            foreach ($required in @($launcherExe, (Join-Path $clientRoot 'Dofus.exe'), (Join-Path $clientRoot 'version.dll'),
                (Join-Path $clientRoot 'dotnet\host\fxr\6.0.36\hostfxr.dll'), (Join-Path $clientRoot 'MelonLoader\Il2CppAssemblies\UnityEngine.CoreModule.dll'))) {
                if (!(Test-Path -LiteralPath $required -PathType Leaf)) { throw "Client payload missing: $([IO.Path]::GetFileName($required))." }
            }
            if (@(Get-Application $launcherExe).Count) { throw 'A Jondo login window is already running in this session.' }
            if ((Get-ClientAddress) -in @('127.0.0.1', 'localhost')) {
                $running = Get-OwnedServer
                if (!$running -or !(Test-ServerReady $running)) { throw 'Choose Option 1 and wait for the local server to be ready.' }
            }
            Set-LaunchEnvironment $clientRuntime
            $login = Start-Process -FilePath $launcherExe -WorkingDirectory $clientRoot -PassThru
            Start-Sleep -Milliseconds 600
            if ($login.HasExited) { throw "The Jondo login process stopped (exit $($login.ExitCode))." }
            Write-Host 'Jondo login process started.'
        }
        'ChangeServerIP' {
            if (Get-OwnedServer) { throw 'Stop the server before changing its bind address.' }
            Write-Host ('Current address: ' + (Get-ServerBind))
            $address = (Read-Address '127.0.0.1 for local play or 0.0.0.0 for LAN').Trim()
            if ($address -notin @('127.0.0.1','0.0.0.0')) { throw 'Enter 127.0.0.1 or 0.0.0.0.' }
            Write-SettingFile $serverIpFile @($address)
            Write-Host "Server bind address saved as $address."
        }
        'ChangeClientIP' {
            if (@(Get-Application $launcherExe).Count) { throw 'Close the Jondo login window before changing the client address.' }
            Write-Host ('Current address: ' + (Get-ClientAddress))
            $address = (Read-Address 'Server IPv4 address, or 127.0.0.1 for local play').Trim()
            $parsed = $null
            if ($address -notmatch '^(?:\d{1,3}\.){3}\d{1,3}$' -or
                ![Net.IPAddress]::TryParse($address, [ref]$parsed) -or $parsed.ToString() -cne $address -or
                $address -in @('0.0.0.0', '255.255.255.255')) { throw 'Enter a valid server IPv4 address.' }
            $previous = @()
            if (Test-Path -LiteralPath $clientPreferences) {
                $previous = @(Get-Content -LiteralPath $clientPreferences | Where-Object { $_ -notmatch '^\s*servidor\s*=' })
            }
            Write-SettingFile $clientPreferences ($previous + "servidor=$address")
            Write-Host "Client address saved as $address."
        }
        'Status' {
            $running = Get-OwnedServer
            if (!$running) { Write-Host 'Server is stopped.' }
            elseif (Test-ServerReady $running) { Write-Host "Server is ready (PID $($running.Id))." }
            else { throw "Server process $($running.Id) is running but is not ready. See Server\logs\emulator_debug.log." }
        }
    }
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
} finally {
    if ($held) { $guard.ReleaseMutex() }
    $guard.Dispose()
}
