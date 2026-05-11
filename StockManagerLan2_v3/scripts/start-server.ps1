$ErrorActionPreference = 'Stop'

$workspaceRoot = Split-Path -Parent $PSScriptRoot
$serverExe = Join-Path $workspaceRoot 'src\StockManager.Server.Service\bin\Release\net48\StockManager.Server.Service.exe'
$serverConfig = Join-Path $workspaceRoot 'src\StockManager.Server.Service\App.config'
$clientConfig = Join-Path $workspaceRoot 'src\StockManager.Client.WinForms\App.config'

if (-not (Test-Path $serverExe)) {
    throw "Server executable was not found: $serverExe"
}

[xml]$serverConfigXml = Get-Content $serverConfig
[xml]$clientConfigXml = Get-Content $clientConfig

$listenPort = ($serverConfigXml.configuration.appSettings.add | Where-Object { $_.key -eq 'ListenPort' }).value
$apiBaseUrl = ($clientConfigXml.configuration.appSettings.add | Where-Object { $_.key -eq 'ApiBaseUrl' }).value.TrimEnd('/')
$localPingUrl = "http://127.0.0.1:$listenPort/api/settings/ping"
$networkPingUrl = $apiBaseUrl + '/api/settings/ping'

$existingProcess = Get-Process -Name 'StockManager.Server.Service' -ErrorAction SilentlyContinue | Select-Object -First 1

if ($existingProcess) {
    Write-Host "Server is already running. PID: $($existingProcess.Id)" -ForegroundColor Yellow
} else {
    $process = Start-Process -FilePath $serverExe -WorkingDirectory (Split-Path $serverExe -Parent) -PassThru -WindowStyle Hidden
    Write-Host "Server started. PID: $($process.Id)" -ForegroundColor Green
    Start-Sleep -Seconds 2
}

Write-Host "Checking port $listenPort and local ping endpoint..." -ForegroundColor Cyan

$portReady = $false
for ($attempt = 1; $attempt -le 10; $attempt++) {
    $portCheck = Test-NetConnection -ComputerName '127.0.0.1' -Port ([int]$listenPort) -WarningAction SilentlyContinue
    if ($portCheck.TcpTestSucceeded) {
        $portReady = $true
        break
    }

    Start-Sleep -Milliseconds 500
}

if (-not $portReady) {
    throw "Server did not start listening on port $listenPort."
}

$response = Invoke-WebRequest -Uri $localPingUrl -UseBasicParsing -TimeoutSec 5
Write-Host "Server check succeeded: $localPingUrl" -ForegroundColor Green
Write-Host $response.Content

try {
    $networkResponse = Invoke-WebRequest -Uri $networkPingUrl -UseBasicParsing -TimeoutSec 5
    Write-Host "Network endpoint also succeeded: $networkPingUrl" -ForegroundColor Green
    Write-Host $networkResponse.Content
} catch {
    Write-Host "Warning: local server works, but the configured network endpoint did not respond yet: $networkPingUrl" -ForegroundColor Yellow
}
