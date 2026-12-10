[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)]
    [ValidateSet('Start','Stop','Restart','Status')]
    [string]$Action,
    [string]$ServerIp = '62.83.157.68',
    [string]$IdentityFile = (Join-Path $env:USERPROFILE '.ssh\dofus_infinite_pts_ed25519')
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)

try {
    $address = $null
    if (-not [Net.IPAddress]::TryParse($ServerIp, [ref]$address)) { throw 'Adresse IP du VPS invalide.' }
    if (-not (Test-Path -LiteralPath $IdentityFile -PathType Leaf)) {
        throw 'Clé SSH PTS introuvable sur ce compte Windows.'
    }
    $null = Get-Command ssh.exe -ErrorAction Stop
    $labels = @{ Start='Démarrage'; Stop='Arrêt'; Restart='Redémarrage'; Status='Lecture de l''état' }
    Write-Host ($labels[$Action] + ' du PTS...')
    if ($Action -eq 'Start' -or $Action -eq 'Restart') {
        Write-Host 'Le serveur sera ouvert après validation de son état. Cela peut prendre quelques minutes.'
    }
    $sshArgs = @('-i', $IdentityFile, '-o', 'BatchMode=yes', '-o', 'StrictHostKeyChecking=yes',
        '-o', 'ConnectTimeout=10', '-o', 'ServerAliveInterval=15', '-o', 'ServerAliveCountMax=3',
        "root@$ServerIp", ('/usr/local/sbin/pts-control ' + $Action.ToLowerInvariant()))
    $output = & ssh.exe @sshArgs
    $sshExit = $LASTEXITCODE
    if (-not $output) { throw 'Le VPS n''a pas renvoyé de résultat. Vérifiez la connexion SSH.' }
    $result = ($output -join "`n") | ConvertFrom-Json
    if ($result.PSObject.Properties.Name -contains 'message') { Write-Host $result.message }
    if (-not $result.ok -or $sshExit -ne 0) { exit 1 }
    $states = @{ active='En marche'; inactive='Arrêté'; failed='Arrêté / erreur'; activating='Démarrage'; deactivating='Arrêt en cours'; unknown='Inconnu' }
    Write-Host ('Jeu         : ' + $states[$result.game])
    Write-Host ('Passerelle  : ' + $states[$result.gateway])
    Write-Host ('Accès       : ' + $(if ($result.access_open) { 'Ouvert' } else { 'Maintenance / fermé aux joueurs' }))
    Write-Host ('API du jeu  : ' + $(if ($result.ready) { 'Prête' } else { 'Indisponible ou en attente' }))
    if ($result.version) { Write-Host ('Version     : ' + $result.version) }
    if ($result.busy) { Write-Host 'Opération   : mise à jour, sauvegarde ou commande en cours' }
    exit 0
}
catch {
    Write-Host ('Erreur : ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
