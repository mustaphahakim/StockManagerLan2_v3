$ErrorActionPreference = 'Stop'

$workspaceRoot = Split-Path -Parent $PSScriptRoot
$serverConfig = Join-Path $workspaceRoot 'src\StockManager.Server.Service\App.config'
$clientConfig = Join-Path $workspaceRoot 'src\StockManager.Client.WinForms\App.config'

[xml]$serverConfigXml = Get-Content $serverConfig
[xml]$clientConfigXml = Get-Content $clientConfig

$listenIp = ($serverConfigXml.configuration.appSettings.add | Where-Object { $_.key -eq 'ListenIp' }).value
$listenPort = ($serverConfigXml.configuration.appSettings.add | Where-Object { $_.key -eq 'ListenPort' }).value
$apiBaseUrl = ($clientConfigXml.configuration.appSettings.add | Where-Object { $_.key -eq 'ApiBaseUrl' }).value.TrimEnd('/')
$localPingUrl = "http://127.0.0.1:$listenPort/api/settings/ping"
$networkPingUrl = $apiBaseUrl + '/api/settings/ping'
$networkHost = ([uri]$apiBaseUrl).Host

Write-Host "ListenIp: $listenIp"
Write-Host "ListenPort: $listenPort"
Write-Host "ApiBaseUrl: $apiBaseUrl"
Write-Host "ConfiguredNetworkHost: $networkHost"

$localCheck = Test-NetConnection -ComputerName '127.0.0.1' -Port ([int]$listenPort) -WarningAction SilentlyContinue

Write-Host ("127.0.0.1:{0} => {1}" -f $listenPort, $localCheck.TcpTestSucceeded)

try {
    $localResponse = Invoke-WebRequest -Uri $localPingUrl -UseBasicParsing -TimeoutSec 5
    Write-Host "Local ping endpoint succeeded:" -ForegroundColor Green
    Write-Host $localResponse.Content
} catch {
    Write-Host ("Local ping endpoint failed: {0}" -f $localPingUrl) -ForegroundColor Red
    throw
}

try {
    $networkResponse = Invoke-WebRequest -Uri $networkPingUrl -UseBasicParsing -TimeoutSec 5
    Write-Host "Configured network endpoint succeeded:" -ForegroundColor Green
    Write-Host $networkResponse.Content
} catch {
    Write-Host ("Warning: configured network endpoint did not respond: {0}" -f $networkPingUrl) -ForegroundColor Yellow
}
