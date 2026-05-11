$projectRoot  = "C:\Users\IEP EULMA\Desktop\StockManagerLan2\src\StockManager.Client.WinForms"
$mainFormPath = Join-Path $projectRoot "MainForm.cs"

if (-not (Test-Path $mainFormPath)) {
    Write-Host "MainForm.cs not found: $mainFormPath"
    exit 1
}

$code = Get-Content $mainFormPath -Raw

# إذا كان السطر موجودًا مسبقًا لا نفعل شيئًا
if ($code -like "*var inventoryTab = new TabPage();*") {
    Write-Host "inventoryTab local variable already exists, skip."
}
else {
    # نستخدم marker هو السطر الذي أرسلته لي
    $marker = '            contentLayout.Controls.Add(BuildTopHeader(dashboardTab, productsTab, movementsTab, reportsTab, inventoryTab, usersTab, settingsTab), 0, 0);'

    if ($code.Contains($marker)) {
        Write-Host "Marker found. Inserting inventoryTab creation before it."

        $insertText = @"
            var inventoryTab = new TabPage();
$marker
"@

        # نستبدل السطر marker بنسخة فيها إنشاء inventoryTab قبله
        $code = $code.Replace($marker, $insertText)
    }
    else {
        Write-Host "Marker line not found. Please send me more lines around the BuildTopHeader call."
    }
}

Set-Content -Path $mainFormPath -Value $code -Encoding UTF8
Write-Host "MainForm.cs updated."