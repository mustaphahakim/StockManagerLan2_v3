using StockManager.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace StockManager.Client.WinForms
{
    public sealed class DashboardControl : UserControl
    {
        private TableLayoutPanel _root;
        private Panel _statusPanel;
        private Label _lblStatus;
        private Label _lblInstitution;
        private Label _lblTitle;
        private Label _lblSubtitle;
        private Label _lblHeroSummary;
        private Label _lblProductsValue;
        private Label _lblLowStockValue;
        private Label _lblInValue;
        private Label _lblOutValue;
        private Button _btnUsers;
        private Panel _alertsCard;
        private Label _lblAlertsText;
        private DateTime? _lastUpdatedAt;

        public event EventHandler AddProductRequested;
        public event EventHandler StockInRequested;
        public event EventHandler StockOutRequested;
        public event EventHandler LowStockRequested;
        public event EventHandler CreateUserRequested;
        public event EventHandler CreateBackupRequested;
        public event EventHandler ProductsRequested;
        public event EventHandler MovementsRequested;
        public event EventHandler ReportsRequested;
        public event EventHandler UsersRequested;
        public event EventHandler InventoryRequested;

        public DashboardControl()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(241, 248, 248);
            RightToLeft = RightToLeft.Yes;

            _root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(24, 18, 24, 22),
                BackColor = BackColor,
                RightToLeft = RightToLeft.Yes
            };
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(_root);

            _statusPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                BackColor = Color.FromArgb(255, 248, 225),
                Padding = new Padding(14, 8, 14, 8),
                Visible = false
            };
            _lblStatus = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Tahoma", 9F),
                ForeColor = Color.FromArgb(146, 64, 14),
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true
            };
            _statusPanel.Controls.Add(_lblStatus);
            Controls.Add(_statusPanel);
            _statusPanel.BringToFront();

            _root.Controls.Add(BuildHeaderSection(), 0, 0);
            _root.Controls.Add(BuildModulesSection(), 0, 1);
            _root.Controls.Add(BuildOverviewSection(), 0, 2);
            TouchLegacyContracts();
        }

        public void ConfigureAccess(bool isAdmin)
        {
            if (_btnUsers != null)
            {
                _btnUsers.Visible = true;
                _btnUsers.Text = isAdmin ? "المستخدمون" : "المستخدمون";
            }
        }

        public void SetInstitutionName(string institutionName)
        {
            if (_lblInstitution != null)
            {
                _lblInstitution.Text = string.IsNullOrWhiteSpace(institutionName)
                    ? "مؤسسة إدارة المخزون"
                    : institutionName.Trim();
            }
        }

        public void SetLoading(LoginResponse login)
        {
            _root.Enabled = false;
            _statusPanel.Visible = true;
            _statusPanel.BackColor = Color.FromArgb(255, 248, 225);
            _lblStatus.ForeColor = Color.FromArgb(146, 64, 14);
            _lblStatus.Text = "جاري تحميل بيانات لوحة التحكم...";
            UpdateHeaderTexts(login, true, false);
        }

        public void SetError(LoginResponse login, string message)
        {
            _root.Enabled = true;
            _statusPanel.Visible = true;
            _statusPanel.BackColor = Color.FromArgb(254, 242, 242);
            _lblStatus.ForeColor = Color.FromArgb(153, 27, 27);
            _lblStatus.Text = string.IsNullOrWhiteSpace(message)
                ? "تعذر تحديث لوحة التحكم. يرجى المحاولة مرة أخرى."
                : message;
            UpdateHeaderTexts(login, false, true);
        }

        public void BindDashboard(LoginResponse login, DashboardSummaryDto dashboard, DateTime updatedAt)
        {
            dashboard = dashboard ?? new DashboardSummaryDto { RecentMovements = new List<StockMovementDto>() };

            _lastUpdatedAt = updatedAt;
            _root.Enabled = true;
            _statusPanel.Visible = false;
            UpdateHeaderTexts(login, false, false);

            _lblProductsValue.Text = dashboard.ProductCount.ToString("0");
            _lblLowStockValue.Text = dashboard.LowStockCount.ToString("0");
            _lblInValue.Text = dashboard.TotalInToday.ToString("0.##");
            _lblOutValue.Text = dashboard.TotalOutToday.ToString("0.##");

            if (_lblHeroSummary != null)
            {
                _lblHeroSummary.Text = string.Format(
                    "لوحة متابعة مبسطة فقط: {0} مادة، {1} تنبيه مخزون، إدخال اليوم {2}، إخراج اليوم {3}.",
                    dashboard.ProductCount.ToString("0"),
                    dashboard.LowStockCount.ToString("0"),
                    dashboard.TotalInToday.ToString("0.##"),
                    dashboard.TotalOutToday.ToString("0.##"));
            }

            if (_lblAlertsText != null)
            {
                _lblAlertsText.Text = dashboard.LowStockCount > 0
                    ? string.Format("يوجد {0} عنصر يحتاج مراجعة، وسيتم ربط الجرس لاحقًا.", dashboard.LowStockCount.ToString("0"))
                    : "لا توجد تنبيهات حرجة حاليًا، وسيتم ربط الجرس لاحقًا.";
            }

            if (_alertsCard != null)
            {
                _alertsCard.BackColor = dashboard.LowStockCount > 0
                    ? Color.FromArgb(220, 38, 38)
                    : Color.FromArgb(185, 28, 28);
            }
        }

        private void TouchLegacyContracts()
        {
            var legacy =
                AddProductRequested != null ||
                StockInRequested != null ||
                StockOutRequested != null ||
                LowStockRequested != null ||
                CreateUserRequested != null ||
                CreateBackupRequested != null;

            if (legacy)
            {
                return;
            }
        }

        private Control BuildHeaderSection()
        {
            var host = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0, 0, 0, 18),
                RightToLeft = RightToLeft.Yes
            };
            host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            host.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var institutionPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 54,
                BackColor = Color.FromArgb(231, 246, 246),
                Padding = new Padding(18, 10, 18, 10),
                Margin = new Padding(0, 0, 0, 10)
            };
            _lblInstitution = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Tahoma", 15F, FontStyle.Bold),
                ForeColor = Color.FromArgb(21, 66, 79),
                Text = "مؤسسة إدارة المخزون",
                TextAlign = ContentAlignment.MiddleCenter
            };
            institutionPanel.Controls.Add(_lblInstitution);

            var heroHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 126,
                BackColor = Color.FromArgb(17, 102, 99),
                Padding = new Padding(24, 18, 24, 16),
                Margin = new Padding(0)
            };

            _lblTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 42,
                Font = new Font("Tahoma", 22F, FontStyle.Bold),
                ForeColor = Color.White,
                Text = "لوحة التحكم",
                TextAlign = ContentAlignment.MiddleRight
            };
            _lblSubtitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 26,
                Font = new Font("Tahoma", 9.5F),
                ForeColor = Color.FromArgb(223, 243, 240),
                TextAlign = ContentAlignment.MiddleRight
            };
            _lblHeroSummary = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Tahoma", 10F),
                ForeColor = Color.FromArgb(224, 243, 242),
                TextAlign = ContentAlignment.MiddleRight
            };

            heroHeader.Controls.Add(_lblHeroSummary);
            heroHeader.Controls.Add(_lblSubtitle);
            heroHeader.Controls.Add(_lblTitle);

            host.Controls.Add(institutionPanel, 0, 0);
            host.Controls.Add(heroHeader, 0, 1);
            return host;
        }

        private Control BuildModulesSection()
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 3,
                RowCount = 2,
                Height = 330,
                Margin = new Padding(0, 0, 0, 18),
                RightToLeft = RightToLeft.Yes
            };

            for (var i = 0; i < 3; i++)
            {
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333F));
            }

            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            grid.Controls.Add(CreateModuleButton(
                "إدارة المواد",
                "الانتقال إلى شاشة المواد",
                Color.FromArgb(255, 106, 0),
                (s, e) => Raise(ProductsRequested)), 0, 0);
            grid.Controls.Add(CreateModuleButton(
                "الحركات",
                "الانتقال إلى شاشة الحركات",
                Color.FromArgb(38, 93, 226),
                (s, e) => Raise(MovementsRequested)), 1, 0);
            grid.Controls.Add(CreateModuleButton(
                "الجرد",
                "الانتقال لمتابعة الجرد من شاشة المواد",
                Color.FromArgb(22, 163, 74),
                (s, e) => Raise(InventoryRequested)), 2, 0);
            grid.Controls.Add(CreateModuleButton(
                "التقارير",
                "الانتقال إلى شاشة التقارير",
                Color.FromArgb(124, 58, 237),
                (s, e) => Raise(ReportsRequested)), 0, 1);
            _btnUsers = CreateModuleButton(
                "المستخدمون",
                "الانتقال إلى شاشة المستخدمين",
                Color.FromArgb(211, 32, 125),
                (s, e) => Raise(UsersRequested));
            grid.Controls.Add(_btnUsers, 1, 1);
            grid.Controls.Add(CreateAlertsCard(), 2, 1);

            return grid;
        }

        private Control BuildOverviewSection()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(18, 18, 18, 18),
                Margin = new Padding(0)
            };

            var title = new Label
            {
                Dock = DockStyle.Top,
                Height = 30,
                Font = new Font("Tahoma", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 42, 52),
                Text = "مؤشرات مختصرة",
                TextAlign = ContentAlignment.MiddleRight
            };

            var subtitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Tahoma", 9F),
                ForeColor = Color.FromArgb(94, 110, 120),
                Text = "هذه الواجهة للعرض والمتابعة فقط، أما العمل الفعلي فيتم من الشاشات الأصلية داخل التطبيق.",
                TextAlign = ContentAlignment.MiddleRight
            };

            var stats = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 112,
                ColumnCount = 4,
                Margin = new Padding(0, 14, 0, 0),
                RightToLeft = RightToLeft.Yes
            };

            for (var i = 0; i < 4; i++)
            {
                stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            }

            stats.Controls.Add(CreateStatTile("إجمالي المواد", out _lblProductsValue), 0, 0);
            stats.Controls.Add(CreateStatTile("المواد الناقصة", out _lblLowStockValue, Color.FromArgb(180, 83, 9)), 1, 0);
            stats.Controls.Add(CreateStatTile("إجمالي الإدخال اليوم", out _lblInValue), 2, 0);
            stats.Controls.Add(CreateStatTile("إجمالي الإخراج اليوم", out _lblOutValue), 3, 0);

            panel.Controls.Add(stats);
            panel.Controls.Add(subtitle);
            panel.Controls.Add(title);
            return panel;
        }

        private void UpdateHeaderTexts(LoginResponse login, bool isLoading, bool hasError)
        {
            var fullName = login == null || string.IsNullOrWhiteSpace(login.FullName) ? "غير معروف" : login.FullName;
            var role = login == null || string.IsNullOrWhiteSpace(login.RoleName) ? "بدون دور" : login.RoleName;

            var updateText = isLoading
                ? "جاري التحديث..."
                : (_lastUpdatedAt.HasValue
                    ? "آخر تحديث: " + _lastUpdatedAt.Value.ToString("yyyy-MM-dd HH:mm")
                    : "آخر تحديث: لم يتم بعد");

            _lblSubtitle.Text = string.Format("{0} | {1} | {2}", fullName, role, updateText);

            if (hasError)
            {
                _lblHeroSummary.Text = "تعذر جلب بعض بيانات اللوحة، لكن التنقل بين الشاشات ما زال متاحًا.";
            }
            else if (isLoading)
            {
                _lblHeroSummary.Text = "يتم تحديث مؤشرات لوحة التحكم وتجهيز أزرار الانتقال بين الصفحات.";
            }
            else if (string.IsNullOrWhiteSpace(_lblHeroSummary.Text))
            {
                _lblHeroSummary.Text = "لوحة تحكم مختصرة للمتابعة السريعة والانتقال المباشر إلى الشاشات الأساسية.";
            }
        }

        private Button CreateModuleButton(string title, string subtitle, Color backColor, EventHandler onClick)
        {
            var button = new Button
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(10),
                Padding = new Padding(18, 16, 18, 16),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 18F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                Text = title + Environment.NewLine + Environment.NewLine + subtitle
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += onClick;
            return button;
        }

        private Control CreateAlertsCard()
        {
            _alertsCard = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(10),
                Padding = new Padding(18, 16, 18, 16),
                BackColor = Color.FromArgb(185, 28, 28)
            };

            var title = new Label
            {
                Dock = DockStyle.Top,
                Height = 42,
                Font = new Font("Tahoma", 18F, FontStyle.Bold),
                ForeColor = Color.White,
                Text = "التنبيهات",
                TextAlign = ContentAlignment.MiddleRight
            };

            _lblAlertsText = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Tahoma", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(254, 242, 242),
                Text = "سيتم ربط الجرس والتنبيهات التفاعلية لاحقًا.",
                TextAlign = ContentAlignment.MiddleRight
            };

            _alertsCard.Controls.Add(_lblAlertsText);
            _alertsCard.Controls.Add(title);
            return _alertsCard;
        }

        private static Panel CreateStatTile(string title, out Label valueLabel)
        {
            return CreateStatTile(title, out valueLabel, Color.FromArgb(18, 92, 89));
        }

        private static Panel CreateStatTile(string title, out Label valueLabel, Color valueColor)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(8),
                Padding = new Padding(16, 12, 16, 12),
                BackColor = Color.FromArgb(247, 251, 251),
                BorderStyle = BorderStyle.FixedSingle
            };

            var titleLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Tahoma", 9F),
                ForeColor = Color.FromArgb(90, 102, 119),
                Text = title,
                TextAlign = ContentAlignment.MiddleRight
            };

            valueLabel = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Tahoma", 21F, FontStyle.Bold),
                ForeColor = valueColor,
                Text = "0",
                TextAlign = ContentAlignment.MiddleRight
            };

            panel.Controls.Add(valueLabel);
            panel.Controls.Add(titleLabel);
            return panel;
        }

        private void Raise(EventHandler handler)
        {
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
