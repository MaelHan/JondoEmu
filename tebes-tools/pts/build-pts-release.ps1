#requires -Version 5.1
<#
Builds one immutable Linux PTS release from committed Git objects. It never starts
the game, deploys to the live installation, pushes Git, or connects to the VPS.
The default build/test gates are mandatory. Use a new build directory per attempt.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[0-9a-fA-F]{40}$')][string] $SourceCommit,
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._-]{0,79}$')][string] $Version,
    [Parameter(Mandatory = $true)][string] $ClientReferences,
    [string] $Repository = '',
    [string] $BuildDirectory = '',
    [string] $OutputDirectory = '',
    [switch] $IncludeWindowsLauncher,
    [string] $ReleaseRepository = ''
)

$ErrorActionPreference = 'Stop'
$SourceCommit = $SourceCommit.ToLowerInvariant()
if ($Version.EndsWith('.')) { throw 'Version must not end in a dot.' }
if ($IncludeWindowsLauncher -and $ReleaseRepository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') {
    throw 'IncludeWindowsLauncher requires an explicit ReleaseRepository in owner/repository form.'
}

function FullPath([string] $Path) { [IO.Path]::GetFullPath($Path).TrimEnd('\','/') }
function IsWithin([string] $Candidate, [string] $Parent) {
    $Candidate.Equals($Parent, [StringComparison]::OrdinalIgnoreCase) -or
        $Candidate.StartsWith($Parent + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)
}

Get-Command git,dotnet,py -ErrorAction Stop | Out-Null
if ($Repository.Length -eq 0) {
    $prior = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    $detected = & git --no-optional-locks -C $PSScriptRoot rev-parse --show-toplevel 2>$null
    $gitCode = $LASTEXITCODE
    $ErrorActionPreference = $prior
    $Repository = if ($gitCode -eq 0) { $detected.Trim() } else { Join-Path $PSScriptRoot '..\..\Source' }
}
$Repository = FullPath $Repository
$ClientReferences = FullPath $ClientReferences
if (-not (Test-Path -LiteralPath (Join-Path $ClientReferences 'MelonLoader\net6\MelonLoader.dll'))) {
    throw 'ClientReferences must contain MelonLoader\net6\MelonLoader.dll.'
}
if (-not (Test-Path -LiteralPath (Join-Path $ClientReferences 'MelonLoader\Il2CppAssemblies'))) {
    throw 'ClientReferences must contain the generated MelonLoader\Il2CppAssemblies directory.'
}
$kitInsideRepository = IsWithin (FullPath $PSScriptRoot) $Repository
$base = if ($kitInsideRepository) { Split-Path $Repository -Parent } else { Split-Path $PSScriptRoot -Parent }
if ($BuildDirectory.Length -eq 0) {
    $id = $SourceCommit.Substring(0,12) + '-' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,6)
    $BuildDirectory = Join-Path (Join-Path $base 'PTS-build') $id
}
if ($OutputDirectory.Length -eq 0) {
    $outputBase = if ($kitInsideRepository) { Join-Path $base 'PTS-releases' } else { Join-Path $PSScriptRoot 'dist' }
    $OutputDirectory = Join-Path $outputBase $Version
}
$taskRoot = FullPath $BuildDirectory
$OutputDirectory = FullPath $OutputDirectory
foreach ($path in @($taskRoot, $OutputDirectory)) {
    if ((IsWithin $path $Repository) -or (IsWithin $path $ClientReferences)) {
        throw 'Build and output directories must be outside the source repository and live client.'
    }
    if (Test-Path -LiteralPath $path) { throw ('A fresh directory is required; nothing was deleted: ' + $path) }
}
if ((IsWithin $taskRoot $OutputDirectory) -or (IsWithin $OutputDirectory $taskRoot)) {
    throw 'Build and output directories must be separate siblings, not contain one another.'
}
$helper = Join-Path $PSScriptRoot 'package-pts-release.py'
$checker = Join-Path $PSScriptRoot 'pts-deploy.py'
if (-not (Test-Path -LiteralPath $helper) -or -not (Test-Path -LiteralPath $checker)) {
    throw 'The packaging helper and independent pts-deploy.py checker must be beside this script.'
}
New-Item -ItemType Directory -Path $taskRoot | Out-Null
New-Item -ItemType Directory -Path (Join-Path $taskRoot 'logs'),(Join-Path $taskRoot 'temp') | Out-Null

$savedEnvironment = @{}
$environmentNames = @('DOTNET_CLI_HOME','NUGET_PACKAGES','NUGET_HTTP_CACHE_PATH','DOTNET_CLI_TELEMETRY_OPTOUT',
    'DOTNET_SKIP_FIRST_TIME_EXPERIENCE','DOTNET_GENERATE_ASPNET_CERTIFICATE','DOTNET_NOLOGO',
    'MSBUILDDISABLENODEREUSE','DOTNET_CLI_USE_MSBUILD_SERVER','TEMP','TMP','MMOPP_JONDO_PROFILE','JONDO_EMULATOR_ROOT')
$environmentNames += @(Get-ChildItem Env: | Where-Object { $_.Name -match '^JONDO_' } | ForEach-Object { $_.Name })
foreach ($name in ($environmentNames | Select-Object -Unique)) {
    $savedEnvironment[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
}
$previousLocation = Get-Location
$results = New-Object System.Collections.Generic.List[object]
$utf8 = New-Object Text.UTF8Encoding($false)

function WriteJson([string] $Path, $Value) {
    [IO.File]::WriteAllText($Path, (ConvertTo-Json -InputObject $Value -Depth 8), $utf8)
}
function Invoke-Python([string[]] $Arguments) {
    & py -3 @Arguments
    if ($LASTEXITCODE -ne 0) { throw ('Python validation failed: ' + $Arguments[0]) }
}
function Invoke-DotnetStep([string] $Name, [string[]] $Arguments) {
    $log = Join-Path $taskRoot ('logs\' + $Name + '.log')
    $started = [DateTime]::UtcNow
    Write-Output ('Starting ' + $Name)
    $prior = $ErrorActionPreference
    try {
        # Windows PowerShell otherwise treats a native stderr warning as a terminating
        # error before the actual process exit code and complete test report are read.
        $ErrorActionPreference = 'Continue'
        & dotnet @Arguments *> $log
        $code = $LASTEXITCODE
    } finally { $ErrorActionPreference = $prior }
    $results.Add([pscustomobject]@{step=$Name;exit_code=$code;started_at_utc=$started.ToString('o');
        completed_at_utc=[DateTime]::UtcNow.ToString('o');log=$log;arguments=$Arguments})
    WriteJson (Join-Path $taskRoot 'build-results.json') $results.ToArray()
    Get-Content -LiteralPath $log -Tail 8
    if ($code -ne 0) { throw ('Build/test gate failed: ' + $Name + '. Log: ' + $log) }
}
function ReferenceInventory {
    $directories = @((Join-Path $ClientReferences 'MelonLoader\net6'),(Join-Path $ClientReferences 'MelonLoader\Il2CppAssemblies'))
    foreach ($directory in $directories) {
        Get-ChildItem -LiteralPath $directory -File -Filter '*.dll' | Sort-Object FullName | ForEach-Object {
            [pscustomobject]@{path=$_.FullName.Substring($ClientReferences.Length + 1).Replace('\','/');
                size=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}
        }
    }
}

try {
    foreach ($name in @($savedEnvironment.Keys)) {
        if ($name -match '^JONDO_') { [Environment]::SetEnvironmentVariable($name, $null, 'Process') }
    }
    $env:DOTNET_CLI_HOME = Join-Path $taskRoot 'dotnet-home'
    $env:NUGET_PACKAGES = Join-Path $taskRoot 'nuget-packages'
    $env:NUGET_HTTP_CACHE_PATH = Join-Path $taskRoot 'nuget-http-cache'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    $env:DOTNET_NOLOGO = '1'
    $env:MSBUILDDISABLENODEREUSE = '1'
    $env:DOTNET_CLI_USE_MSBUILD_SERVER = '0'
    $env:TEMP = Join-Path $taskRoot 'temp'
    $env:TMP = $env:TEMP
    $env:MMOPP_JONDO_PROFILE = Join-Path $taskRoot 'profile'
    $sdk = (& dotnet --version).Trim()
    if ($LASTEXITCODE -ne 0 -or [int]$sdk.Split('.')[0] -lt 10) { throw '.NET SDK 10 or later is required.' }
    Invoke-Python @($helper,'export','--repository',$Repository,'--source-sha',$SourceCommit,'--build-root',$taskRoot)
    $source = Join-Path $taskRoot 'source'
    $env:JONDO_EMULATOR_ROOT = $source
    Set-Location -LiteralPath $source
    $references = @(ReferenceInventory)
    WriteJson (Join-Path $taskRoot 'client-reference-provenance.json') $references
    $nugetPath = Join-Path $source 'NuGet.Config'
    if (Test-Path -LiteralPath $nugetPath) { throw 'Snapshot already has NuGet.Config; review its sources before adapting this builder.' }
    $fallback = Join-Path ([Environment]::GetFolderPath('UserProfile')) '.nuget\packages'
    $fallbackXml = if (Test-Path -LiteralPath $fallback) {
        '<add key="existing-read-only-cache" value="' + [Security.SecurityElement]::Escape($fallback) + '" />'
    } else { '' }
    $nuget = '<?xml version="1.0" encoding="utf-8"?><configuration><packageSources><clear/><add key="nuget.org" value="https://api.nuget.org/v3/index.json" /></packageSources><fallbackPackageFolders><clear/>' + $fallbackXml + '</fallbackPackageFolders></configuration>'
    [IO.File]::WriteAllText($nugetPath, $nuget, $utf8)
    $common = @('--nologo','-m:1','-nr:false','-p:SkipRootDeploy=true','-p:SkipModDeploy=true','-p:UseSharedCompilation=false')
    $versionArgs = @(('-p:Version=1.0.0-pts.' + $SourceCommit.Substring(0,12)),
        ('-p:InformationalVersion=' + $Version + '+' + $SourceCommit),('-p:SourceRevisionId=' + $SourceCommit),
        '-p:IncludeSourceRevisionInInformationalVersion=false')
    foreach ($mod in 'JondoFix','JondoModLoader','JondoOpenWorld','ModSources/Heroes','ModSources/Headhunters') {
        $name = Split-Path $mod -Leaf
        $project = Join-Path $source ($mod + '/' + $name + '.csproj')
        Invoke-DotnetStep ('client-' + $name) (@('build',$project,'-c','Release','--artifacts-path',
            (Join-Path $source 'host-artifacts\client-mods'),('-p:DofusClientDir=' + $ClientReferences)) + $common)
    }
    # No SkipTests flag: the repository's four-suite publish gate is required.
    Invoke-DotnetStep 'server-linux-publish' (@('publish',(Join-Path $source 'Jondo.Unity.Server\Jondo.Unity.Server.csproj'),
        '-c','Release','-r','linux-x64','--artifacts-path',(Join-Path $source 'host-artifacts\server')) + $versionArgs + $common)
    # Include Playerbots with every PTS release; the persistent PTS config enables it.
    foreach ($module in 'Heroes','Headhunters','Playerbots') {
        $id = $module.ToLowerInvariant()
        $package = Join-Path $taskRoot ('package\JondoEmu\mods\' + $id)
        New-Item -ItemType Directory -Force -Path $package | Out-Null
        $project = Join-Path $source ('ModSources/' + $module + '.Server/' + $module + '.Server.csproj')
        Invoke-DotnetStep ('server-mod-' + $id) (@('build',$project,'-c','Release','--artifacts-path',
            (Join-Path $source 'host-artifacts\server-mods'),'-p:StageServerMod=true',('-p:' + $module + 'PackageDirectory=' + $package)) + $common)
        $test = Join-Path $source ('ModSources/' + $module + '.Server/Tests/' + $module + '.Server.Tests.csproj')
        Invoke-DotnetStep ('test-mod-' + $id) (@('test',$test,'-c','Release','--artifacts-path',
            (Join-Path $source 'host-artifacts\module-tests'),'--logger',('trx;LogFileName=' + $id + '.trx'),
            '--results-directory',(Join-Path $taskRoot 'logs')) + $common)
    }
    if ($IncludeWindowsLauncher) {
        Invoke-DotnetStep 'launcher-win-publish' (@('publish',(Join-Path $source 'Jondo.Unity.Launcher\Jondo.Unity.Launcher.csproj'),
            '-c','Release','-r','win-x64','--self-contained','true','--artifacts-path',(Join-Path $source 'host-artifacts\launcher'),
            ('-p:JondoRepository=' + $ReleaseRepository)) + $versionArgs + $common)
    }
    $after = @(ReferenceInventory)
    if ((ConvertTo-Json -InputObject $references -Compress) -ne (ConvertTo-Json -InputObject $after -Compress)) {
        throw 'Client reference DLLs changed during the build. Keep the logs and retry in a fresh directory.'
    }
    Invoke-Python @($helper,'package','--repository',$Repository,'--source-sha',$SourceCommit,'--build-root',$taskRoot,'--version',$Version)
    $archive = Join-Path $taskRoot ('dist\JondoEmu-' + $Version + '-linux-x64.zip')
    $manifest = Join-Path $taskRoot 'dist\manifest-linux-x64.json'
    Invoke-Python @($checker,'--check-package','--version',$Version,'--source-sha',$SourceCommit,'--package',$archive,'--manifest',$manifest)
    WriteJson (Join-Path $taskRoot 'build-summary.json') ([pscustomobject]@{source_commit=$SourceCommit;version=$Version;
        sdk=$sdk;release_repository=$ReleaseRepository;package_checked=$true;native_linux_started=$false;game_client_tested=$false})
    New-Item -ItemType Directory -Path $OutputDirectory | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $taskRoot 'dist') -File | Copy-Item -Destination $OutputDirectory
    foreach ($name in 'build-results.json','build-summary.json','source-provenance.json','source-verification.json',
        'client-reference-provenance.json','package-result.json') {
        Copy-Item -LiteralPath (Join-Path $taskRoot $name) -Destination $OutputDirectory
    }
    Write-Output ('Verified release files: ' + $OutputDirectory)
    Write-Output ('Build logs and isolated sources: ' + $taskRoot)
} finally {
    Set-Location -LiteralPath $previousLocation.Path
    foreach ($name in $savedEnvironment.Keys) {
        [Environment]::SetEnvironmentVariable($name, $savedEnvironment[$name], 'Process')
    }
}
