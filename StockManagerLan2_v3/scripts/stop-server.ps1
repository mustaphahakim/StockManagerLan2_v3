$ErrorActionPreference = 'Stop'

$workspaceRoot = Split-Path -Parent $PSScriptRoot
$serverExe = Join-Path $workspaceRoot 'src\StockManager.Server.Service\bin\Release\net48\StockManager.Server.Service.exe'

$processes = Get-Process -Name 'StockManager.Server.Service' -ErrorAction SilentlyContinue

if (-not $processes) {
    Write-Host "No running server process was found." -ForegroundColor Yellow
    return
}

$ids = @($processes | ForEach-Object { $_.Id })
Stop-Process -Id $ids -Force
Write-Host "Server stopped. PID: $($ids -join ', ')" -ForegroundColor Green
