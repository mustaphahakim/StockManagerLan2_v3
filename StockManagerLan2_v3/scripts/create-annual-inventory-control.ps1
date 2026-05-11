$projectRoot   = "C:\Users\IEP EULMA\Desktop\StockManagerLan2\src\StockManager.Client.WinForms"
$inventoryCtrl = Join-Path $projectRoot "AnnualInventoryControl.cs"

if (-not (Test-Path $inventoryCtrl)) {
    Write-Host "Creating AnnualInventoryControl.cs ..."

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
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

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

            var yearPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                BackColor = Color.White,
                Padding = new Padding(18, 12, 18, 12)
            };
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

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
    Write-Host "AnnualInventoryControl.cs created."
}
else {
    Write-Host "AnnualInventoryControl.cs already exists, skip."
}