$projectRoot  = "C:\Users\IEP EULMA\Desktop\StockManagerLan2\src\StockManager.Client.WinForms"
$mainFormPath = Join-Path $projectRoot "MainForm.cs"

if (-not (Test-Path $mainFormPath)) {
    Write-Host "MainForm.cs not found: $mainFormPath"
    exit 1
}

# نقرأ الملف كسطور منفصلة
$lines = Get-Content $mainFormPath

$markerLine = '            productsTab.Controls.Add(_productsControl);'
$insertLines = @(
'',
'            // annual inventory page',
'            var annualInventoryControl = new AnnualInventoryControl();',
'            inventoryTab.Controls.Clear();',
'            inventoryTab.Controls.Add(annualInventoryControl);'
)

if ($lines -join "`n" -like "*AnnualInventoryControl*") {
    Write-Host "AnnualInventoryControl already exists in MainForm.cs, skip."
} else {
    $index = $lines.IndexOf($markerLine)
    if ($index -ge 0) {
        Write-Host "Marker line found at index $index. Inserting inventory block..."
        $before = $lines[0..$index]
        $after  = $lines[($index + 1)..($lines.Count - 1)]
        $newLines = @()
        $newLines += $before
        $newLines += $insertLines
        $newLines += $after
        Set-Content -Path $mainFormPath -Value $newLines -Encoding UTF8
        Write-Host "MainForm.cs updated with AnnualInventoryControl block."
    } else {
        Write-Host "Marker line not found. Please copy exactly the line with productsTab.Controls.Add(_productsControl); including spaces."
    }
}