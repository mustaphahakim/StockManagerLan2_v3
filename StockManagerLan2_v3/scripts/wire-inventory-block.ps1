$projectRoot  = "C:\Users\IEP EULMA\Desktop\StockManagerLan2\src\StockManager.Client.WinForms"
$mainFormPath = Join-Path $projectRoot "MainForm.cs"

if (-not (Test-Path $mainFormPath)) {
    Write-Host "MainForm.cs not found: $mainFormPath"
    exit 1
}

$code = Get-Content $mainFormPath -Raw

if ($code -like "*AnnualInventoryControl*") {
    Write-Host "AnnualInventoryControl already wired in MainForm.cs, skip."
} else {

    $markerBlock = @"
            _productsControl = new ProductsControl();
            _productsControl.SearchRequested += async (s, e) => await LoadProductsAsync();
            _productsControl.ResetRequested += async (s, e) => await LoadProductsAsync();
            _productsControl.AddRequested += (s, e) => EditProduct(null);
            _productsControl.DeleteRequested += (s, e) => DeleteSelectedProduct();
            _productsControl.DeleteAllRequested += async (s, e) => await DeleteAllProductsAsync();
            _productsControl.ImportExcelRequested += async (s, e) => await ImportProductsExcelAsync();
            _productsControl.ExportExcelRequested += (s, e) => ExportProductsExcel();
            productsTab.Controls.Add(_productsControl);

            _gridMovements = CreateGrid();
            movementsTab.Controls.Add(BuildMovementsPage());

            reportsTab.Controls.Add(BuildReportsPage());

            _gridUsers = CreateGrid();
            usersTab.Controls.Add(BuildUsersPage());

            settingsTab.Controls.Add(BuildSettingsPanel());
            _tabs.SelectedIndexChanged += (s, e) => UpdateNavigationState();
            UpdateNavigationState();

            Load += async (s, e) => await InitializeDataAsync();
        }
"@

    $replacementBlock = @"
            _productsControl = new ProductsControl();
            _productsControl.SearchRequested += async (s, e) => await LoadProductsAsync();
            _productsControl.ResetRequested += async (s, e) => await LoadProductsAsync();
            _productsControl.AddRequested += (s, e) => EditProduct(null);
            _productsControl.DeleteRequested += (s, e) => DeleteSelectedProduct();
            _productsControl.DeleteAllRequested += async (s, e) => await DeleteAllProductsAsync();
            _productsControl.ImportExcelRequested += async (s, e) => await ImportProductsExcelAsync();
            _productsControl.ExportExcelRequested += (s, e) => ExportProductsExcel();
            productsTab.Controls.Add(_productsControl);

            // annual inventory page
            var annualInventoryControl = new AnnualInventoryControl();
            inventoryTab.Controls.Clear();
            inventoryTab.Controls.Add(annualInventoryControl);

            _gridMovements = CreateGrid();
            movementsTab.Controls.Add(BuildMovementsPage());

            reportsTab.Controls.Add(BuildReportsPage());

            _gridUsers = CreateGrid();
            usersTab.Controls.Add(BuildUsersPage());

            settingsTab.Controls.Add(BuildSettingsPanel());
            _tabs.SelectedIndexChanged += (s, e) => UpdateNavigationState();
            UpdateNavigationState();

            Load += async (s, e) => await InitializeDataAsync();
        }
"@

    if ($code.Contains($markerBlock)) {
        $code = $code.Replace($markerBlock, $replacementBlock)
        Write-Host "Inserted AnnualInventoryControl wiring block after products tab setup."
    } else {
        Write-Host "Marker block not found. Please ensure the block matches exactly what's in MainForm.cs."
    }
}

Set-Content -Path $mainFormPath -Value $code -Encoding UTF8
Write-Host "MainForm.cs updated."