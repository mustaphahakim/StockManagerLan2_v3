$projectRoot  = "C:\Users\IEP EULMA\Desktop\StockManagerLan2\src\StockManager.Client.WinForms"
$mainFormPath = Join-Path $projectRoot "MainForm.cs"

if (-not (Test-Path $mainFormPath)) {
    Write-Host "MainForm.cs not found: $mainFormPath"
    exit 1
}

$code = Get-Content $mainFormPath -Raw

$old = "_dashboardControl.InventoryRequested += (s, e) => NavigateToTab(productsTab);"
$new = "_dashboardControl.InventoryRequested += (s, e) => NavigateToTab(inventoryTab);"

if ($code.Contains($new)) {
    Write-Host "InventoryRequested already points to inventoryTab. Nothing to change."
} elseif ($code.Contains($old)) {
    $code = $code.Replace($old, $new)
    Write-Host "Replaced NavigateToTab(productsTab) with NavigateToTab(inventoryTab) for InventoryRequested."
} else {
    Write-Host "Could not find the InventoryRequested line. Please send me that line from MainForm.cs."
}

Set-Content -Path $mainFormPath -Value $code -Encoding UTF8
Write-Host "MainForm.cs updated."