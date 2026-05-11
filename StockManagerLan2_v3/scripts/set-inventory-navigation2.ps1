$projectRoot  = "C:\Users\IEP EULMA\Desktop\StockManagerLan2\src\StockManager.Client.WinForms"
$mainFormPath = Join-Path $projectRoot "MainForm.cs"

if (-not (Test-Path $mainFormPath)) {
    Write-Host "MainForm.cs not found: $mainFormPath"
    exit 1
}

$code = Get-Content $mainFormPath -Raw

$old = "            _dashboardControl.InventoryRequested += (s, e) => NavigateToTab(_productsTab);"
$new = "            _dashboardControl.InventoryRequested += (s, e) => NavigateToTab(inventoryTab);"

if ($code.Contains($new)) {
    Write-Host "InventoryRequested already points to inventoryTab. Nothing to change."
} elseif ($code.Contains($old)) {
    $code = $code.Replace($old, $new)
    Write-Host "Replaced NavigateToTab(_productsTab) with NavigateToTab(inventoryTab) for InventoryRequested."
} else {
    Write-Host "Could not find the exact InventoryRequested line. Please check spacing or send me that block again if needed."
}

Set-Content -Path $mainFormPath -Value $code -Encoding UTF8
Write-Host "MainForm.cs updated."