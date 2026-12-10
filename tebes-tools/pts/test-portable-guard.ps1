#requires -Version 5.1
[CmdletBinding()]
param([string] $TemplatePath = (Join-Path $PSScriptRoot 'portable-templates\Lancer-PTS.ps1.in'))
$ErrorActionPreference = 'Stop'
$tokens = $null
$parseErrors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($TemplatePath,[ref]$tokens,[ref]$parseErrors)
if ($parseErrors.Count -gt 0) { throw ($parseErrors | Out-String) }
$definition = $ast.Find({ param($node)
    $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Assert-PtsLauncherSession'
},$true)
if ($null -eq $definition) { throw 'Launcher session guard missing.' }
# Only load the guard function; the profile/launcher body is never executed.
. ([ScriptBlock]::Create($definition.Extent.Text))
$expected = 'D:\PTS-Test\Jondo Emulator Launcher.exe'
$session = [Diagnostics.Process]::GetCurrentProcess().SessionId
$script:guardProcesses = @()
function Get-Process {
    [CmdletBinding()]
    param([string] $Name)
    if ($Name -ne 'Jondo Emulator Launcher') { throw ('Unexpected process query: ' + $Name) }
    $script:guardProcesses
}
$checks = 0
function Check-Guard {
    param([string] $Name,[object[]] $Processes,[bool] $MustBlock,[string] $Detail = '')
    $script:guardProcesses = $Processes
    $blocked = $false
    try { Assert-PtsLauncherSession -ExpectedLauncher $expected }
    catch {
        if (-not $_.Exception.Message.Contains('Un autre lanceur Jondo est deja ouvert')) { throw }
        if ($Detail.Length -gt 0 -and -not $_.Exception.Message.Contains($Detail)) { throw 'Missing actionable process detail.' }
        $blocked = $true
    }
    if ($blocked -ne $MustBlock) { throw ('Wrong guard outcome: ' + $Name) }
    $script:checks++
    Write-Output ('PASS ' + $Name)
}
Check-Guard -Name 'no launcher' -Processes @() -MustBlock $false
Check-Guard -Name 'same kit activates normally' -Processes @(
    [pscustomobject]@{Id=101;SessionId=$session;Path=$expected}
) -MustBlock $false
Check-Guard -Name 'same kit case-insensitive path' -Processes @(
    [pscustomobject]@{Id=102;SessionId=$session;Path=$expected.ToLowerInvariant()}
) -MustBlock $false
$upstream = 'C:\Program Files\JondoEmu\Jondo Emulator Launcher.exe'
Check-Guard -Name 'upstream launcher blocked with its path' -Processes @(
    [pscustomobject]@{Id=103;SessionId=$session;Path=$upstream}
) -MustBlock $true -Detail $upstream
Check-Guard -Name 'other Windows session ignored' -Processes @(
    [pscustomobject]@{Id=104;SessionId=($session+1);Path=$upstream}
) -MustBlock $false
Check-Guard -Name 'unknown executable path blocks safely' -Processes @(
    [pscustomobject]@{Id=105;SessionId=$session;Path=$null}
) -MustBlock $true -Detail 'PID 105'
Check-Guard -Name 'mixed same kit and other launcher blocked' -Processes @(
    [pscustomobject]@{Id=106;SessionId=$session;Path=$expected},
    [pscustomobject]@{Id=107;SessionId=$session;Path=$upstream}
) -MustBlock $true -Detail $upstream
Write-Output ($checks.ToString() + '/7 launcher session guard checks passed; no profile or application started.')
