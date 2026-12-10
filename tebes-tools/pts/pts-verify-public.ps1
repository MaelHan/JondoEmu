# Read-only transport proof from this workstation. No account, password, token or browser is used.
# All TLS handshakes use SslStream's default Windows certificate-chain and hostname validation.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Hostname,
    [Parameter(Mandatory=$true)][string]$ServerIp,
    [ValidateRange(1,30)][int]$TimeoutSeconds=5,
    [string]$ReportPath
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
if ($Hostname -notmatch '^[A-Za-z0-9.-]+$' -or
    [Uri]::CheckHostName($Hostname) -ne [UriHostNameType]::Dns -or -not $Hostname.Contains('.')) {
    throw 'Hostname must be an ASCII DNS hostname without a scheme, port or path.'
}
$address=$null
if (-not [Net.IPAddress]::TryParse($ServerIp,[ref]$address)) { throw 'ServerIp must be a numeric IP address.' }
$timeoutMs=$TimeoutSeconds*1000
$started=[DateTimeOffset]::UtcNow
if ([string]::IsNullOrWhiteSpace($ReportPath)) {
    $ReportPath=Join-Path $PSScriptRoot ('validation-temp\network-proof-'+$started.ToString('yyyyMMddTHHmmssfffZ')+'.json')
}
$ReportPath=[IO.Path]::GetFullPath($ReportPath)
$checks=[Collections.Generic.List[object]]::new()
$wrongHostname='pts-verification-wrong-host.invalid'

function Get-CertificateRecord([Net.Security.SslStream]$Stream) {
    $cert=[Security.Cryptography.X509Certificates.X509Certificate2]::new($Stream.RemoteCertificate)
    $sha=[Security.Cryptography.SHA256]::Create()
    try {
        [ordered]@{
            Subject=$cert.Subject
            Issuer=$cert.Issuer
            Sha256=([BitConverter]::ToString($sha.ComputeHash($cert.RawData))).Replace('-','').ToLowerInvariant()
            NotBeforeUtc=$cert.NotBefore.ToUniversalTime().ToString('o')
            NotAfterUtc=$cert.NotAfter.ToUniversalTime().ToString('o')
            Protocol=$Stream.SslProtocol.ToString()
            Cipher=$Stream.CipherAlgorithm.ToString()
            CipherStrength=$Stream.CipherStrength
            WindowsChainAndHostnameValidated=$true
            CertificateRevocationChecked=$true
        }
    } finally {
        $sha.Dispose()
        $cert.Dispose()
    }
}

function Open-VerifiedTls([int]$Port,[string]$TlsHostname) {
    $tcp=[Net.Sockets.TcpClient]::new($address.AddressFamily)
    $ssl=$null
    try {
        $connection=$tcp.ConnectAsync($address,$Port)
        if (-not $connection.Wait($timeoutMs)) { throw [TimeoutException]::new('TCP connect timed out.') }
        $tcp.ReceiveTimeout=$timeoutMs
        $tcp.SendTimeout=$timeoutMs
        # No custom validation callback and no certificate pin that could replace system trust.
        $ssl=[Net.Security.SslStream]::new($tcp.GetStream(),$false)
        $ssl.ReadTimeout=$timeoutMs
        $ssl.WriteTimeout=$timeoutMs
        $authentication=$ssl.AuthenticateAsClientAsync(
            $TlsHostname,
            [Security.Cryptography.X509Certificates.X509CertificateCollection]::new(),
            [Security.Authentication.SslProtocols]::None,
            $true
        )
        if (-not $authentication.Wait($timeoutMs)) { throw [TimeoutException]::new('TLS authentication timed out.') }
        if (-not $ssl.IsAuthenticated -or -not $ssl.IsEncrypted) {
            throw [Security.Authentication.AuthenticationException]::new('The TLS session is not authenticated and encrypted.')
        }
        [pscustomobject]@{Tcp=$tcp; Ssl=$ssl; Certificate=(Get-CertificateRecord $ssl)}
    } catch {
        if ($null -ne $ssl) { $ssl.Dispose() }
        $tcp.Close()
        throw
    }
}

function Get-FailureRecord([Exception]$Exception) {
    $current=$Exception
    $authenticationFailure=$false
    $socketError=$null
    $types=[Collections.Generic.List[string]]::new()
    for ($depth=0; $null -ne $current -and $depth -lt 12; $depth++) {
        $types.Add($current.GetType().FullName)
        if ($current -is [Security.Authentication.AuthenticationException]) { $authenticationFailure=$true }
        if ($current -is [Net.Sockets.SocketException]) { $socketError=$current.SocketErrorCode.ToString() }
        $current=$current.InnerException
    }
    [ordered]@{
        ExceptionTypes=@($types.ToArray())
        AuthenticationRejected=$authenticationFailure
        SocketError=$socketError
        Message=$Exception.GetBaseException().Message
    }
}

function Get-VerifiedHttp([string]$Path) {
    if (-not $Path.StartsWith('/') -or $Path -match '[\r\n ]') { throw 'Invalid probe path.' }
    $session=Open-VerifiedTls 443 $Hostname
    $buffer=[byte[]]::new(8192)
    $bodyStream=[IO.MemoryStream]::new()
    try {
        # HTTP/1.0 + Connection: close avoids chunked framing; no cookies or credentials are sent.
        $crlf=([string][char]13+[char]10)
        $request=[string]::Join($crlf,@(
            "GET $Path HTTP/1.0",
            "Host: $Hostname",
            'Connection: close',
            'Accept-Encoding: identity',
            'User-Agent: DofusInfinite-PTS-TransportProof/1',
            '',
            ''
        ))
        $requestBytes=[Text.Encoding]::ASCII.GetBytes($request)
        $session.Ssl.Write($requestBytes,0,$requestBytes.Length)
        $session.Ssl.Flush()
        while (($read=$session.Ssl.Read($buffer,0,$buffer.Length)) -gt 0) {
            $bodyStream.Write($buffer,0,$read)
            if ($bodyStream.Length -gt 1048576) { throw 'HTTP proof response exceeded 1 MiB.' }
        }
        $response=[Text.Encoding]::UTF8.GetString($bodyStream.ToArray())
        $separator=$response.IndexOf($crlf+$crlf,[StringComparison]::Ordinal)
        if ($separator -lt 0) { throw 'Incomplete HTTP response headers.' }
        $headers=$response.Substring(0,$separator)
        $status=[regex]::Match($headers,'^HTTP/1\.[01] ([0-9]{3})(?:[ \r\n]|$)')
        if (-not $status.Success) { throw 'Invalid HTTP response status line.' }
        if ($headers -match '(?im)^Transfer-Encoding:\s*chunked') {
            throw 'Unexpected chunked response to an HTTP/1.0 probe.'
        }
        [pscustomobject]@{
            StatusCode=[int]$status.Groups[1].Value
            Body=$response.Substring($separator+4)
            Certificate=$session.Certificate
        }
    } finally {
        $bodyStream.Dispose()
        $session.Ssl.Dispose()
        $session.Tcp.Close()
    }
}

function Add-Check([string]$Name,[bool]$Passed,$Evidence) {
    $checks.Add([ordered]@{Name=$Name; Passed=$Passed; Evidence=$Evidence})
    $label=if($Passed){'PASS'}else{'FAIL'}
    Write-Output ("{0}: {1}" -f $Name,$label)
}

# DNS is checked separately; every connection below is pinned to the supplied IP.
try {
    $resolved=@([Net.Dns]::GetHostAddresses($Hostname) | ForEach-Object {$_.ToString()})
    Add-Check 'dns-target' ($resolved -contains $address.ToString()) ([ordered]@{Addresses=$resolved; Expected=$address.ToString()})
} catch {
    Add-Check 'dns-target' $false (Get-FailureRecord $_.Exception)
}

$verifiedPorts=@{}
foreach ($port in @(443,15555,15556,16337,15882)) {
    $session=$null
    try {
        $session=Open-VerifiedTls $port $Hostname
        $verifiedPorts[$port]=$true
        Add-Check ("tls-"+$port) $true $session.Certificate
    } catch {
        $verifiedPorts[$port]=$false
        Add-Check ("tls-"+$port) $false (Get-FailureRecord $_.Exception)
    } finally {
        if ($null -ne $session) { $session.Ssl.Dispose(); $session.Tcp.Close() }
    }
    $session=$null
    try {
        $session=Open-VerifiedTls $port $wrongHostname
        Add-Check ("wrong-hostname-"+$port) $false ([ordered]@{Reason='An incorrect hostname was accepted.'})
    } catch {
        $failure=Get-FailureRecord $_.Exception
        # A network failure is not evidence that hostname validation rejected the certificate.
        $passed=([bool]$verifiedPorts[$port] -and [bool]$failure.AuthenticationRejected)
        Add-Check ("wrong-hostname-"+$port) $passed $failure
    } finally {
        if ($null -ne $session) { $session.Ssl.Dispose(); $session.Tcp.Close() }
    }
}

foreach ($port in @(5555,5556,6337,8888,15881)) {
    $tcp=[Net.Sockets.TcpClient]::new($address.AddressFamily)
    try {
        $connection=$tcp.ConnectAsync($address,$port)
        if (-not $connection.Wait($timeoutMs)) {
            Add-Check ("raw-port-"+$port) $true ([ordered]@{Reachable=$false; Result='TimedOut'; TimeoutSeconds=$TimeoutSeconds})
        } else {
            Add-Check ("raw-port-"+$port) $false ([ordered]@{Reachable=$true; Result='TCP connection succeeded; no data was sent.'})
        }
    } catch {
        $failure=Get-FailureRecord $_.Exception
        $inaccessible=$failure.SocketError -in @('ConnectionRefused','TimedOut')
        Add-Check ("raw-port-"+$port) $inaccessible $failure
    } finally {
        $tcp.Close()
    }
}

try {
    $response=Get-VerifiedHttp '/'
    Add-Check 'https-maintenance-page' ($response.StatusCode -eq 200) ([ordered]@{StatusCode=$response.StatusCode})
} catch {
    Add-Check 'https-maintenance-page' $false (Get-FailureRecord $_.Exception)
}

try {
    $response=Get-VerifiedHttp '/api/estado'
    $health=$null
    if ($response.StatusCode -eq 200) {
        try { $health=$response.Body | ConvertFrom-Json } catch { throw 'Health response was not valid JSON.' }
    }
    $gateway=$false
    if ($null -ne $health -and $null -ne $health.PSObject.Properties['publicGateway']) {
        $gateway=($health.publicGateway -is [bool] -and $health.publicGateway -eq $true)
    }
    Add-Check 'admin-health-public-gateway' ($response.StatusCode -eq 200 -and $gateway) ([ordered]@{
        StatusCode=$response.StatusCode
        PublicGateway=$gateway
        Perspective='Current workstation IP; access as the configured maintainer is expected.'
    })
} catch {
    Add-Check 'admin-health-public-gateway' $false (Get-FailureRecord $_.Exception)
}

# These existing admin/QA endpoints are read-only GET probes. No login/register/command route is used.
foreach ($path in @('/api/registro','/api/conectados','/api/presos','/api/niveles-monstruos','/api/test/logs')) {
    try {
        $response=Get-VerifiedHttp $path
        Add-Check ("blocked-route "+$path) ($response.StatusCode -eq 404) ([ordered]@{StatusCode=$response.StatusCode})
    } catch {
        Add-Check ("blocked-route "+$path) $false (Get-FailureRecord $_.Exception)
    }
}

$failed=@($checks | Where-Object {-not $_.Passed})
$report=[ordered]@{
    Format=1
    StartedUtc=$started.ToString('o')
    FinishedUtc=[DateTimeOffset]::UtcNow.ToString('o')
    Workstation=$env:COMPUTERNAME
    Hostname=$Hostname
    ServerIp=$address.ToString()
    AddressFamily=$address.AddressFamily.ToString()
    TimeoutSeconds=$TimeoutSeconds
    Scope='Direct probes from this workstation to the supplied IP. No proxy, account, password, token or browser. Response bodies are not saved.'
    AllPassed=($failed.Count -eq 0)
    CheckCount=$checks.Count
    FailedCount=$failed.Count
    Checks=$checks.ToArray()
}
$parent=Split-Path -Parent $ReportPath
$null=New-Item -ItemType Directory -Path $parent -Force
$temporary=$ReportPath+'.partial'
try {
    [IO.File]::WriteAllText($temporary,($report | ConvertTo-Json -Depth 12),[Text.UTF8Encoding]::new($false))
    Move-Item -LiteralPath $temporary -Destination $ReportPath -Force
} finally {
    if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force }
}
[ordered]@{AllPassed=$report.AllPassed; CheckCount=$checks.Count; FailedCount=$failed.Count; Report=$ReportPath} | ConvertTo-Json
if ($failed.Count -ne 0) { exit 1 }
exit 0
