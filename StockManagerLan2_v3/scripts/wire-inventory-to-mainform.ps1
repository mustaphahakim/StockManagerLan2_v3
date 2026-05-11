$projectRoot  = "C:\Users\IEP EULMA\Desktop\StockManagerLan2\src\StockManager.Client.WinForms"
$mainFormPath = Join-Path $projectRoot "MainForm.cs"

if (-not (Test-Path $mainFormPath)) {
    Write-Host "MainForm.cs not found: $mainFormPath"
    exit 1
}

$code = Get-Content $mainFormPath -Raw

# 1) Ensure inventoryTab is present in AddRange and header/rail

if ($code -notlike "*inventoryTab*") {
    Write-Host "inventoryTab identifier not found in file. Please send me the tab creation block from MainForm.cs."
} else {
    # Header/Rail replacement if still using old signature
    $oldHeaderRail = 'contentLayout.Controls.Add(BuildTopHeader(dashboardTab, productsTab, movementsTab, reportsTab, usersTab, settingsTab), 0, 0);'
    $oldRail       = 'shell.Controls.Add(BuildSideRail(dashboardTab, productsTab, movementsTab, reportsTab, usersTab, settingsTab), 1, 0);'

    $newHeaderRail = 'contentLayout.Controls.Add(BuildTopHeader(dashboardTab, productsTab, movementsTab, reportsTab, inventoryTab, usersTab, settingsTab), 0, 0);'
    $newRail       = 'shell.Controls.Add(BuildSideRail(dashboardTab, productsTab, movementsTab, reportsTab, inventoryTab, usersTab, settingsTab), 1, 0);'

    if ($code.Contains($oldHeaderRail)) {
        $code = $code.Replace($oldHeaderRail, $newHeaderRail)
        Write-Host "Updated BuildTopHeader line to include inventoryTab."
    } else {
        Write-Host "BuildTopHeader line already updated or different."
    }

    if ($code.Contains($oldRail)) {
        $code = $code.Replace($oldRail, $newRail)
        Write-Host "Updated BuildSideRail line to include inventoryTab."
    } else {
        Write-Host "BuildSideRail line already updated or different."
    }
}

# 2) Add AnnualInventoryControl creation after productsTab.Controls.Add(productsControl);

if ($code -notlike "*AnnualInventoryControl*") {
    $marker = "productsTab.Controls.Add(productsControl);"

    if ($code.Contains($marker)) {
        $insert = @"
            productsTab.Controls.Add(productsControl);

            // annual inventory page
            var annualInventoryControl = new AnnualInventoryControl();
            inventoryTab.Controls.Clear();
            inventoryTab.Controls.Add(annualInventoryControl);
"@

        $code = $code.Replace($marker, $insert)
        Write-Host "Added AnnualInventoryControl wiring after productsTab.Controls.Add(productsControl);"
    } else {
        Write-Host "Marker 'productsTab.Controls.Add(productsControl);' not found. Please send me that part of MainForm.cs."
    }
} else {
    Write-Host "AnnualInventoryControl already mentioned in MainForm.cs, skip wiring."
}

Set-Content -Path $mainFormPath -Value $code -Encoding UTF8
Write-Host "MainForm.cs updated."