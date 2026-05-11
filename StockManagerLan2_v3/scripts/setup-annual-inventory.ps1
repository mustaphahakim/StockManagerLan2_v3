# =========================
# إعداد المسارات (المجلد الجديد)
# =========================

$projectRoot   = "C:\Users\IEP EULMA\Desktop\StockManagerLan2\src\StockManager.Client.WinForms"
$mainFormPath  = Join-Path $projectRoot "MainForm.cs"
$inventoryCtrl = Join-Path $projectRoot "AnnualInventoryControl.cs"

# =========================
# 1) إنشاء AnnualInventoryControl.cs إذا لم يكن موجودًا
# =========================

if (-not (Test-Path $inventoryCtrl)) {
    Write-Host "إنشاء الملف AnnualInventoryControl.cs ..."

$inventoryCode = @"
using System;
using System.Drawing;
using System.Windows.Forms;

namespace StockManager.Client.WinForms
{
    public class AnnualInventoryControl : UserControl
    {
        private TextBox txtYear;
        private Button btnStartNew;
        private Button btnOpenLast;
        private Button btnExportDiffExcel;
        private DataGridView gridInventory;

        public AnnualInventoryControl()
        {
            InitializeLayout();
        }

        private void InitializeLayout()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.FromArgb(243, 249, 248);
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16),
                BackColor = this.BackColor
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));   // رأس الجرد
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));  // سنة الجرد + الأزرار
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // جدول الجرد

            // رأس الجرد (عنوان + وصف)
            var headerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(18, 92, 89),
                Padding = new Padding(22, 18, 22, 14)
            };

            var lblHeader = new Label
            {
                Dock = DockStyle.Top,
                Height = 34,
                Text = "الجرد السنوي",
                Font = new Font("Tahoma", 18F, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleRight
            };

            var lblSubtitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Text = "الجرد يأخذ لقطة من الكميات ثم تسجَّل الكمية المعدودة لإظهار الفروقات.",
                Font = new Font("Tahoma", 9F),
                ForeColor = Color.FromArgb(219, 241, 239),
                TextAlign = ContentAlignment.MiddleRight
            };

            headerPanel.Controls.Add(lblSubtitle);
            headerPanel.Controls.Add(lblHeader);

            // شريط سنة الجرد + الأزرار
            var yearPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                BackColor = Color.White,
                Padding = new Padding(18, 12, 18, 12)
            };
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25)); // الفروقات Excel
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25)); // فتح آخر جرد
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25)); // بدء جرد جديد
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25)); // سنة الجرد

            txtYear = new TextBox
            {
                Dock = DockStyle.Fill,
                TextAlign = HorizontalAlignment.Right,
                Text = DateTime.Now.Year.ToString()
            };

            btnStartNew = new Button
            {
                Text = "بدء جرد جديد",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            btnOpenLast = new Button
            {
                Text = "فتح آخر جرد",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 245, 245),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat
            };

            btnExportDiffExcel = new Button
            {
                Text = "الفروقات Excel",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(224, 248, 236),
                ForeColor = Color.FromArgb(0, 100, 60),
                FlatStyle = FlatStyle.Flat
            };

            yearPanel.Controls.Add(btnExportDiffExcel, 0, 0);
            yearPanel.Controls.Add(btnOpenLast,       1, 0);
            yearPanel.Controls.Add(btnStartNew,       2, 0);
            yearPanel.Controls.Add(txtYear,           3, 0);

            // بطاقة جدول الجرد (لاحقًا نضيف الأعمدة والمنطق)
            gridInventory = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = false,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };

            var gridCard = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(18, 14, 18, 18),
                BorderStyle = BorderStyle.FixedSingle
            };
            gridCard.Controls.Add(gridInventory);

            layout.Controls.Add(headerPanel, 0, 0);
            layout.Controls.Add(yearPanel,   0, 1);
            layout.Controls.Add(gridCard,    0, 2);

            this.Controls.Add(layout);
        }
    }
}
"@

    Set-Content -Path $inventoryCtrl -Value $inventoryCode -Encoding UTF8
    Write-Host "تم إنشاء AnnualInventoryControl.cs."
}
else {
    Write-Host "AnnualInventoryControl.cs موجود مسبقًا، لن أعيد إنشاءه."
}

# =========================
# 2) تعديل MainForm.cs لإضافة تبويب الجرد السنوي
# =========================

if (-not (Test-Path $mainFormPath)) {
    Write-Error "لم يتم العثور على MainForm.cs في المسار: $mainFormPath"
    exit 1
}

$code = Get-Content $mainFormPath -Raw

# أ) استبدال تعريف التبويبات
$oldTabsDef = @"
            var dashboardTab = new TabPage();
            var productsTab  = new TabPage();
            var movementsTab = new TabPage();
            var reportsTab   = new TabPage();
            var usersTab     = new TabPage();
            var settingsTab  = new TabPage();
            tabs.TabPages.AddRange(new[]
            {
                dashboardTab,
                productsTab,
                movementsTab,
                reportsTab,
                usersTab,
                settingsTab
            });
"@

$newTabsDef = @"
            var dashboardTab = new TabPage();
            var productsTab  = new TabPage();
            var movementsTab = new TabPage();
            var reportsTab   = new TabPage();
            var inventoryTab = new TabPage();   // تبويب الجرد السنوي الجديد
            var usersTab     = new TabPage();
            var settingsTab  = new TabPage();
            tabs.TabPages.AddRange(new[]
            {
                dashboardTab,
                productsTab,
                movementsTab,
                reportsTab,
                inventoryTab,
                usersTab,
                settingsTab
            });

            // تعيين عناوين التبويبات بالعربية
            dashboardTab.Text = ""لوحة التحكم"";
            productsTab.Text  = ""المواد"";
            movementsTab.Text = ""الحركات"";
            reportsTab.Text   = ""التقارير"";
            inventoryTab.Text = ""الجرد السنوي"";
            usersTab.Text     = ""المستخدمون والصلاحيات"";
            settingsTab.Text  = ""الإعدادات"";
"@

if ($code.Contains($oldTabsDef)) {
    $code = $code.Replace($oldTabsDef, $newTabsDef)
    Write-Host "تم إدراج inventoryTab وتعريب عناوين التبويبات."
} elseif ($code -notlike "*inventoryTab*") {
    Write-Warning "لم أجد المقطع القياسي لتعريف التبويبات، قد تحتاج لتعديل السكربت ليتطابق مع MainForm.cs."
} else {
    Write-Host "يبدو أن inventoryTab معرف بالفعل، تخطي هذه الخطوة."
}

# ب) تمرير inventoryTab إلى BuildTopHeader/BuildSideRail
$oldHeaderRail = @"
            contentLayout.Controls.Add(BuildTopHeader(dashboardTab, productsTab, movementsTab, reportsTab, usersTab, settingsTab), 0, 0);
            shell.Controls.Add(BuildSideRail(dashboardTab, productsTab, movementsTab, reportsTab, usersTab, settingsTab), 1, 0);
"@

$newHeaderRail = @"
            contentLayout.Controls.Add(BuildTopHeader(dashboardTab, productsTab, movementsTab, reportsTab, inventoryTab, usersTab, settingsTab), 0, 0);
            shell.Controls.Add(BuildSideRail(dashboardTab, productsTab, movementsTab, reportsTab, inventoryTab, usersTab, settingsTab), 1, 0);
"@

if ($code.Contains($oldHeaderRail)) {
    $code = $code.Replace($oldHeaderRail, $newHeaderRail)
    Write-Host "تم تمرير inventoryTab إلى BuildTopHeader و BuildSideRail."
} elseif ($code -notlike "*inventoryTab*") {
    Write-Warning "لم أجد المقطع القياسي لـ BuildTopHeader/BuildSideRail."
} else {
    Write-Host "تم تعديل BuildTopHeader/BuildSideRail سابقًا."
}

# ج) ربط DashboardControl.InventoryRequested بتبويب الجرد السنوي
$oldInventoryNav = 'dashboardControl.InventoryRequested += (s, e) => NavigateToTab(productsTab);'
$newInventoryNav = 'dashboardControl.InventoryRequested += (s, e) => NavigateToTab(inventoryTab);'

if ($code.Contains($oldInventoryNav)) {
    $code = $code.Replace($oldInventoryNav, $newInventoryNav)
    Write-Host "تم ربط زر الجرد في لوحة التحكم بتبويب الجرد السنوي."
} elseif ($code -notlike "*NavigateToTab(inventoryTab)*") {
    Write-Warning "لم أجد السطر القديم لـ InventoryRequested."
} else {
    Write-Host "InventoryRequested مرتبط بالفعل بـ inventoryTab."
}

# د) إضافة إنشاء AnnualInventoryControl وربطه بـ inventoryTab بعد productsControl
if ($code -notlike "*AnnualInventoryControl*") {
    $marker = "productsTab.Controls.Add(productsControl);"
    $insert = @"
            productsTab.Controls.Add(productsControl);

            // إنشاء صفحة الجرد السنوي وربطها بالتبويب
            var annualInventoryControl = new AnnualInventoryControl();
            inventoryTab.Controls.Clear();
            inventoryTab.Controls.Add(annualInventoryControl);
"@

    if ($code.Contains($marker)) {
        $code = $code.Replace($marker, $insert)
        Write-Host "تمت إضافة إنشاء AnnualInventoryControl وربطه بـ inventoryTab."
    } else {
        Write-Warning "لم أجد السطر productsTab.Controls.Add(productsControl); لتدرج بعده AnnualInventoryControl."
    }
} else {
    Write-Host "AnnualInventoryControl مذكور مسبقًا في MainForm.cs."
}

# حفظ التعديلات
Set-Content -Path $mainFormPath -Value $code -Encoding UTF8
Write-Host "اكتمل إنشاء صفحة الجرد السنوي وتعديل MainForm.cs."