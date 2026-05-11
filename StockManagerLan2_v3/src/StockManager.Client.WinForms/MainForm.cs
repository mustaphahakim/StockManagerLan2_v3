using ClosedXML.Excel;
using StockManager.Common;
using StockManager.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data;

namespace StockManager.Client.WinForms
{
    internal sealed class ComboBoxItem
    {
        public int Id { get; private set; }
        public string Name { get; private set; }

        public ComboBoxItem(int id, string name)
        {
            Id = id;
            Name = name;
        }

        public override string ToString()
        {
            return Name;
        }
    }

       


    public sealed class MainForm : Form
    {
        private sealed class ImportedProductRow
        {
            public int SourceRowNumber { get; set; }
            public string OriginalProductCode { get; set; }
            public CreateProductRequest Request { get; set; }
            public bool CodeAdjusted { get; set; }
            public string FinalProductCode { get; set; }
        }

        private sealed class ProductSelectionItem
        {
            public int ProductId { get; set; }
            public string DisplayText { get; set; }
            public ProductDto Product { get; set; }

            public override string ToString()
            {
                return DisplayText;
            }
        }

        private sealed class TextValueItem
        {
            public string Text { get; set; }
            public string Value { get; set; }

            public override string ToString()
            {
                return Text;
            }
        }

        private readonly ApiClient _apiClient;
        private readonly ClientSettings _settings;
        private readonly LoginResponse _login;
        private readonly TabControl _tabs;
        private readonly TabPage _productsTab;
        private readonly TabPage _movementsTab;
        private readonly TabPage _reportsTab;
        private readonly TabPage _usersTab;
        private readonly DashboardControl _dashboardControl;
        private readonly ProductsControl _productsControl;
        private readonly DataGridView _gridMovements;
        private readonly DataGridView _gridUsers;
        private readonly Dictionary<TabPage, Button> _navButtons;
        private readonly Dictionary<TabPage, Button> _railButtons;
        private ComboBox _cmbMovementProduct;
        private ComboBox _cmbMovementType;
        private ComboBox _cmbMovementStatus;
        private ComboBox _cmbMovementRows;
        private TextBox _txtMovementSearch;
        private TextBox _txtSupplierFilter;
        private ComboBox _cmbCreateMovementProduct;
        private ComboBox _cmbCreateMovementType;
        private ComboBox _cmbCreateMovementReason;
        private DateTimePicker _dateFromPicker;
        private DateTimePicker _dateToPicker;
        private ComboBox _cmbCreateDocumentType;
        private TextBox _txtCreateQuantity;
        private TextBox _txtCreateDocumentNumber;
        private TextBox _txtCreateBeneficiary;
        private TextBox _txtCreateSupplier;    // حقل المورد الجديد
        private TextBox _txtCreateNotes;
        private DateTimePicker _dtCreateMovementDate;
        private Label _lblCreateProductName;
        private Label _lblCreateProductCategory;
        private Label _lblCreateProductQuantity;
        private Label _lblCreateProductInternalCode;
        private DateTimePicker _dtFrom;
        private DateTimePicker _dtTo;
        private TextBox _txtInstitutionName;
        private TextBox _txtServerIp;
        private TextBox _txtServerPort;
        private Label _lblConnection;
        private List<LookupItemDto> _categories;
        private List<LookupItemDto> _units;
        private List<ProductDto> _movementProducts;
        // Grid خاصة لمعاينة التقارير اليومية للدخول والخروج
        private DataGridView _gridDailyReport;
        // حفظ بيانات التقرير اليومي الحالي
        private DateTime _currentDailyDate;
        private List<DailyReportRow> _currentDailyRows = new();
        private string _currentDailyType; // "IN" أو "OUT"

        // نموذج صف تقرير يومي (دخول/خروج)
        private sealed class DailyReportRow
        {
            public int No { get; set; }
    public string ProvenanceOrBeneficiary { get; set; }   // المصدر أو المستفيد
    public string Designation { get; set; }               // تعيين المادة
    public string PieceNumber { get; set; }               // رقم الوثيقة
    public DateTime PieceDate { get; set; }               // تاريخ الوثيقة
    public decimal Quantity { get; set; }                 // الكمية
    public string Notes { get; set; }                     // ملاحظات
    public string FicheDivision { get; set; }             // بطاقة/قسم أو رقم داخلي
}

        public MainForm(ApiClient apiClient, ClientSettings settings, LoginResponse login)
        {
            _apiClient = apiClient;
            _settings = settings;
            _login = login;
            _navButtons = new Dictionary<TabPage, Button>();
            _railButtons = new Dictionary<TabPage, Button>();

            Text = "برنامج تسيير المخزون - " + login.FullName;
            WindowState = FormWindowState.Maximized;
            Font = new Font("Tahoma", 9F);
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            BackColor = Color.FromArgb(240, 247, 247);

            var shell = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = BackColor
            };
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 94));
            Controls.Add(shell);

            var contentLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = BackColor,
                Padding = new Padding(12, 10, 12, 12)
            };
            contentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
            contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            shell.Controls.Add(contentLayout, 0, 0);

            var contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(10)
            };
            contentLayout.Controls.Add(contentHost, 0, 1);

            _tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                Appearance = TabAppearance.FlatButtons,
                ItemSize = new Size(0, 1),
                SizeMode = TabSizeMode.Fixed,
                Multiline = true
            };
            contentHost.Controls.Add(_tabs);

            var dashboardTab = new TabPage("لوحة التحكم");
            var productsTab = new TabPage("المواد");
            var movementsTab = new TabPage("الحركات");
            var reportsTab = new TabPage("التقارير والتحليل");
            var inventoryTab = new TabPage("الجرد السنوي");
            var usersTab = new TabPage("المستخدمون والصلاحيات");
            var settingsTab = new TabPage("الإعدادات");

            _productsTab = productsTab;
            _movementsTab = movementsTab;
            _reportsTab = reportsTab;
            _usersTab = usersTab;

            _tabs.TabPages.AddRange(new[] { dashboardTab, productsTab, movementsTab, reportsTab, inventoryTab, usersTab, settingsTab });
            foreach (TabPage page in _tabs.TabPages)
            {
                page.BackColor = Color.FromArgb(243, 249, 248);
                page.Padding = new Padding(0);
            }

            contentLayout.Controls.Add(BuildTopHeader(dashboardTab, productsTab, movementsTab, reportsTab, inventoryTab, usersTab, settingsTab), 0, 0);
            shell.Controls.Add(BuildSideRail(dashboardTab, productsTab, movementsTab, reportsTab, inventoryTab, usersTab, settingsTab), 1, 0);

            _dashboardControl = new DashboardControl();
            _dashboardControl.ConfigureAccess(string.Equals(_login.RoleName, AppConstants.RoleAdmin, StringComparison.OrdinalIgnoreCase));
            _dashboardControl.SetInstitutionName(_settings.InstitutionName);
            _dashboardControl.AddProductRequested += (s, e) => EditProduct(null);
            _dashboardControl.StockInRequested += (s, e) => OpenProductsTabForMovement(AppConstants.MovementIn);
            _dashboardControl.StockOutRequested += (s, e) => OpenProductsTabForMovement(AppConstants.MovementOut);
            _dashboardControl.LowStockRequested += (s, e) => ShowLowStockProducts();
            _dashboardControl.CreateUserRequested += (s, e) => CreateUser();
            _dashboardControl.CreateBackupRequested += (s, e) => CreateBackupWithUx();
            _dashboardControl.ProductsRequested += (s, e) => NavigateToTab(_productsTab);
            _dashboardControl.MovementsRequested += (s, e) => NavigateToTab(_movementsTab);
            _dashboardControl.ReportsRequested += (s, e) => NavigateToTab(_reportsTab);
            _dashboardControl.UsersRequested += (s, e) => NavigateToTab(_usersTab);
            _dashboardControl.InventoryRequested += (s, e) => NavigateToTab(inventoryTab);

            dashboardTab.Controls.Clear();
            dashboardTab.Controls.Add(_dashboardControl);

            _productsControl = new ProductsControl();
            _productsControl.SearchRequested += async (s, e) => await LoadProductsAsync();
            _productsControl.ResetRequested += async (s, e) => await LoadProductsAsync();
            _productsControl.AddRequested += (s, e) => EditProduct(null);
            _productsControl.DeleteRequested += (s, e) => DeleteSelectedProduct();
            _productsControl.DeleteAllRequested += async (s, e) => await DeleteAllProductsAsync();
            _productsControl.ImportExcelRequested += async (s, e) => await ImportProductsExcelAsync();
            _productsControl.ExportExcelRequested += (s, e) => ExportProductsExcel();
            productsTab.Controls.Add(_productsControl);

            // صفحة الجرد السنوي
           var annualInventoryControl = new AnnualInventoryControl(_apiClient)
{
    Dock = DockStyle.Fill
};
            inventoryTab.Controls.Clear();
            inventoryTab.Controls.Add(annualInventoryControl);

            _gridMovements = CreateGrid();
            _gridMovements.RowPostPaint += OnGridMovementsRowPostPaint;

            _movementsTab.Controls.Add(BuildMovementsPage());

            // إنشاء Grid خاصة بالتقارير اليومية
            _gridDailyReport = CreateGrid();
            _reportsTab.Controls.Add(BuildReportsPage());

            _gridUsers = CreateGrid();
            _usersTab.Controls.Add(BuildUsersPage());

            settingsTab.Controls.Add(BuildSettingsPanel());
            _tabs.SelectedIndexChanged += (s, e) => UpdateNavigationState();
            UpdateNavigationState();

            Load += async (s, e) => await InitializeDataAsync();
        }
        private Control BuildTopHeader(params TabPage[] pages)
        {
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = BackColor,
                Margin = new Padding(0)
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));

            var identityPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(18, 12, 18, 12),
                Margin = new Padding(0, 0, 12, 0)
            };

            var identityTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Text = "منصة إدارة المخزون",
                Font = new Font("Tahoma", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(20, 70, 72),
                TextAlign = ContentAlignment.MiddleRight
            };
            var identitySubtitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 20,
                Text = _login.FullName + " | " + _login.RoleName,
                Font = new Font("Tahoma", 8.7F),
                ForeColor = Color.FromArgb(96, 112, 118),
                TextAlign = ContentAlignment.MiddleRight
            };
            var identityBadge = new Label
            {
                Dock = DockStyle.Left,
                Width = 118,
                Text = "جاهز للتشغيل",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Tahoma", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(24, 132, 136),
                BackColor = Color.FromArgb(234, 248, 246),
                BorderStyle = BorderStyle.FixedSingle
            };
            identityPanel.Controls.Add(identityBadge);
            identityPanel.Controls.Add(identitySubtitle);
            identityPanel.Controls.Add(identityTitle);

            var navHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(14, 10, 14, 10)
            };
            var navPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                AutoScroll = true,
                RightToLeft = RightToLeft.No
            };
            foreach (var page in pages)
            {
                navPanel.Controls.Add(CreateNavigationButton(page));
            }
            navHost.Controls.Add(navPanel);

            header.Controls.Add(identityPanel, 0, 0);
            header.Controls.Add(navHost, 1, 0);
            return header;
        }

        private Control BuildSideRail(params TabPage[] pages)
        {
            var rail = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 9,
                BackColor = Color.FromArgb(18, 44, 45),
                Padding = new Padding(12, 18, 12, 18),
                Margin = new Padding(0)
            };
            for (int i = 0; i < 6; i++)
            {
                rail.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            }
            rail.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            rail.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
            rail.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));

            var shortLabels = new[] { "ر", "م", "ح", "ت", "مس", "إ" };
            for (int i = 0; i < pages.Length && i < shortLabels.Length; i++)
            {
                rail.Controls.Add(CreateRailButton(pages[i], shortLabels[i]), 0, i);
            }

            var adminLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = "أدوات\r\nالمشرف",
                Font = new Font("Tahoma", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter
            };
            rail.Controls.Add(adminLabel, 0, 7);

            var versionLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = "v2",
                Font = new Font("Tahoma", 8F),
                ForeColor = Color.FromArgb(169, 197, 194),
                TextAlign = ContentAlignment.MiddleCenter
            };
            rail.Controls.Add(versionLabel, 0, 8);
            return rail;
        }

        private Button CreateNavigationButton(TabPage page)
        {
            var button = new Button
            {
                Text = page.Text,
                Width = 138,
                Height = 42,
                Margin = new Padding(8, 4, 0, 4),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(45, 62, 72),
                Font = new Font("Tahoma", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(220, 231, 232);
            button.Click += (s, e) => _tabs.SelectedTab = page;
            _navButtons[page] = button;
            return button;
        }

        private Button CreateRailButton(TabPage page, string shortText)
        {
            var button = new Button
            {
                Text = shortText,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 10),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(242, 247, 247),
                ForeColor = Color.FromArgb(18, 44, 45),
                Font = new Font("Tahoma", shortText.Length > 1 ? 11F : 16F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Tag = page.Text
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (s, e) => _tabs.SelectedTab = page;
            _railButtons[page] = button;
            return button;
        }

        private void UpdateNavigationState()
        {
            var selected = _tabs.SelectedTab;
            foreach (var pair in _navButtons)
            {
                var isActive = pair.Key == selected;
                pair.Value.BackColor = isActive ? Color.FromArgb(26, 95, 89) : Color.White;
                pair.Value.ForeColor = isActive ? Color.White : Color.FromArgb(45, 62, 72);
                pair.Value.FlatAppearance.BorderColor = isActive ? Color.FromArgb(26, 95, 89) : Color.FromArgb(220, 231, 232);
            }

            foreach (var pair in _railButtons)
            {
                var isActive = pair.Key == selected;
                pair.Value.BackColor = isActive ? Color.FromArgb(26, 95, 89) : Color.FromArgb(242, 247, 247);
                pair.Value.ForeColor = isActive ? Color.White : Color.FromArgb(18, 44, 45);
            }
        }

        private async Task InitializeDataAsync()
        {
            var lookups = _apiClient.GetLookups();
            _categories = lookups.Item1;
            _units = lookups.Item2;

            _productsControl.SetCategories(_categories);
            InitializeMovementFilters();

            _txtInstitutionName.Text = _settings.InstitutionName;
            _txtServerIp.Text = _settings.ServerIp;
            _txtServerPort.Text = _settings.ServerPort.ToString();
            await RefreshDashboardAsync();
            await LoadProductsAsync();
            LoadMovementProducts();
            LoadMovements();
            if (string.Equals(_login.RoleName, AppConstants.RoleAdmin, StringComparison.OrdinalIgnoreCase))
            {
                LoadUsers();
            }
        }

        private Control BuildMovementsPage()
        {
            var page = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16, 16, 16, 16),
                BackColor = Color.FromArgb(243, 249, 248)
            };
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 170));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            page.Controls.Add(BuildPageHeader("حركة المواد", "أنشئ حركة جديدة، ثم راجعها وصادق عليها أو ارفضها من نفس الشاشة."), 0, 0);

            var topCards = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                BackColor = Color.Transparent
            };
            topCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
            topCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));

            var filtersCard = CreatePageSectionPanel(new Padding(18, 16, 18, 16));
            filtersCard.Controls.Add(BuildMovementButtons());
            filtersCard.Controls.Add(BuildMovementFilterPanel());
            filtersCard.Controls.Add(CreateCardTitle("بحث في المخزون", "فلترة سريعة وبسيطة للحركات مع تحديد عدد الصفوف المعروضة."));

            var actionsCard = CreatePageSectionPanel(new Padding(18, 16, 18, 16));
            actionsCard.Controls.Add(BuildMovementQuickActionsPanel());
            actionsCard.Controls.Add(CreateCardTitle("إجراءات الحركات", "استخدم الأزرار لإنشاء الحركة من نافذة مستقلة أو مصادقتها أو حذفها."));

            topCards.Controls.Add(filtersCard, 0, 0);
            topCards.Controls.Add(actionsCard, 1, 0);
            page.Controls.Add(topCards, 0, 1);

            var gridCard = CreatePageSectionPanel(new Padding(18, 14, 18, 18));
            _gridMovements.Dock = DockStyle.Fill;
            gridCard.Controls.Add(_gridMovements);
            gridCard.Controls.Add(CreateCardTitle("سجل الحركات", "كل حركة تظهر بحالتها ووثيقتها ومستخدم الإنشاء والمصادقة."));
            page.Controls.Add(gridCard, 0, 2);

            return page;
        }

    private Control BuildReportsPage()
{
    var page = new TableLayoutPanel
    {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        RowCount = 3,
        Padding = new Padding(16, 16, 16, 16),
        BackColor = Color.FromArgb(243, 249, 248)
    };
    page.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
    page.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
    page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

    page.Controls.Add(
        BuildPageHeader(
            "التقارير والتحليل",
            "استخرج التقرير اليومي للدخول أو الخروج مع إمكانية المعاينة والطباعة، بالإضافة إلى أوامر التصدير الحالية."
        ),
        0, 0);

    var actionsCard = CreatePageSectionPanel(new Padding(18, 16, 18, 16));
    actionsCard.Controls.Add(BuildReportsPanel());
    actionsCard.Controls.Add(CreateCardTitle("أوامر التقارير", "اختر نوع التقرير اليومي أو استخدم أوامر التصدير الحالية."));
    page.Controls.Add(actionsCard, 0, 1);

    var previewCard = CreatePageSectionPanel(new Padding(18, 14, 18, 18));
    _gridDailyReport.Dock = DockStyle.Fill;
    previewCard.Controls.Add(_gridDailyReport);
    previewCard.Controls.Add(CreateCardTitle("معاينة التقرير اليومي", "يتم عرض بيانات تقرير الدخول أو الخروج قبل الطباعة."));
    page.Controls.Add(previewCard, 0, 2);

    return page;
}
        private Panel BuildUsersActionsPanel()
        {
            var host = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                Padding = new Padding(0, 10, 0, 0),
                BackColor = Color.White
            };

            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Height = 38,
                ColumnCount = 1,
                RightToLeft = RightToLeft.No
            };

            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // إضافة زر "إنشاء مستخدم جديد"
            var btnAddUser = CreateButton("إضافة مستخدم جديد", (s, e) => CreateUser());
            panel.Controls.Add(btnAddUser, 0, 0);

            host.Controls.Add(panel);
            return host;
        }


        private Control BuildUsersPage()
        {
            var page = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16, 16, 16, 16),
                BackColor = Color.FromArgb(243, 249, 248)
            };
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            page.Controls.Add(BuildPageHeader("المستخدمون والصلاحيات", "إدارة المستخدمين الحالية بقيت كما هي وظيفيًا مع رفع الشكل العام للشاشة."), 0, 0);

            var actionsCard = CreatePageSectionPanel(new Padding(18, 16, 18, 16));
            var helper = new Label
            {
                Dock = DockStyle.Top,
                Height = 40,
                Text = "أضف مستخدمًا جديدًا أو راجع القائمة الحالية. الجدول أدناه يحتفظ بنفس السلوك والصلاحيات السابقة.",
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(96, 112, 118)
            };
            actionsCard.Controls.Add(BuildUsersActionsPanel());
            actionsCard.Controls.Add(helper);
            actionsCard.Controls.Add(CreateCardTitle("إدارة المستخدمين", "واجهة أوضح مع الحفاظ على نفس التدفق الإداري."));
            page.Controls.Add(actionsCard, 0, 1);

            var gridCard = CreatePageSectionPanel(new Padding(18, 14, 18, 18));
            _gridUsers.Dock = DockStyle.Fill;
            gridCard.Controls.Add(_gridUsers);
            gridCard.Controls.Add(CreateCardTitle("قائمة المستخدمين", "مراجعة الأسماء والأدوار وحالة التفعيل من جدول واحد."));
            page.Controls.Add(gridCard, 0, 2);

            return page;
        }

        private static Control BuildPageHeader(string title, string subtitle)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(18, 92, 89),
                Padding = new Padding(22, 18, 22, 14),
                Margin = new Padding(0, 0, 0, 14)
            };

            var titleLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 34,
                Text = title,
                Font = new Font("Tahoma", 18F, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleRight
            };

            var subtitleLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Text = subtitle,
                Font = new Font("Tahoma", 9F),
                ForeColor = Color.FromArgb(219, 241, 239),
                TextAlign = ContentAlignment.MiddleRight
            };

            panel.Controls.Add(subtitleLabel);
            panel.Controls.Add(titleLabel);
            return panel;
        }

        private static Panel CreatePageSectionPanel(Padding padding)
        {
            return new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = padding,
                Margin = new Padding(0, 0, 0, 14),
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private static Control CreateCardTitle(string title, string subtitle)
        {
            var host = new Panel { Dock = DockStyle.Top, Height = 40 };
            var subtitleLabel = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 18,
                Text = subtitle,
                Font = new Font("Tahoma", 8.3F),
                ForeColor = Color.FromArgb(110, 124, 132),
                TextAlign = ContentAlignment.MiddleRight
            };
            var titleLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 20,
                Text = title,
                Font = new Font("Tahoma", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(27, 58, 74),
                TextAlign = ContentAlignment.MiddleRight
            };
            host.Controls.Add(subtitleLabel);
            host.Controls.Add(titleLabel);
            return host;
        }

        private Panel BuildMovementFilterPanel()
        {
            var host = new Panel { Dock = DockStyle.Top, Height = 126, Padding = new Padding(0, 10, 0, 0), BackColor = Color.White };
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Height = 112,
                ColumnCount = 9,
                RowCount = 3,
                RightToLeft = RightToLeft.No
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
            _dtFrom = new DateTimePicker { Width = 130, Format = DateTimePickerFormat.Short };
            _dtTo = new DateTimePicker { Width = 130, Format = DateTimePickerFormat.Short };
            _cmbMovementProduct = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            _cmbMovementType = new ComboBox { Width = 110, DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            _cmbMovementStatus = new ComboBox { Width = 110, DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            _cmbMovementRows = new ComboBox { Width = 90, DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            _txtMovementSearch = new TextBox { TextAlign = HorizontalAlignment.Right };
            _txtSupplierFilter = new TextBox { TextAlign = HorizontalAlignment.Right };
            _dtFrom.Dock = DockStyle.Fill;
            _dtTo.Dock = DockStyle.Fill;
            _cmbMovementProduct.Dock = DockStyle.Fill;
            _cmbMovementType.Dock = DockStyle.Fill;
            _cmbMovementStatus.Dock = DockStyle.Fill;
            _cmbMovementRows.Dock = DockStyle.Fill;
            _txtMovementSearch.Dock = DockStyle.Fill;
            _txtSupplierFilter.Dock = DockStyle.Fill;

            panel.Controls.Add(CreateFormLabel("المادة"), 0, 0);
            panel.Controls.Add(_cmbMovementProduct, 1, 0);
            panel.Controls.Add(CreateFormLabel("النوع"), 2, 0);
            panel.Controls.Add(_cmbMovementType, 3, 0);
            panel.Controls.Add(CreateFormLabel("الحالة"), 4, 0);
            panel.Controls.Add(_cmbMovementStatus, 5, 0);
            panel.Controls.Add(CreateFormLabel("من"), 6, 0);
            panel.Controls.Add(_dtFrom, 7, 0);
            panel.Controls.Add(CreateButton("بحث", (s, e) => LoadMovements()), 8, 0);

            panel.Controls.Add(CreateFormLabel("إلى"), 6, 1);
            panel.Controls.Add(_dtTo, 7, 1);
            panel.Controls.Add(CreateButton("إعادة ضبط", (s, e) =>
            {
                InitializeMovementFilters();
                _dtFrom.Value = DateTime.Today.AddMonths(-1);
                _dtTo.Value = DateTime.Today;
                if (_txtSupplierFilter != null) _txtSupplierFilter.Text = string.Empty;
                LoadMovementProducts();
                LoadMovements();
            }), 8, 1);

            panel.Controls.Add(CreateFormLabel("بحث"), 0, 2);
            panel.Controls.Add(_txtMovementSearch, 1, 2);
            panel.Controls.Add(CreateFormLabel("عدد الصفوف"), 2, 2);
            panel.Controls.Add(_cmbMovementRows, 3, 2);
            panel.Controls.Add(CreateFormLabel("المورد"), 4, 2);
            panel.Controls.Add(_txtSupplierFilter, 5, 2);
            host.Controls.Add(panel);
            return host;
        }

        private Panel BuildMovementButtons()
        {
            var host = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(0, 10, 0, 0), BackColor = Color.White };
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Height = 42,
                ColumnCount = 7,
                RightToLeft = RightToLeft.No
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28F));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28F));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28F));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28F));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28F));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28F));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.32F));
            panel.Controls.Add(CreateButton("تصدير الحركات CSV", (s, e) => ExportMovementsCsv()), 0, 0);
            panel.Controls.Add(CreateButton("مسح السجل", (s, e) => DeleteAllMovements()), 1, 0);
            panel.Controls.Add(CreateButton("حذف حركة", (s, e) => DeleteSelectedMovement()), 2, 0);
            panel.Controls.Add(CreateButton("رفض", (s, e) => RejectSelectedMovement()), 3, 0);
            panel.Controls.Add(CreateButton("مصادقة", (s, e) => ApproveSelectedMovement()), 4, 0);
            panel.Controls.Add(CreateButton("إضافة حركة", (s, e) => CreateMovement(null)), 5, 0);
            panel.Controls.Add(CreateButton("تحديث", (s, e) => { LoadMovementProducts(); LoadMovements(); }), 6, 0);
            host.Controls.Add(panel);
            return host;
        }

        private Control BuildMovementQuickActionsPanel()
        {
            var host = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.White,
                Padding = new Padding(0, 8, 0, 0)
            };
            host.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            host.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var note = new Label
            {
                Dock = DockStyle.Fill,
                Text = "تفاصيل الحركة تظهر داخل نافذة مستقلة بسيطة، ويمكن من هنا أيضًا حذف حركة واحدة أو مسح سجل الحركات كاملًا.",
                TextAlign = ContentAlignment.TopRight,
                ForeColor = Color.FromArgb(93, 107, 114),
                Font = new Font("Tahoma", 9F),
                Padding = new Padding(6, 14, 6, 6)
            };

            host.Controls.Add(BuildMovementButtons(), 0, 0);
            host.Controls.Add(note, 0, 1);
            return host;
        }

        private Control BuildMovementCreatePanel()
        {
            var host = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RightToLeft = RightToLeft.No,
                BackColor = Color.White,
                Padding = new Padding(0, 8, 0, 0)
            };
            host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

            var form = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RightToLeft = RightToLeft.No,
                BackColor = Color.White
            };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));

            _cmbCreateMovementProduct = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            _cmbCreateMovementType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            _cmbCreateMovementReason = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            _cmbCreateDocumentType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };

            _txtCreateQuantity = new TextBox { Text = "1", TextAlign = HorizontalAlignment.Right };
            _txtCreateDocumentNumber = new TextBox { TextAlign = HorizontalAlignment.Right };
            _txtCreateBeneficiary = new TextBox { TextAlign = HorizontalAlignment.Right };
            _txtCreateSupplier = new TextBox { TextAlign = HorizontalAlignment.Right }; // حقل المورد الجديد
            _txtCreateNotes = new TextBox { Multiline = true, Height = 72, TextAlign = HorizontalAlignment.Right };

            _dtCreateMovementDate = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "yyyy-MM-dd HH:mm",
                Value = DateTime.Now
            };

            _lblCreateProductName = CreateMovementInfoLabel();
            _lblCreateProductCategory = CreateMovementInfoLabel();
            _lblCreateProductQuantity = CreateMovementInfoLabel();
            _lblCreateProductInternalCode = CreateMovementInfoLabel();

            _cmbCreateMovementProduct.SelectedIndexChanged += (s, e) => UpdateMovementCreateProductInfo();
            _cmbCreateMovementType.SelectedIndexChanged += (s, e) => PopulateMovementDocumentTypes();

            ProductDialog.AddField(form, "المادة", _cmbCreateMovementProduct);
            ProductDialog.AddField(form, "نوع الحركة", _cmbCreateMovementType);
            ProductDialog.AddField(form, "الكمية", _txtCreateQuantity);
            ProductDialog.AddField(form, "السبب", _cmbCreateMovementReason);
            ProductDialog.AddField(form, "نوع الوثيقة", _cmbCreateDocumentType);
            ProductDialog.AddField(form, "رقم الوثيقة / المرجع", _txtCreateDocumentNumber);
            ProductDialog.AddField(form, "المستفيد / الجهة", _txtCreateBeneficiary);
            ProductDialog.AddField(form, "المورد", _txtCreateSupplier); // استعمال حقل المورد الجديد
            ProductDialog.AddField(form, "تاريخ الوثيقة", _dtCreateMovementDate);
            ProductDialog.AddField(form, "ملاحظات", _txtCreateNotes);

            var info = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                BackColor = Color.White
            };
            info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            info.Controls.Add(CreateMovementInfoBlock("اسم المادة", _lblCreateProductName), 0, 0);
            info.Controls.Add(CreateMovementInfoBlock("الفئة", _lblCreateProductCategory), 0, 1);
            info.Controls.Add(CreateMovementInfoBlock("الكمية الحالية", _lblCreateProductQuantity), 0, 2);
            info.Controls.Add(CreateMovementInfoBlock("رقم الجرد", _lblCreateProductInternalCode), 0, 3);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                FlowDirection = FlowDirection.RightToLeft,
                RightToLeft = RightToLeft.No,
                Padding = new Padding(0, 8, 0, 0)
            };
            buttons.Controls.Add(CreateButton("إضافة حركة", (s, e) => CreateMovementFromPanel()));

            var rightHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            rightHost.Controls.Add(info);
            rightHost.Controls.Add(buttons);

            host.Controls.Add(form, 0, 0);
            host.Controls.Add(rightHost, 1, 0);
            return host;
        }
        private Control BuildSettingsPanel()
        {
            var page = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16, 16, 16, 16),
                BackColor = Color.FromArgb(243, 249, 248)
            };
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 320));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            page.Controls.Add(BuildPageHeader("الإعدادات", "حدّث عنوان الخادم واستخدم أوامر النسخ الاحتياطي الحالية من واجهة أوضح وأكثر استقرارًا."), 0, 0);

            var settingsCard = CreatePageSectionPanel(new Padding(18, 16, 18, 16));
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 520,
                Height = 250,
                ColumnCount = 2,
                RowCount = 8,
                RightToLeft = RightToLeft.No,
                BackColor = Color.White
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _txtInstitutionName = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right, Margin = new Padding(0, 4, 0, 4) };
            _txtServerIp = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right, Margin = new Padding(0, 4, 0, 4) };
            _txtServerPort = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right, Margin = new Padding(0, 4, 0, 4) };
            _lblConnection = new Label { AutoSize = false, Dock = DockStyle.Fill, ForeColor = Color.FromArgb(45, 94, 98), TextAlign = ContentAlignment.MiddleRight, Font = new Font("Tahoma", 9F, FontStyle.Bold) };

            panel.Controls.Add(_txtInstitutionName, 0, 0);
            panel.Controls.Add(CreateFormLabel("اسم المؤسسة"), 1, 0);
            panel.Controls.Add(_txtServerIp, 0, 1);
            panel.Controls.Add(CreateFormLabel("IP الخادم"), 1, 1);
            panel.Controls.Add(_txtServerPort, 0, 2);
            panel.Controls.Add(CreateFormLabel("المنفذ"), 1, 2);
            var btnSaveSettings = CreateButton("حفظ الإعدادات", (s, e) => SaveClientSettings());
            var btnTestConnection = CreateButton("اختبار الاتصال", (s, e) => TestConnection());
            var btnCreateBackup = CreateButton("إنشاء نسخة احتياطية", (s, e) => CreateBackupWithUx());
            var btnRestoreBackup = CreateButton("استرجاع نسخة احتياطية", (s, e) => RestoreBackupWithUx());
            panel.SetColumnSpan(btnSaveSettings, 2);
            panel.SetColumnSpan(btnTestConnection, 2);
            panel.SetColumnSpan(btnCreateBackup, 2);
            panel.SetColumnSpan(btnRestoreBackup, 2);
            panel.Controls.Add(btnSaveSettings, 0, 3);
            panel.Controls.Add(btnTestConnection, 0, 4);
            panel.Controls.Add(btnCreateBackup, 0, 5);
            panel.Controls.Add(btnRestoreBackup, 0, 6);
            panel.SetColumnSpan(_lblConnection, 2);
            panel.Controls.Add(_lblConnection, 0, 7);
            settingsCard.Controls.Add(panel);
            settingsCard.Controls.Add(CreateCardTitle("اتصال الخادم واسم المؤسسة", "يمكنك تعديل اسم المؤسسة الظاهر في لوحة التحكم، مع الاحتفاظ بأدوات الاتصال والنسخ الاحتياطي الحالية."));
            page.Controls.Add(settingsCard, 0, 1);

            var notesCard = CreatePageSectionPanel(new Padding(18, 16, 18, 16));
            var notes = new Label
            {
                Dock = DockStyle.Fill,
                Text = "هذه الشاشة لا تغيّر المنطق الحالي، لكنها تجمع أدوات الإدارة الأساسية في مساحة واحدة أوضح. إذا فشل اختبار الاتصال أو النسخ الاحتياطي، ستظهر نفس رسائل التحقق الحالية دون أي تغيير وظيفي.",
                Font = new Font("Tahoma", 10F),
                ForeColor = Color.FromArgb(95, 111, 118),
                TextAlign = ContentAlignment.MiddleCenter
            };
            notesCard.Controls.Add(notes);
            notesCard.Controls.Add(CreateCardTitle("ملاحظات تشغيلية", "حافظنا هنا على السلوك السابق نفسه، مع رفع الشكل العام للشاشة فقط."));
            page.Controls.Add(notesCard, 0, 2);
            return page;
        }

        private void NavigateToTab(TabPage page)
        {
            if (page == null)
            {
                return;
            }

            _tabs.SelectedTab = page;
        }

        private void SaveClientSettings()
        {
            int parsedPort;
            if (!int.TryParse((_txtServerPort.Text ?? string.Empty).Trim(), out parsedPort) || parsedPort <= 0)
            {
                Alert("المنفذ غير صحيح.");
                return;
            }

            var institutionName = (_txtInstitutionName.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(institutionName))
            {
                Alert("يرجى إدخال اسم المؤسسة.");
                return;
            }

            var serverIp = (_txtServerIp.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(serverIp))
            {
                Alert("يرجى إدخال عنوان الخادم.");
                return;
            }

            _settings.InstitutionName = institutionName;
            _settings.ServerIp = serverIp;
            _settings.ServerPort = parsedPort;
            _settings.ApiBaseUrl = string.Format("http://{0}:{1}/", serverIp, parsedPort);
            _settings.Save();

            _dashboardControl.SetInstitutionName(_settings.InstitutionName);
            _lblConnection.Text = "تم حفظ الإعدادات بنجاح.";
            _lblConnection.ForeColor = Color.DarkGreen;
        }

        private Panel BuildReportsPanel()
        {
            var host = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.White
            };

            // === منطقة الأوامر في الأعلى ===
            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 120,
                BackColor = Color.FromArgb(245, 245, 245),
                Padding = new Padding(10)
            };

            // التواريخ
            var lblFrom = new Label
            {
                Text = "من تاريخ:",
                Location = new Point(10, 15),
                Size = new Size(60, 20),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _dtFrom = new DateTimePicker
            {
                Location = new Point(75, 12),
                Size = new Size(150, 25),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddDays(-7)
            };

            var lblTo = new Label
            {
                Text = "إلى تاريخ:",
                Location = new Point(240, 15),
                Size = new Size(60, 20),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _dtTo = new DateTimePicker
            {
                Location = new Point(305, 12),
                Size = new Size(150, 25),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };

            // الأزرار
            var btnShowIn = new Button
            {
                Text = "📥 عرض الدخول",
                Location = new Point(10, 55),
                Size = new Size(140, 40),
                BackColor = Color.FromArgb(76, 175, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabIndex = 0
            };
            btnShowIn.FlatAppearance.BorderSize = 0;
            btnShowIn.Click += async (s, e) => await RefreshDailyReportAsync("in");

            var btnShowOut = new Button
            {
                Text = "📤 عرض الخروج",
                Location = new Point(160, 55),
                Size = new Size(140, 40),
                BackColor = Color.FromArgb(244, 67, 54),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabIndex = 1
            };
            btnShowOut.FlatAppearance.BorderSize = 0;
            btnShowOut.Click += async (s, e) => await RefreshDailyReportAsync("out");

            var btnExport = new Button
            {
                Text = "📊 تصدير Excel",
                Location = new Point(310, 55),
                Size = new Size(140, 40),
                BackColor = Color.FromArgb(33, 150, 243),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabIndex = 2
            };
            btnExport.FlatAppearance.BorderSize = 0;
            btnExport.Click += (s, e) => ExportReportToExcel();

            // إضافة كل شيء لـ topPanel
            topPanel.Controls.Add(btnExport);
            topPanel.Controls.Add(btnShowOut);
            topPanel.Controls.Add(btnShowIn);
            topPanel.Controls.Add(_dtTo);
            topPanel.Controls.Add(lblTo);
            topPanel.Controls.Add(_dtFrom);
            topPanel.Controls.Add(lblFrom);

            // === منطقة الجدول في الوسط ===
            var gridContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 10, 10, 10),
                BackColor = Color.White
            };

            _gridDailyReport = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                ColumnHeadersHeight = 35,
                RowTemplate = { Height = 30 }
            };

            gridContainer.Controls.Add(_gridDailyReport);

            // الترتيب مهم جداً: الـ Fill يُضاف أولاً، ثم الـ Top
            host.Controls.Add(gridContainer);  // Fill
            host.Controls.Add(topPanel);       // Top

            return host;
        }

        private async Task RefreshDailyReportAsync(string type)
        {
            try
            {
                DateTime dateFrom = _dtFrom.Value.Date;
                DateTime dateTo = _dtTo.Value.Date;

                if (dateFrom > dateTo)
                {
                    MessageBox.Show("تاريخ البداية يجب أن يكون أصغر من تاريخ النهاية", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var movements = await _apiClient.GetMovementsByDateRangeAsync(
                    _login.Token,
                    dateFrom,
                    dateTo,
                    type
                );

                var dt = new DataTable();
                dt.Columns.Add("رقم القطعة", typeof(string));
                dt.Columns.Add("التاريخ", typeof(string));
                dt.Columns.Add("الكمية", typeof(string));
                dt.Columns.Add("التعيين", typeof(string));
                dt.Columns.Add("ملاحظات", typeof(string));
                dt.Columns.Add("المصدر/المستفيد", typeof(string));
                dt.Columns.Add("القسم", typeof(string));

                foreach (var m in movements)
                {
                    dt.Rows.Add(
                        m.DocumentNumber ?? string.Empty,
                        m.MovementDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                        m.Quantity.ToString("0.##"),
                        m.ProductName ?? string.Empty,
                        m.Notes ?? string.Empty,
                        m.Supplier ?? string.Empty,
                        m.ProductCode ?? string.Empty
                    );
                }

                _gridDailyReport.DataSource = dt;
                MessageBox.Show($"تم تحميل {movements.Count} حركة بنجاح", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ في جلب البيانات:\n\n{ex.Message}", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void ExportReportToExcel()
        {
            // التأكد من وجود بيانات في الجدول قبل التصدير
            if (_currentDailyRows == null || !_currentDailyRows.Any())
            {
                MessageBox.Show("لا توجد بيانات حالياً لتصديرها. يرجى عرض التقرير أولاً.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("تقرير المخزن");
                    worksheet.RightToLeft = true; // ضبط الاتجاه من اليمين لليسار

                    // تحويل القائمة الحالية إلى جدول Excel
                    var table = worksheet.Cell(1, 1).InsertTable(_currentDailyRows);

                    // تنسيق بسيط للجدول
                    table.ShowAutoFilter = true;
                    worksheet.Columns().AdjustToContents();

                    using (var saveDialog = new SaveFileDialog())
                    {
                        saveDialog.Filter = "Excel Files|*.xlsx";
                        saveDialog.FileName = $"تقرير_{_currentDailyType}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";

                        if (saveDialog.ShowDialog() == DialogResult.OK)
                        {
                            workbook.SaveAs(saveDialog.FileName);
                            MessageBox.Show("تم تصدير التقرير بنجاح إلى ملف Excel!", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء التصدير: " + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private async Task RefreshDashboardAsync()
        {
            _dashboardControl.SetLoading(_login);

            try
            {
                var dashboard = await Task.Run(() => _apiClient.GetDashboard());
                _dashboardControl.BindDashboard(_login, dashboard, DateTime.Now);
            }
            catch (Exception ex)
            {
                var message = string.IsNullOrWhiteSpace(ex.Message)
                    ? "تعذر تحديث لوحة التحكم. يرجى التحقق من الاتصال بالخادم ثم إعادة المحاولة."
                    : "تعذر تحديث لوحة التحكم: " + ex.Message;
                _dashboardControl.SetError(_login, message);
            }
        }

        private async Task LoadProductsAsync()
        {
            var filter = _productsControl.GetFilters();
            _productsControl.SetLoading();

            try
            {
                var products = await Task.Run(() => _apiClient.GetProducts(filter));
                if (products == null || products.Count == 0)
                {
                    _productsControl.SetStockClassifications(new Dictionary<int, string>());
                    _productsControl.SetEmpty(IsProductsFilterApplied(filter)
                        ? "لا توجد مواد مطابقة للفلاتر الحالية."
                        : "لا توجد مواد بعد.");
                    return;
                }

                var movements = await Task.Run(() => _apiClient.GetMovements(new MovementFilterRequest
                {
                    Status = AppConstants.MovementStatusApproved,
                    DateFrom = DateTime.Today.AddYears(-1),
                    DateTo = DateTime.Today
                })) ?? new List<StockMovementDto>();

                _productsControl.SetStockClassifications(CalculateProductStockClassifications(products, movements));
                _productsControl.BindProducts(products);
            }
            catch (Exception ex)
            {
                var message = string.IsNullOrWhiteSpace(ex.Message)
                    ? "تعذر تحميل المواد. يرجى التحقق من الاتصال ثم إعادة المحاولة."
                    : "تعذر تحميل المواد: " + ex.Message;
                _productsControl.SetError(message);
            }
        }

        private async void LoadProducts()
        {
            await LoadProductsAsync();
        }

        private static bool IsProductsFilterApplied(ProductFilterRequest filter)
        {
            return filter != null
                && (!string.IsNullOrWhiteSpace(filter.Name)
                    || !string.IsNullOrWhiteSpace(filter.ProductCode)
                    || filter.CategoryId.HasValue
                    || filter.LowStockOnly.GetValueOrDefault());
        }

        private static Dictionary<int, string> CalculateProductStockClassifications(IEnumerable<ProductDto> products, IEnumerable<StockMovementDto> movements)
        {
            var productList = (products ?? Enumerable.Empty<ProductDto>()).Where(product => product != null).ToList();
            var movementLookup = (movements ?? Enumerable.Empty<StockMovementDto>())
                .Where(movement => movement != null)
                .GroupBy(movement => movement.ProductId)
                .ToDictionary(group => group.Key, group => group.ToList());

            var result = new Dictionary<int, string>();
            foreach (var product in productList)
            {
                var overrideValue = ProductExcelLayout.NormalizeStockClassification(ProductExcelLayout.GetStockClassificationOverride(product));
                if (!string.IsNullOrWhiteSpace(overrideValue))
                {
                    result[product.ProductId] = ProductExcelLayout.ToStockClassificationDisplay(overrideValue);
                    continue;
                }

                List<StockMovementDto> productMovements;
                movementLookup.TryGetValue(product.ProductId, out productMovements);
                result[product.ProductId] = ResolveStockClassificationDisplay(productMovements);
            }

            return result;
        }

        private static string ResolveStockClassificationDisplay(IEnumerable<StockMovementDto> movements)
        {
            var approvedMovements = (movements ?? Enumerable.Empty<StockMovementDto>())
                .Where(movement => movement != null)
                .Where(movement => movement.MovementDate.Date >= DateTime.Today.AddYears(-1))
                .ToList();

            var movementCount = approvedMovements.Count;
            var movedQuantity = approvedMovements.Sum(movement => Math.Abs(movement.Quantity));

            if (movementCount <= 0 || movedQuantity <= 0m)
            {
                return "مخزون ميت";
            }

            if (movementCount >= 3 && movedQuantity >= 10m)
            {
                return "مخزون حي";
            }

            return "مخزون نائم";
        }

        private void InitializeMovementFilters()
        {
            _cmbMovementType.Items.Clear();
            _cmbMovementType.Items.Add(new TextValueItem { Text = "الكل", Value = null });
            _cmbMovementType.Items.Add(new TextValueItem { Text = "استلام/إدخال (زيادة)", Value = AppConstants.MovementIn });
            _cmbMovementType.Items.Add(new TextValueItem { Text = "إخراج عادي (نقص)", Value = AppConstants.MovementOut });
            _cmbMovementType.Items.Add(new TextValueItem { Text = "إخراج نهائي (نقص)", Value = AppConstants.MovementOutFinal });
            _cmbMovementType.SelectedIndex = 0;

            _cmbMovementStatus.Items.Clear();
            _cmbMovementStatus.Items.Add(new TextValueItem { Text = "الكل", Value = null });
            _cmbMovementStatus.Items.Add(new TextValueItem { Text = "في انتظار المصادقة", Value = AppConstants.MovementStatusPending });
            _cmbMovementStatus.Items.Add(new TextValueItem { Text = "مصادق عليها", Value = AppConstants.MovementStatusApproved });
            _cmbMovementStatus.Items.Add(new TextValueItem { Text = "مرفوضة", Value = AppConstants.MovementStatusRejected });
            _cmbMovementStatus.SelectedIndex = 0;

            if (_cmbMovementRows != null)
            {
                _cmbMovementRows.Items.Clear();
                _cmbMovementRows.Items.AddRange(new object[] { "10", "25", "50", "100" });
                _cmbMovementRows.SelectedItem = "25";
            }

            if (_txtMovementSearch != null)
            {
                _txtMovementSearch.Text = string.Empty;
            }

            if (_dtFrom != null)
            {
                _dtFrom.Value = DateTime.Today.AddMonths(-1);
            }

            if (_dtTo != null)
            {
                _dtTo.Value = DateTime.Today;
            }

            if (_cmbMovementProduct != null)
            {
                _cmbMovementProduct.Items.Clear();
                _cmbMovementProduct.Items.Add(new ProductSelectionItem { ProductId = 0, DisplayText = "كل المواد" });
                _cmbMovementProduct.SelectedIndex = 0;
            }

            InitializeMovementCreateInputs();
        }

        private void LoadMovementProducts()
        {
            _movementProducts = _apiClient.GetProducts(new ProductFilterRequest());

            if (_cmbMovementProduct == null)
            {
                return;
            }

            var selectedId = (_cmbMovementProduct.SelectedItem as ProductSelectionItem)?.ProductId ?? 0;
            var items = new List<ProductSelectionItem>
            {
                new ProductSelectionItem { ProductId = 0, DisplayText = "كل المواد" }
            };

            items.AddRange((_movementProducts ?? new List<ProductDto>())
                .OrderBy(p => p.ProductName ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
                .Select(p => new ProductSelectionItem
                {
                    ProductId = p.ProductId,
                    Product = p,
                    DisplayText = string.Format(CultureInfo.CurrentCulture, "{0} | {1}", p.ProductName, p.InternalCode)
                }));

            _cmbMovementProduct.BeginUpdate();
            _cmbMovementProduct.Items.Clear();
            _cmbMovementProduct.Items.AddRange(items.Cast<object>().ToArray());
            var selectedIndex = items.FindIndex(i => i.ProductId == selectedId);
            _cmbMovementProduct.SelectedIndex = selectedIndex >= 0 ? selectedIndex : 0;
            _cmbMovementProduct.EndUpdate();

            PopulateMovementCreateProducts();
        }

        private void PopulateMovementCreateProducts()
        {
            if (_cmbCreateMovementProduct == null)
            {
                return;
            }

            var selectedId = (_cmbCreateMovementProduct.SelectedItem as ProductSelectionItem)?.ProductId ?? 0;
            var items = (_movementProducts ?? new List<ProductDto>())
                .OrderBy(p => p.ProductName ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
                .Select(p => new ProductSelectionItem
                {
                    ProductId = p.ProductId,
                    Product = p,
                    DisplayText = string.Format(
                        CultureInfo.CurrentCulture,
                        "{0} ({1})",
                        p.ProductName,
                        string.IsNullOrWhiteSpace(ProductExcelLayout.GetProductCodeDisplay(p))
                            ? ProductExcelLayout.GetInternalCodeDisplay(p)
                            : ProductExcelLayout.GetProductCodeDisplay(p))
                })
                .Cast<object>()
                .ToArray();

            _cmbCreateMovementProduct.BeginUpdate();
            _cmbCreateMovementProduct.Items.Clear();
            _cmbCreateMovementProduct.Items.AddRange(items);
            if (_cmbCreateMovementProduct.Items.Count > 0)
            {
                var selectedIndex = -1;
                for (var i = 0; i < _cmbCreateMovementProduct.Items.Count; i++)
                {
                    var item = _cmbCreateMovementProduct.Items[i] as ProductSelectionItem;
                    if (item != null && item.ProductId == selectedId)
                    {
                        selectedIndex = i;
                        break;
                    }
                }

                _cmbCreateMovementProduct.SelectedIndex = selectedIndex >= 0 ? selectedIndex : 0;
            }
            _cmbCreateMovementProduct.EndUpdate();

            UpdateMovementCreateProductInfo();
        }

        private void InitializeMovementCreateInputs()
        {
            if (_cmbCreateMovementType != null)
            {
                _cmbCreateMovementType.Items.Clear();
                _cmbCreateMovementType.Items.Add(new TextValueItem { Text = "استلام/إدخال (زيادة)", Value = AppConstants.MovementIn });
                _cmbCreateMovementType.Items.Add(new TextValueItem { Text = "إخراج عادي (نقص)", Value = AppConstants.MovementOut });
                _cmbCreateMovementType.Items.Add(new TextValueItem { Text = "إخراج نهائي (نقص)", Value = AppConstants.MovementOutFinal });
                _cmbCreateMovementType.SelectedIndex = 0;
            }

            if (_cmbCreateMovementReason != null)
            {
                _cmbCreateMovementReason.Items.Clear();
                _cmbCreateMovementReason.Items.AddRange(new object[] { "شراء", "بيع", "مرتجع", "تلف", "تحويل", "هبة", "جرد", "أسباب أخرى" });
                _cmbCreateMovementReason.SelectedIndex = 0;
            }

            if (_txtCreateQuantity != null)
            {
                _txtCreateQuantity.Text = "1";
            }

            if (_txtCreateDocumentNumber != null)
            {
                _txtCreateDocumentNumber.Text = string.Empty;
            }

            if (_txtCreateBeneficiary != null)
            {
                _txtCreateBeneficiary.Text = string.Empty;
            }

            if (_txtCreateSupplier != null)
            {
                _txtCreateSupplier.Text = string.Empty;   // ← السطر الجديد لتصفية المورد
            }

            if (_txtCreateNotes != null)
            {
                _txtCreateNotes.Text = string.Empty;
            }

            if (_dtCreateMovementDate != null)
            {
                _dtCreateMovementDate.Value = DateTime.Now;
            }

            PopulateMovementDocumentTypes();
        }
        private void PopulateMovementDocumentTypes()
        {
            if (_cmbCreateDocumentType == null)
            {
                return;
            }

            var previous = _cmbCreateDocumentType.SelectedItem == null ? null : _cmbCreateDocumentType.SelectedItem.ToString();
            var selectedType = _cmbCreateMovementType == null ? null : _cmbCreateMovementType.SelectedItem as TextValueItem;
            _cmbCreateDocumentType.Items.Clear();
            var items = new List<string> { "اختر" };
            if (selectedType != null && string.Equals(selectedType.Value, AppConstants.MovementIn, StringComparison.OrdinalIgnoreCase))
            {
                items.AddRange(new[] { "وصل استلام", "وصل خروج", "فاتورة", "محضر استلام" });
            }
            else if (selectedType != null && string.Equals(selectedType.Value, AppConstants.MovementOutFinal, StringComparison.OrdinalIgnoreCase))
            {
                items.AddRange(new[] { "فاتورة", "محضر تحويل", "محضر تنازل", "محضر شطب", "ضياع / كسر" });
            }
            else
            {
                items.AddRange(new[] { "وصل خروج", "محضر تحويل", "محضر تنازل", "سند خروج" });
            }

            _cmbCreateDocumentType.Items.AddRange(items.Cast<object>().ToArray());

            if (!string.IsNullOrWhiteSpace(previous) && _cmbCreateDocumentType.Items.Contains(previous))
            {
                _cmbCreateDocumentType.SelectedItem = previous;
            }
            else
            {
                _cmbCreateDocumentType.SelectedIndex = 0;
            }
        }

        private void UpdateMovementCreateProductInfo()
        {
            var selected = _cmbCreateMovementProduct == null ? null : _cmbCreateMovementProduct.SelectedItem as ProductSelectionItem;
            var product = selected == null ? null : selected.Product;
            if (_lblCreateProductName != null) _lblCreateProductName.Text = product == null ? string.Empty : product.ProductName;
            if (_lblCreateProductCategory != null) _lblCreateProductCategory.Text = product == null ? string.Empty : ProductExcelLayout.GetCategoryDisplay(product);
            if (_lblCreateProductQuantity != null) _lblCreateProductQuantity.Text = product == null ? string.Empty : product.CurrentQuantity.ToString("0.##", CultureInfo.CurrentCulture);
            if (_lblCreateProductInternalCode != null) _lblCreateProductInternalCode.Text = product == null ? string.Empty : ProductExcelLayout.GetInternalCodeDisplay(product);
        }

        private void LoadMovements()
        {
            var selectedMovementType = _cmbMovementType.SelectedItem as TextValueItem;
            var selectedStatus = _cmbMovementStatus.SelectedItem as TextValueItem;
            var searchText = _txtMovementSearch == null ? string.Empty : _txtMovementSearch.Text.Trim();
            var filter = new MovementFilterRequest
            {
                ProductId = (_cmbMovementProduct.SelectedItem as ProductSelectionItem)?.ProductId > 0
                    ? (int?)((_cmbMovementProduct.SelectedItem as ProductSelectionItem).ProductId)
                    : null,
                ProductName = string.IsNullOrWhiteSpace(searchText) ? null : searchText,
                DateFrom = _dtFrom.Value.Date,
                DateTo = _dtTo.Value.Date,
                MovementType = selectedMovementType == null ? null : selectedMovementType.Value,
                Status = selectedStatus == null ? null : selectedStatus.Value,
                Supplier = _txtSupplierFilter == null || string.IsNullOrWhiteSpace(_txtSupplierFilter.Text)
                    ? null
                    : _txtSupplierFilter.Text.Trim()
            };
            var movements = _apiClient.GetMovements(filter) ?? new List<StockMovementDto>();
            int maxRows;
            if (_cmbMovementRows != null && int.TryParse(_cmbMovementRows.SelectedItem == null ? null : _cmbMovementRows.SelectedItem.ToString(), out maxRows) && maxRows > 0)
            {
                movements = movements.Take(maxRows).ToList();
            }

            _gridMovements.DataSource = movements;
            ConfigureMovementsGrid();
        }

        private void LoadUsers()
        {
            _gridUsers.DataSource = _apiClient.GetUsers();
            ConfigureUsersGrid();
        }

        private async void ShowLowStockProducts()
        {
            _productsControl.SetLowStockFilter(true);
            _tabs.SelectedTab = _productsTab;
            await LoadProductsAsync();
        }

        private void OpenProductsTabForMovement(string movementType)
        {
            _tabs.SelectedTab = _movementsTab;
            CreateMovement(movementType);
        }

        private async void RefreshDashboardAfterChange()
        {
            await RefreshDashboardAsync();
        }

        private async void EditProduct(ProductDto product)
        {
            using (var dialog = new ProductDialog(GetProductDialogCategories(product), _units, product))
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                if (product == null) _apiClient.CreateProduct(dialog.Request);
                else _apiClient.UpdateProduct(new UpdateProductRequest
                {
                    ProductId = product.ProductId,
                    InternalCode = product.InternalCode,
                    ProductName = dialog.Request.ProductName,
                    ProductCode = dialog.Request.ProductCode,
                    CategoryId = dialog.Request.CategoryId,
                    CurrentQuantity = dialog.Request.CurrentQuantity,
                    PurchasePrice = dialog.Request.PurchasePrice,
                    SalePrice = dialog.Request.SalePrice,
                    MinimumStock = dialog.Request.MinimumStock,
                    UnitId = dialog.Request.UnitId,
                    Notes = ProductExcelLayout.BuildNotes(
                        dialog.Request.Notes,
                        ProductExcelLayout.ParseNotes(product.Notes))
                });
                await LoadProductsAsync();
                RefreshDashboardAfterChange();
            }
        }

        private List<LookupItemDto> GetProductDialogCategories(ProductDto product)
        {
            var displayedProducts = (_productsControl.GetDisplayedProducts() ?? Enumerable.Empty<ProductDto>()).ToList();
            var dialogCategories = displayedProducts
                .Where(p => p != null && p.CategoryId > 0)
                .GroupBy(
                    p => ProductExcelLayout.GetCategoryDisplay(p) ?? string.Empty,
                    StringComparer.OrdinalIgnoreCase)
                .Select(group =>
                {
                    var first = group.First();
                    var displayName = ProductExcelLayout.GetCategoryDisplay(first);
                    if (string.IsNullOrWhiteSpace(displayName))
                    {
                        displayName = first.CategoryName ?? string.Empty;
                    }

                    return new LookupItemDto
                    {
                        Id = first.CategoryId,
                        Name = displayName
                    };
                })
                .Where(c => !string.IsNullOrWhiteSpace(c.Name))
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            if (product != null && product.CategoryId > 0)
            {
                var productCategoryName = ProductExcelLayout.GetCategoryDisplay(product);
                if (string.IsNullOrWhiteSpace(productCategoryName))
                {
                    productCategoryName = product.CategoryName ?? string.Empty;
                }

                if (!string.IsNullOrWhiteSpace(productCategoryName)
                    && !dialogCategories.Any(c => c.Id == product.CategoryId || string.Equals(c.Name, productCategoryName, StringComparison.OrdinalIgnoreCase)))
                {
                    dialogCategories.Add(new LookupItemDto
                    {
                        Id = product.CategoryId,
                        Name = productCategoryName
                    });
                }
            }

            if (dialogCategories.Count > 0)
            {
                return dialogCategories
                    .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
            }

            return (_categories ?? new List<LookupItemDto>())
                .Select(c => new LookupItemDto
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToList();
        }

        private void EditSelectedProduct()
        {
            var product = _productsControl.GetSelectedProduct();
            if (product == null) { Alert("يرجى تحديد مادة من جدول المواد أولًا ثم إعادة المحاولة."); return; }
            EditProduct(product);
        }

        private async void DeleteSelectedProduct()
        {
            var product = _productsControl.GetSelectedProduct();
            if (product == null) { Alert("يرجى تحديد مادة من جدول المواد أولًا ثم إعادة المحاولة."); return; }
            if (MessageBox.Show("هل تريد حذف المادة المحددة؟", "تأكيد", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _apiClient.DeleteProduct(product.ProductId);
                await LoadProductsAsync();
                RefreshDashboardAfterChange();
            }
        }

        private async void CreateMovement(string type)
        {
            LoadMovementProducts();
            try
            {
                using (var dialog = new MovementDialog(_movementProducts, type))
                {
                    if (dialog.ShowDialog() != DialogResult.OK) return;
                    _apiClient.CreateMovement(dialog.Request);
                }

                await LoadProductsAsync();
                LoadMovementProducts();
                LoadMovements();
                RefreshDashboardAfterChange();
            }
            catch (Exception ex)
            {
                Alert(string.IsNullOrWhiteSpace(ex.Message) ? "تعذر إنشاء الحركة." : ex.Message);
            }
        }

        private async void CreateMovementFromPanel()
        {
            var selectedProduct = _cmbCreateMovementProduct == null ? null : _cmbCreateMovementProduct.SelectedItem as ProductSelectionItem;
            var selectedType = _cmbCreateMovementType == null ? null : _cmbCreateMovementType.SelectedItem as TextValueItem;
            decimal quantity;

            if (selectedProduct == null || selectedProduct.Product == null)
            {
                Alert("يرجى اختيار مادة من القائمة.");
                return;
            }

            if (_txtCreateQuantity == null
                || (!decimal.TryParse(_txtCreateQuantity.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out quantity)
                    && !decimal.TryParse(_txtCreateQuantity.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out quantity)))
            {
                Alert("يرجى إدخال كمية صحيحة.");
                return;
            }

            if (quantity <= 0)
            {
                Alert("يجب أن تكون الكمية أكبر من صفر.");
                return;
            }

            var notesParts = new List<string>();
            if (_cmbCreateMovementReason != null && _cmbCreateMovementReason.SelectedItem != null)
            {
                notesParts.Add("السبب: " + _cmbCreateMovementReason.SelectedItem);
            }

            if (_txtCreateBeneficiary != null && !string.IsNullOrWhiteSpace(_txtCreateBeneficiary.Text))
            {
                notesParts.Add("الجهة/المستفيد: " + _txtCreateBeneficiary.Text.Trim());
            }

            if (_txtCreateNotes != null && !string.IsNullOrWhiteSpace(_txtCreateNotes.Text))
            {
                notesParts.Add(_txtCreateNotes.Text.Trim());
            }

            var request = new StockMovementRequest
            {
                ProductId = selectedProduct.ProductId,
                MovementType = selectedType == null ? AppConstants.MovementIn : selectedType.Value,
                Quantity = quantity,
                MovementDate = _dtCreateMovementDate == null
         ? (DateTime?)DateTime.Now
         : new DateTime(
             _dtCreateMovementDate.Value.Year,
             _dtCreateMovementDate.Value.Month,
             _dtCreateMovementDate.Value.Day,
             _dtCreateMovementDate.Value.Hour,
             _dtCreateMovementDate.Value.Minute,
             _dtCreateMovementDate.Value.Second),
                DocumentType = _cmbCreateDocumentType == null || _cmbCreateDocumentType.SelectedIndex <= 0
         ? null
         : _cmbCreateDocumentType.SelectedItem.ToString(),
                DocumentNumber = _txtCreateDocumentNumber == null
         ? null
         : _txtCreateDocumentNumber.Text.Trim(),

                Supplier = _txtCreateBeneficiary == null
         ? null
         : _txtCreateBeneficiary.Text.Trim(),

                Notes = string.Join(Environment.NewLine, notesParts.Where(p => !string.IsNullOrWhiteSpace(p)))
            };
            _apiClient.CreateMovement(request);
            InitializeMovementCreateInputs();
            await LoadProductsAsync();
            LoadMovementProducts();
            LoadMovements();
            RefreshDashboardAfterChange();
        }

        private StockMovementDto GetSelectedMovement()
        {
            return _gridMovements.CurrentRow == null ? null : _gridMovements.CurrentRow.DataBoundItem as StockMovementDto;
        }

        private async void ApproveSelectedMovement()
        {
            var movement = GetSelectedMovement();
            if (movement == null)
            {
                Alert("يرجى تحديد حركة من الجدول أولًا.");
                return;
            }

            if (!string.Equals(movement.Status, AppConstants.MovementStatusPending, StringComparison.OrdinalIgnoreCase))
            {
                Alert("يمكن المصادقة على الحركات التي ما زالت في انتظار المصادقة فقط.");
                return;
            }

            var notes = PromptDialog.ShowPrompt("ملاحظات المصادقة (اختياري):", "مصادقة الحركة", string.Empty);
            _apiClient.ApproveMovement(movement.MovementId, new MovementDecisionRequest { Notes = notes });
            await LoadProductsAsync();
            LoadMovementProducts();
            LoadMovements();
            RefreshDashboardAfterChange();
        }

        private async void RejectSelectedMovement()
        {
            var movement = GetSelectedMovement();
            if (movement == null)
            {
                Alert("يرجى تحديد حركة من الجدول أولًا.");
                return;
            }

            if (!string.Equals(movement.Status, AppConstants.MovementStatusPending, StringComparison.OrdinalIgnoreCase))
            {
                Alert("يمكن رفض الحركات التي ما زالت في انتظار المصادقة فقط.");
                return;
            }

            var reason = PromptDialog.ShowPrompt("سبب الرفض:", "رفض الحركة", string.Empty);
            if (string.IsNullOrWhiteSpace(reason))
            {
                Alert("سبب الرفض مطلوب.");
                return;
            }

            var notes = PromptDialog.ShowPrompt("ملاحظات إضافية (اختياري):", "ملاحظات الرفض", string.Empty);
            _apiClient.RejectMovement(movement.MovementId, new MovementDecisionRequest
            {
                RejectionReason = reason.Trim(),
                Notes = notes
            });
            await LoadProductsAsync();
            LoadMovementProducts();
            LoadMovements();
            RefreshDashboardAfterChange();
        }

        private async void DeleteSelectedMovement()
        {
            var movement = GetSelectedMovement();
            if (movement == null)
            {
                Alert("يرجى تحديد حركة من الجدول أولًا.");
                return;
            }

            if (MessageBox.Show("هل تريد حذف الحركة المحددة؟", "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            _apiClient.DeleteMovement(movement.MovementId);
            await LoadProductsAsync();
            LoadMovementProducts();
            LoadMovements();
            RefreshDashboardAfterChange();
        }

        private async void DeleteAllMovements()
        {
            if (MessageBox.Show("هل تريد مسح سجل الحركات بالكامل؟", "تأكيد مسح السجل", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            _apiClient.DeleteAllMovements();
            await LoadProductsAsync();
            LoadMovementProducts();
            LoadMovements();
            RefreshDashboardAfterChange();
        }

        private void CreateUser()
        {
            if (!string.Equals(_login.RoleName, AppConstants.RoleAdmin, StringComparison.OrdinalIgnoreCase))
            {
                Alert("هذه الشاشة متاحة للمدير فقط.");
                return;
            }

            using (var dialog = new UserDialog())
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                _apiClient.CreateUser(dialog.Request);
                LoadUsers();
            }
        }


        private void ExportProductsExcel()
        {
            using (var dialog = new SaveFileDialog { Filter = "Excel Workbook|*.xlsx", FileName = "materials.xlsx" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                WriteProductsExcel(dialog.FileName, _productsControl.GetDisplayedProducts());
                Alert("تم تصدير المواد إلى Excel بنجاح.");
            }
        }

        private async Task ImportProductsExcelAsync()
        {
            using (var dialog = new OpenFileDialog { Filter = "Excel Workbook|*.xlsx;*.xlsm", Title = "استيراد المواد من Excel" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;

                try
                {
                    var importedRows = ReadProductsFromExcel(dialog.FileName);
                    if (importedRows.Count == 0)
                    {
                        Alert("ملف Excel لا يحتوي على مواد قابلة للاستيراد.");
                        return;
                    }

                    var existingCodes = new HashSet<string>(
                        _apiClient
                            .GetProducts(new ProductFilterRequest())
                            .Select(product => NormalizeProductCode(product.ProductCode))
                            .Where(code => !string.IsNullOrWhiteSpace(code)),
                        StringComparer.OrdinalIgnoreCase);

                    var fileCodeCounts = BuildImportCodeCounts(importedRows);
                    var reservedCodes = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);
                    var importCodeSequences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    PrepareImportedProductRows(importedRows, fileCodeCounts, reservedCodes, importCodeSequences);

                    var importedCount = 0;
                    var adjustedCodeCount = 0;
                    var failedCount = 0;
                    var failureMessages = new List<string>();

                    foreach (var importedRow in importedRows)
                    {
                        try
                        {
                            if (TryCreateImportedProduct(importedRow, reservedCodes, importCodeSequences))
                            {
                                importedCount++;
                                if (importedRow.CodeAdjusted)
                                {
                                    adjustedCodeCount++;
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            failedCount++;
                            if (failureMessages.Count < 3)
                            {
                                failureMessages.Add(string.Format(
                                    CultureInfo.CurrentCulture,
                                    "الصف {0}: {1}",
                                    importedRow.SourceRowNumber,
                                    ExtractMessage(ex)));
                            }
                        }
                    }

                    await LoadProductsAsync();
                    RefreshDashboardAfterChange();

                    var adjustedRows = importedRows
                        .Where(row => row != null && row.CodeAdjusted)
                        .ToList();

                    var message = string.Format(
                        CultureInfo.CurrentCulture,
                        "ملخص استيراد Excel:\nتم استيراد {0} مادة بنجاح.\nتم تعديل أكواد {1} مادة بسبب التكرار.\nفشل استيراد {2} مادة.",
                        importedCount,
                        adjustedCodeCount,
                        failedCount);

                    if (adjustedRows.Count > 0)
                    {
                        var displayedChanges = adjustedRows
                            .Take(10)
                            .Select(FormatImportCodeChange)
                            .ToList();

                        message += "\n\nتغييرات الأكواد:\n" + string.Join("\n", displayedChanges);

                        if (adjustedRows.Count > displayedChanges.Count)
                        {
                            message += string.Format(
                                CultureInfo.CurrentCulture,
                                "\nوتم تعديل {0} كود إضافي...",
                                adjustedRows.Count - displayedChanges.Count);
                        }
                    }

                    if (failureMessages.Count > 0)
                    {
                        message += "\n\nأمثلة على الأخطاء:\n" + string.Join("\n", failureMessages);
                    }

                    Alert(message);
                }
                catch (Exception ex)
                {
                    ShowError("تعذر استيراد ملف Excel: " + ex.Message, "استيراد المواد");
                }
            }
        }

        private async Task DeleteAllProductsAsync()
        {
            var products = _productsControl.GetDisplayedProducts().ToList();
            if (products.Count == 0)
            {
                Alert("لا توجد مواد معروضة حاليًا لحذفها.");
                return;
            }

            var confirmation = MessageBox.Show(
                string.Format("سيتم حذف {0} مادة من القائمة الحالية. هل تريد المتابعة؟", products.Count),
                "تأكيد حذف الكل",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirmation != DialogResult.Yes)
            {
                return;
            }

            try
            {
                foreach (var product in products)
                {
                    _apiClient.DeleteProduct(product.ProductId);
                }

                await LoadProductsAsync();
                RefreshDashboardAfterChange();
                Alert("تم حذف جميع المواد المعروضة بنجاح.");
            }
            catch (Exception ex)
            {
                ShowError("تعذر حذف جميع المواد: " + ex.Message, "حذف الكل");
            }
        }

        private void ExportProductsCsv()
        {
            using (var dialog = new SaveFileDialog { Filter = "CSV Files|*.csv", FileName = "materials-report.csv" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                WriteProductsCsv(dialog.FileName, _productsControl.GetDisplayedProducts());
                Alert("تم تصدير المواد بنجاح.");
            }
        }

        private void WriteProductsExcel(string filePath, IEnumerable<ProductDto> products)
        {
            using (var workbook = new XLWorkbook())
            {
                var sheet = workbook.Worksheets.Add("المواد");
                var headers = ProductExcelLayout.ExactHeaders;

                for (var i = 0; i < headers.Length; i++)
                {
                    sheet.Cell(1, i + 1).Value = headers[i];
                }

                var row = 2;
                foreach (var product in products ?? Enumerable.Empty<ProductDto>())
                {
                    sheet.Cell(row, 1).Value = ProductExcelLayout.GetRowNumberDisplay(product) ?? (row - 1).ToString(CultureInfo.InvariantCulture);
                    sheet.Cell(row, 2).Value = ProductExcelLayout.GetCategoryDisplay(product);
                    sheet.Cell(row, 3).Value = product.ProductName ?? string.Empty;
                    sheet.Cell(row, 4).Value = ProductExcelLayout.GetProductCodeDisplay(product);
                    sheet.Cell(row, 5).Value = ProductExcelLayout.GetInternalCodeDisplay(product);
                    sheet.Cell(row, 6).Value = ProductExcelLayout.GetPriceDisplay(product);
                    sheet.Cell(row, 7).Value = ProductExcelLayout.GetQuantityDisplay(product);
                    sheet.Cell(row, 8).Value = ProductExcelLayout.GetTotalDisplay(product);
                    sheet.Cell(row, 9).Value = ProductExcelLayout.GetSupplierName(product);
                    sheet.Cell(row, 10).Value = ProductExcelLayout.GetDisplayDate(product);
                    row++;
                }

                var range = sheet.Range(1, 1, Math.Max(1, row - 1), headers.Length);
                range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                sheet.Row(1).Style.Font.Bold = true;
                sheet.Row(1).Style.Fill.BackgroundColor = XLColor.LightBlue;
                sheet.Columns().AdjustToContents();
                sheet.RightToLeft = true;
                workbook.SaveAs(filePath);
            }
        }

        private List<ImportedProductRow> ReadProductsFromExcel(string filePath)
        {
            var imported = new List<ImportedProductRow>();

            using (var workbook = new XLWorkbook(filePath))
            {
                var sheet = workbook.Worksheets.First();
                var headerMap = BuildExcelHeaderMap(sheet);
                var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;

                for (var row = 2; row <= lastRow; row++)
                {
                    var name = GetCellTextWithFallback(sheet, row, headerMap, 3, ProductExcelLayout.HeaderProductName, "المادة", "اسم المنتج", "ProductName", "Name");
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        continue;
                    }

                    var rowNumberDisplay = GetCellDisplayTextWithFallback(sheet, row, headerMap, 1, ProductExcelLayout.HeaderRowNumber, "رقم", "No", "N", "#");
                    var categoryName = GetCellDisplayTextWithFallback(sheet, row, headerMap, 2, ProductExcelLayout.HeaderCategory, "الصنف", "التصنيف", "Category", "CategoryName");
                    var supplierName = GetCellDisplayTextWithFallback(sheet, row, headerMap, 9, ProductExcelLayout.HeaderSupplier, "Supplier");
                    var productCodeDisplay = GetCellDisplayTextWithFallback(sheet, row, headerMap, 4, ProductExcelLayout.HeaderProductCode, "رقم RGE / رقم البطاقة", "رقم RGE", "رقم البطاقة", "RGE", "ProductCode", "Code");
                    var productCode = BuildImportedProductCode(productCodeDisplay, row);
                    var internalCode = GetCellDisplayTextWithFallback(sheet, row, headerMap, 5, ProductExcelLayout.HeaderInternalCode, "Inventaire", "InventoryNumber", "InternalCode");
                    var priceDisplay = GetCellDisplayTextWithFallback(sheet, row, headerMap, 6, ProductExcelLayout.HeaderPrice, "السعر (دج)", "سعر الشراء", "PurchasePrice");
                    var quantityDisplay = GetCellDisplayTextWithFallback(sheet, row, headerMap, 7, ProductExcelLayout.HeaderQuantity, "Quantité", "Quantity");
                    var totalDisplay = GetCellDisplayTextWithFallback(sheet, row, headerMap, 8, ProductExcelLayout.HeaderTotal, "Total");
                    var dateDisplay = GetCellDisplayTextWithFallback(sheet, row, headerMap, 10, ProductExcelLayout.HeaderDate, "Date");

                    imported.Add(new ImportedProductRow
                    {
                        SourceRowNumber = row,
                        OriginalProductCode = productCode,
                        Request = new CreateProductRequest
                        {
                            InternalCode = string.IsNullOrWhiteSpace(internalCode) ? null : internalCode,
                            ProductName = name,
                            ProductCode = productCode,
                            CategoryId = ResolveCategoryId(categoryName),
                            CurrentQuantity = GetCellDecimalWithFallback(sheet, row, headerMap, 7, ProductExcelLayout.HeaderQuantity, "Quantité", "Quantity"),
                            PurchasePrice = GetCellDecimalWithFallback(sheet, row, headerMap, 6, ProductExcelLayout.HeaderPrice, "السعر (دج)", "سعر الشراء", "PurchasePrice"),
                            SalePrice = 0m,
                            MinimumStock = 0m,
                            UnitId = null,
                            Notes = ProductExcelLayout.BuildNotes(
                                string.Empty,
                                new ProductExcelMetadata
                                {
                                    SupplierName = supplierName,
                                    RowNumberDisplay = rowNumberDisplay,
                                    CategoryDisplay = categoryName,
                                    ProductCodeDisplay = productCodeDisplay,
                                    InternalCodeDisplay = internalCode,
                                    PriceDisplay = priceDisplay,
                                    QuantityDisplay = quantityDisplay,
                                    TotalDisplay = totalDisplay,
                                    DateDisplay = dateDisplay
                                }),
                            CreatedAtOverride = GetCellDateWithFallback(sheet, row, headerMap, 10, ProductExcelLayout.HeaderDate, "Date")
                        }
                    });
                }
            }

            return imported;
        }

        private Dictionary<string, int> BuildExcelHeaderMap(IXLWorksheet sheet)
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var headerRow = sheet.Row(1);
            var lastCell = headerRow.LastCellUsed()?.Address.ColumnNumber ?? 0;
            for (var col = 1; col <= lastCell; col++)
            {
                var key = GetCellDisplayValue(headerRow.Cell(col));
                if (!string.IsNullOrWhiteSpace(key) && !map.ContainsKey(key))
                {
                    map.Add(key, col);
                }
            }
            return map;
        }

        private static string GetCellText(IXLWorksheet sheet, int row, IDictionary<string, int> headerMap, params string[] names)
        {
            foreach (var name in names)
            {
                int col;
                if (headerMap.TryGetValue(name, out col))
                {
                    return GetCellDisplayValue(sheet.Cell(row, col));
                }
            }
            return string.Empty;
        }

        private static string GetCellDisplayText(IXLWorksheet sheet, int row, IDictionary<string, int> headerMap, params string[] names)
        {
            foreach (var name in names)
            {
                int col;
                if (headerMap.TryGetValue(name, out col))
                {
                    var cell = sheet.Cell(row, col);
                    return (cell.GetFormattedString() ?? cell.GetString() ?? string.Empty).Trim();
                }
            }

            return string.Empty;
        }

        private static string GetCellTextWithFallback(IXLWorksheet sheet, int row, IDictionary<string, int> headerMap, int fallbackColumn, params string[] names)
        {
            var value = GetCellText(sheet, row, headerMap, names);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            return GetCellDisplayValue(GetCellByColumn(sheet, row, fallbackColumn));
        }

        private static string GetCellDisplayTextWithFallback(IXLWorksheet sheet, int row, IDictionary<string, int> headerMap, int fallbackColumn, params string[] names)
        {
            var value = GetCellDisplayText(sheet, row, headerMap, names);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            var cell = GetCellByColumn(sheet, row, fallbackColumn);
            return GetCellDisplayValue(cell);
        }

        private static string GetCellDisplayValue(IXLCell cell)
        {
            if (cell == null)
            {
                return string.Empty;
            }

            return (cell.GetFormattedString() ?? cell.GetString() ?? string.Empty).Trim();
        }

        private static decimal GetCellDecimal(IXLWorksheet sheet, int row, IDictionary<string, int> headerMap, params string[] names)
        {
            var text = GetCellDisplayText(sheet, row, headerMap, names);
            decimal value;
            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out value))
            {
                return value;
            }

            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }

            return 0m;
        }

        private static decimal GetCellDecimalWithFallback(IXLWorksheet sheet, int row, IDictionary<string, int> headerMap, int fallbackColumn, params string[] names)
        {
            var text = GetCellDisplayTextWithFallback(sheet, row, headerMap, fallbackColumn, names);
            decimal value;
            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out value))
            {
                return value;
            }

            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }

            return 0m;
        }

        private static DateTime? GetCellDate(IXLWorksheet sheet, int row, IDictionary<string, int> headerMap, params string[] names)
        {
            foreach (var name in names)
            {
                int col;
                if (!headerMap.TryGetValue(name, out col))
                {
                    continue;
                }

                var cell = sheet.Cell(row, col);
                if (cell == null || cell.IsEmpty())
                {
                    continue;
                }

                DateTime dateValue;
                if (DateTime.TryParse(cell.GetFormattedString(), CultureInfo.CurrentCulture, DateTimeStyles.None, out dateValue)
                    || DateTime.TryParse(cell.GetFormattedString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out dateValue)
                    || DateTime.TryParse(cell.GetString(), CultureInfo.CurrentCulture, DateTimeStyles.None, out dateValue)
                    || DateTime.TryParse(cell.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out dateValue))
                {
                    return dateValue.Date;
                }

                double oaDate;
                if (double.TryParse(cell.Value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out oaDate))
                {
                    try
                    {
                        return DateTime.FromOADate(oaDate).Date;
                    }
                    catch (ArgumentException)
                    {
                    }
                }
            }

            return null;
        }

        private static DateTime? GetCellDateWithFallback(IXLWorksheet sheet, int row, IDictionary<string, int> headerMap, int fallbackColumn, params string[] names)
        {
            var date = GetCellDate(sheet, row, headerMap, names);
            if (date.HasValue)
            {
                return date;
            }

            var cell = GetCellByColumn(sheet, row, fallbackColumn);
            if (cell == null || cell.IsEmpty())
            {
                return null;
            }

            DateTime parsed;
            if (DateTime.TryParse(cell.GetFormattedString(), CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed)
                || DateTime.TryParse(cell.GetFormattedString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                || DateTime.TryParse(cell.GetString(), CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed)
                || DateTime.TryParse(cell.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return parsed.Date;
            }

            return null;
        }

        private static IXLCell GetCellByColumn(IXLWorksheet sheet, int row, int column)
        {
            return sheet.Cell(row, Math.Max(1, column));
        }

        private static string BuildImportedProductCode(string productCode, int row)
        {
            var trimmedCode = (productCode ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(trimmedCode))
            {
                return trimmedCode;
            }

            return "IMP-" + DateTime.Now.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture) + "-" + row.ToString("000", CultureInfo.InvariantCulture);
        }

        private static CreateProductRequest CloneCreateProductRequest(CreateProductRequest request)
        {
            return new CreateProductRequest
            {
                InternalCode = request.InternalCode,
                ProductName = request.ProductName,
                ProductCode = request.ProductCode,
                CategoryId = request.CategoryId,
                CurrentQuantity = request.CurrentQuantity,
                PurchasePrice = request.PurchasePrice,
                SalePrice = request.SalePrice,
                MinimumStock = request.MinimumStock,
                UnitId = request.UnitId,
                Notes = request.Notes,
                CreatedAtOverride = request.CreatedAtOverride
            };
        }

        private static Dictionary<string, int> BuildImportCodeCounts(IEnumerable<ImportedProductRow> importedRows)
        {
            return (importedRows ?? Enumerable.Empty<ImportedProductRow>())
                .Select(row => NormalizeProductCode(row == null ? null : row.OriginalProductCode))
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .GroupBy(code => code, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
        }

        private static void PrepareImportedProductRows(
            IEnumerable<ImportedProductRow> importedRows,
            IDictionary<string, int> fileCodeCounts,
            ISet<string> reservedCodes,
            IDictionary<string, int> importCodeSequences)
        {
            foreach (var importedRow in importedRows ?? Enumerable.Empty<ImportedProductRow>())
            {
                if (importedRow == null || importedRow.Request == null)
                {
                    continue;
                }

                var originalCode = NormalizeProductCode(importedRow.OriginalProductCode);
                var needsAdjustedCode = ShouldAdjustImportedCode(originalCode, fileCodeCounts, reservedCodes);

                if (needsAdjustedCode)
                {
                    var replacement = BuildAlternativeImportedProductCode(originalCode, reservedCodes, importCodeSequences);
                    importedRow.Request.ProductCode = replacement;
                    importedRow.Request.Notes = AppendImportCodeAdjustmentNote(importedRow.Request.Notes, originalCode, replacement);
                    importedRow.CodeAdjusted = true;
                    importedRow.FinalProductCode = replacement;
                }
                else
                {
                    importedRow.Request.ProductCode = originalCode;
                    importedRow.FinalProductCode = originalCode;
                    if (!string.IsNullOrWhiteSpace(originalCode))
                    {
                        reservedCodes.Add(originalCode);
                    }
                }
            }
        }

        private bool TryCreateImportedProduct(
            ImportedProductRow importedRow,
            ISet<string> reservedCodes,
            IDictionary<string, int> importCodeSequences)
        {
            var request = CloneCreateProductRequest(importedRow.Request);
            var originalCode = NormalizeProductCode(importedRow.OriginalProductCode);

            for (var attempt = 0; attempt < 12; attempt++)
            {
                try
                {
                    _apiClient.CreateProduct(request);
                    importedRow.Request.ProductCode = request.ProductCode;
                    importedRow.Request.Notes = request.Notes;
                    importedRow.FinalProductCode = request.ProductCode;
                    importedRow.CodeAdjusted = importedRow.CodeAdjusted
                        || !string.Equals(originalCode, NormalizeProductCode(request.ProductCode), StringComparison.OrdinalIgnoreCase);
                    return true;
                }
                catch (Exception ex)
                {
                    if (!IsDuplicateProductConstraint(ex))
                    {
                        throw;
                    }

                    var replacement = BuildAlternativeImportedProductCode(originalCode, reservedCodes, importCodeSequences);
                    request.Notes = AppendImportCodeAdjustmentNote(request.Notes, originalCode, replacement);
                    request.ProductCode = replacement;
                    importedRow.Request.ProductCode = replacement;
                    importedRow.Request.Notes = request.Notes;
                    importedRow.FinalProductCode = replacement;
                    importedRow.CodeAdjusted = true;
                }
            }

            throw new InvalidOperationException("تعذر توليد رمز مادة فريد أثناء استيراد Excel.");
        }

        private static bool IsDuplicateProductConstraint(Exception ex)
        {
            var message = ex == null ? string.Empty : ex.ToString();
            return ContainsAny(
                message,
                "UNIQUE KEY",
                "contrainte UNIQUE",
                "duplicate",
                "dupliqu",
                "clé en double",
                "duplicate key",
                "Cannot insert duplicate key");
        }

        private static bool ShouldAdjustImportedCode(
            string productCode,
            IDictionary<string, int> fileCodeCounts,
            ISet<string> reservedCodes)
        {
            if (string.IsNullOrWhiteSpace(productCode))
            {
                return false;
            }

            int countInFile;
            return reservedCodes.Contains(productCode)
                || (fileCodeCounts != null
                    && fileCodeCounts.TryGetValue(productCode, out countInFile)
                    && countInFile > 1);
        }

        private static string NormalizeProductCode(string productCode)
        {
            return string.IsNullOrWhiteSpace(productCode)
                ? string.Empty
                : productCode.Trim();
        }

        private static string BuildAlternativeImportedProductCode(
            string originalCode,
            ISet<string> reservedCodes,
            IDictionary<string, int> importCodeSequences)
        {
            var baseCode = NormalizeProductCode(originalCode);
            if (string.IsNullOrWhiteSpace(baseCode))
            {
                baseCode = "IMP";
            }

            var sequence = 0;
            importCodeSequences.TryGetValue(baseCode, out sequence);

            while (true)
            {
                sequence++;
                var candidate = baseCode + "-IMP" + sequence.ToString(CultureInfo.InvariantCulture);
                if (reservedCodes == null || !reservedCodes.Contains(candidate))
                {
                    if (reservedCodes != null)
                    {
                        reservedCodes.Add(candidate);
                    }

                    importCodeSequences[baseCode] = sequence;
                    return candidate;
                }
            }
        }

        private static string AppendImportCodeAdjustmentNote(string notes, string originalCode, string replacementCode)
        {
            if (string.IsNullOrWhiteSpace(originalCode) || string.Equals(originalCode, replacementCode, StringComparison.OrdinalIgnoreCase))
            {
                return notes;
            }

            var adjustmentNote = string.Format(
                CultureInfo.CurrentCulture,
                "تم تعديل رمز المادة تلقائيًا أثناء الاستيراد من {0} إلى {1}.",
                originalCode,
                replacementCode);

            if (string.IsNullOrWhiteSpace(notes))
            {
                return adjustmentNote;
            }

            var metadata = ProductExcelLayout.ParseNotes(notes);
            var visibleNotes = metadata.VisibleNotes;
            if (visibleNotes.IndexOf(adjustmentNote, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return notes;
            }

            var combinedNotes = string.IsNullOrWhiteSpace(visibleNotes)
                ? adjustmentNote
                : visibleNotes.Trim() + " | " + adjustmentNote;

            return ProductExcelLayout.BuildNotes(combinedNotes, metadata);
        }

        private static string FormatImportCodeChange(ImportedProductRow importedRow)
        {
            var oldCode = NormalizeProductCode(importedRow == null ? null : importedRow.OriginalProductCode);
            var newCode = NormalizeProductCode(importedRow == null ? null : importedRow.FinalProductCode);

            if (string.IsNullOrWhiteSpace(oldCode))
            {
                oldCode = "(فارغ)";
            }

            if (string.IsNullOrWhiteSpace(newCode))
            {
                newCode = "(غير محدد)";
            }

            return oldCode + " \u2192 " + newCode;
        }

        private int ResolveCategoryId(string categoryName)
        {
            var match = (_categories ?? new List<LookupItemDto>())
                .FirstOrDefault(c => string.Equals(c.Name?.Trim(), (categoryName ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));

            if (match != null)
            {
                return match.Id;
            }

            if ((_categories ?? new List<LookupItemDto>()).Count > 0)
            {
                return _categories[0].Id;
            }

            throw new InvalidOperationException("لا توجد أصناف متاحة لربط المواد المستوردة.");
        }

        private int? ResolveUnitId(string unitName)
        {
            if (string.IsNullOrWhiteSpace(unitName))
            {
                return null;
            }

            var match = (_units ?? new List<LookupItemDto>())
                .FirstOrDefault(u => string.Equals(u.Name?.Trim(), unitName.Trim(), StringComparison.OrdinalIgnoreCase));

            return match != null ? (int?)match.Id : null;
        }

        private static void WriteProductsCsv(string filePath, IEnumerable<ProductDto> products)
        {
            var lines = new List<string>
            {
                string.Join(",", new[]
                {
                    CsvValue("الرقم"),
                    CsvValue("الفئة"),
                    CsvValue("اسم المادة"),
                    CsvValue("رقم RGE/رقم البطاقة"),
                    CsvValue("رقم الجرد"),
                    CsvValue("الكمية"),
                    CsvValue("السعر"),
                    CsvValue("الإجمالي"),
                    CsvValue("المورد"),
                    CsvValue("التاريخ")
                })
            };

            foreach (var product in products ?? Enumerable.Empty<ProductDto>())
            {
                var total = product.CurrentQuantity * product.PurchasePrice;
                lines.Add(string.Join(",", new[]
                {
                    CsvValue(product.ProductId.ToString("0")),
                    CsvValue(product.CategoryName),
                    CsvValue(product.ProductName),
                    CsvValue(product.ProductCode),
                    CsvValue(product.InternalCode),
                    CsvValue(product.CurrentQuantity.ToString("0.##")),
                    CsvValue(product.PurchasePrice.ToString("0.##")),
                    CsvValue(total.ToString("0.##")),
                    CsvValue(string.Empty),
                    CsvValue(product.CreatedAt.ToString("yyyy-MM-dd"))
                }));
            }

            File.WriteAllLines(filePath, lines, new UTF8Encoding(true));
        }

        private static string CsvValue(string value)
        {
            var safe = value ?? string.Empty;
            return "\"" + safe.Replace("\"", "\"\"") + "\"";
        }

        private void ExportMovementsCsv()
        {
            using (var dialog = new SaveFileDialog { Filter = "CSV Files|*.csv", FileName = "movements-report.csv" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                _apiClient.DownloadMovementsCsv(dialog.FileName, new MovementFilterRequest
                {
                    ProductId = (_cmbMovementProduct.SelectedItem as ProductSelectionItem)?.ProductId > 0
                        ? (int?)((_cmbMovementProduct.SelectedItem as ProductSelectionItem).ProductId)
                        : null,
                    DateFrom = _dtFrom.Value.Date,
                    DateTo = _dtTo.Value.Date,
                    MovementType = _cmbMovementType.SelectedIndex <= 0 ? null : _cmbMovementType.SelectedItem.ToString(),
                    Status = _cmbMovementStatus.SelectedIndex <= 0 ? null : _cmbMovementStatus.SelectedItem.ToString()
                });
                Alert("تم تصدير التقرير بنجاح.");
            }
        }

        private void CreateBackup()
        {
            if (!string.Equals(_login.RoleName, AppConstants.RoleAdmin, StringComparison.OrdinalIgnoreCase)) { Alert("هذه العملية متاحة للمدير فقط."); return; }
            var path = _apiClient.CreateBackup(null);
            Alert("تم إنشاء نسخة احتياطية:\n" + path);
        }

        private void RestoreBackup()
        {
            if (!string.Equals(_login.RoleName, AppConstants.RoleAdmin, StringComparison.OrdinalIgnoreCase)) { Alert("هذه العملية متاحة للمدير فقط."); return; }
            using (var dialog = new OpenFileDialog { Filter = "Backup Files|*.bak" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                if (MessageBox.Show("سيتم استرجاع قاعدة البيانات من النسخة المحددة. هل تريد المتابعة؟", "تحذير", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                _apiClient.RestoreBackup(dialog.FileName);
                Alert("تم تنفيذ الاسترجاع.");
            }
        }

        private void CreateBackupWithUx()
        {
            if (!string.Equals(_login.RoleName, AppConstants.RoleAdmin, StringComparison.OrdinalIgnoreCase))
            {
                Alert("هذه العملية متاحة للمدير فقط.");
                return;
            }

            try
            {
                var path = _apiClient.CreateBackup(null);
                ShowInfo("تم إنشاء النسخة الاحتياطية بنجاح.\n\nالمسار:\n" + path, "نسخة احتياطية");
            }
            catch (Exception ex)
            {
                ShowError(FormatBackupErrorMessage(ex), "فشل إنشاء النسخة الاحتياطية");
            }
        }

        private void RestoreBackupWithUx()
        {
            if (!string.Equals(_login.RoleName, AppConstants.RoleAdmin, StringComparison.OrdinalIgnoreCase))
            {
                Alert("هذه العملية متاحة للمدير فقط.");
                return;
            }

            using (var dialog = new OpenFileDialog
            {
                Filter = "Backup Files|*.bak",
                CheckFileExists = true,
                Title = "اختر ملف النسخة الاحتياطية"
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;

                if (!File.Exists(dialog.FileName))
                {
                    ShowError("ملف النسخة الاحتياطية المحدد غير موجود. يرجى اختيار ملف صحيح ثم إعادة المحاولة.", "ملف غير موجود");
                    return;
                }

                var confirmationMessage =
                    "سيتم استرجاع قاعدة البيانات من الملف المحدد، وقد يؤدي ذلك إلى استبدال البيانات الحالية.\n\n" +
                    "ملف النسخة الاحتياطية:\n" + dialog.FileName + "\n\n" +
                    "مهم:\n" +
                    "- تأكد من أن هذا الملف هو النسخة الصحيحة.\n" +
                    "- قد تتطلب عملية الاسترجاع صلاحيات SQL Server أعلى من المستخدم الحالي.\n" +
                    "- إذا كان الخادم يستخدم الحساب stockapp فقد لا تنجح العملية حسب صلاحيات SQL Server.\n\n" +
                    "هل تريد المتابعة؟";

                if (MessageBox.Show(confirmationMessage, "تأكيد استرجاع النسخة الاحتياطية", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    return;
                }

                try
                {
                    _apiClient.RestoreBackup(dialog.FileName);
                    ShowInfo("تم تنفيذ طلب الاسترجاع بنجاح.\nإذا كانت قاعدة البيانات تحتوي على تغييرات كبيرة، يُفضّل إعادة فتح البرنامج للتأكد من تحميل البيانات المحدثة.", "استرجاع النسخة الاحتياطية");
                }
                catch (Exception ex)
                {
                    ShowError(FormatRestoreErrorMessage(ex, dialog.FileName), "فشل استرجاع النسخة الاحتياطية");
                }
            }
        }

        private void TestConnection()
        {
            _lblConnection.Text = _apiClient.Ping() ? "الاتصال بالخادم ناجح." : "فشل الاتصال بالخادم.";
            _lblConnection.ForeColor = _apiClient.Ping() ? Color.DarkGreen : Color.DarkRed;
        }



        private void ConfigureMovementsGrid()
        {
            ConfigureMovementGrid(_gridMovements, true);
        }
        private void ConfigureMovementGrid(DataGridView grid, bool showMovementId)
        {
            if (grid.DataSource == null)
                return;

            grid.AutoGenerateColumns = true;

            // عمود رقم الحركة (فهرس)
            if (!grid.Columns.Contains("MovementIndex"))
            {
                var colIndex = new DataGridViewTextBoxColumn
                {
                    Name = "MovementIndex",
                    HeaderText = "رقم الحركة",
                    DataPropertyName = "MovementId",
                    ReadOnly = true
                };
                grid.Columns.Add(colIndex);
            }

            // الأعمدة المرتبطة بـ StockMovementDto
            ConfigureColumn(grid, "MovementId", "معرّف الحركة", false, "0");
            ConfigureColumn(grid, "ProductId", "رقم المادة", false);
            ConfigureColumn(grid, "ProductName", "اسم المادة", true);

            // نخفي رمز المادة نهائيًا
            if (grid.Columns.Contains("ProductCode"))
            {
                grid.Columns["ProductCode"].Visible = false;
            }

            // نعرض RGE
            if (grid.Columns.Contains("Rge"))
                ConfigureColumn(grid, "Rge", "RGE", true);

            // عمود المورد
            ConfigureColumn(grid, "Supplier", "المورد", true);

            ConfigureColumn(grid, "MovementType", "نوع الحركة", true);
            ConfigureColumn(grid, "Quantity", "الكمية", true, "0.##");
            ConfigureColumn(grid, "DocumentType", "نوع الوثيقة", true);
            ConfigureColumn(grid, "DocumentNumber", "رقم الوثيقة", true);
            ConfigureColumn(grid, "Status", "الحالة", true);
            ConfigureColumn(grid, "MovementDate", "التاريخ", true, "yyyy-MM-dd HH:mm");
            ConfigureColumn(grid, "Username", "المستخدم", false);
            ConfigureColumn(grid, "CreatedBy", "أنشأها", true);
            ConfigureColumn(grid, "ApprovedBy", "صادق عليها", true);
            ConfigureColumn(grid, "ApprovedAt", "تاريخ المصادقة", true, "yyyy-MM-dd HH:mm");
            ConfigureColumn(grid, "RejectionReason", "سبب الرفض", true);
            ConfigureColumn(grid, "Notes", "ملاحظات", true);

            // نضمن أن عمود رقم الحركة هو الأول
            if (grid.Columns.Contains("MovementIndex"))
                grid.Columns["MovementIndex"].DisplayIndex = 0;

            // تأكيد إضافي لإخفاء InternalCode إن وُجد
            if (grid.Columns.Contains("InternalCode"))
                grid.Columns["InternalCode"].Visible = false;

            // أولاً: كل الأعمدة في الوسط
            foreach (DataGridViewColumn col in grid.Columns)
            {
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }

            // ربط تنسيق الخلايا إن كان عندك معالج موجود في الكلاس
            grid.CellFormatting -= MovementGrid_CellFormatting;
            grid.CellFormatting += MovementGrid_CellFormatting;
        }
        private void OnGridMovementsRowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null) return;

            // نكتب رقم الصف (1,2,3,...) في رأس السطر
            string rowNumber = (e.RowIndex + 1).ToString();
            var centerFormat = new StringFormat()
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            Rectangle headerBounds = new Rectangle(
                e.RowBounds.Left,
                e.RowBounds.Top,
                grid.RowHeadersWidth,
                e.RowBounds.Height);

            e.Graphics.DrawString(rowNumber, grid.Font, SystemBrushes.ControlText, headerBounds, centerFormat);
        }


        private void MovementGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null || e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            var column = grid.Columns[e.ColumnIndex];
            if (column == null)
            {
                return;
            }

            // 1) ترقيم الصفوف في عمود MovementIndex
            if (string.Equals(column.Name, "MovementIndex", StringComparison.OrdinalIgnoreCase))
            {
                e.Value = (e.RowIndex + 1).ToString();
                e.FormattingApplied = true;
                return;
            }

            // من هنا فصاعدًا، نحتاج لقيمة الخلية وللكائن المرتبط بالصف
            if (e.Value == null)
            {
                return;
            }

            var movement = grid.Rows[e.RowIndex].DataBoundItem as StockMovementDto;

            // 2) تنسيق نوع الحركة
            if (string.Equals(column.DataPropertyName, "MovementType", StringComparison.OrdinalIgnoreCase))
            {
                e.Value = ToMovementTypeDisplay(e.Value.ToString(), movement == null ? null : movement.Notes);
                e.FormattingApplied = true;
                return;
            }

            // 3) تنسيق حالة الحركة
            if (string.Equals(column.DataPropertyName, "Status", StringComparison.OrdinalIgnoreCase))
            {
                e.Value = ToMovementStatusDisplay(e.Value.ToString());
                e.FormattingApplied = true;
                return;
            }

            // 4) تنسيق التاريخ الميلادي
            if (string.Equals(column.DataPropertyName, "MovementDate", StringComparison.OrdinalIgnoreCase))
            {
                if (e.Value is DateTime dateValue)
                {
                    e.Value = dateValue.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
                    e.FormattingApplied = true;
                }
            }
        }
        private static string ToMovementTypeDisplay(string value, string notes)
        {
            var classifiedType = ExtractMovementClassification(notes);
            if (!string.IsNullOrWhiteSpace(classifiedType))
            {
                return classifiedType;
            }

            if (string.Equals(value, AppConstants.MovementIn, StringComparison.OrdinalIgnoreCase))
            {
                return "استلام";
            }

            if (string.Equals(value, AppConstants.MovementOutFinal, StringComparison.OrdinalIgnoreCase))
            {
                return "إخراج نهائي";
            }

            if (string.Equals(value, AppConstants.MovementOut, StringComparison.OrdinalIgnoreCase))
            {
                return "إخراج إلى المصالح";
            }

            return value ?? string.Empty;
        }

        private static string ExtractMovementClassification(string notes)
        {
            if (string.IsNullOrWhiteSpace(notes))
            {
                return null;
            }

            var lines = notes.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            var line = lines.FirstOrDefault(x => x.StartsWith("تصنيف الحركة:", StringComparison.OrdinalIgnoreCase));
            if (line == null)
            {
                return null;
            }

            var value = line.Substring("تصنيف الحركة:".Length).Trim();
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        private static string ToMovementStatusDisplay(string value)
        {
            if (string.Equals(value, AppConstants.MovementStatusPending, StringComparison.OrdinalIgnoreCase))
            {
                return "في انتظار المصادقة";
            }

            if (string.Equals(value, AppConstants.MovementStatusApproved, StringComparison.OrdinalIgnoreCase))
            {
                return "مصادق عليها";
            }

            if (string.Equals(value, AppConstants.MovementStatusRejected, StringComparison.OrdinalIgnoreCase))
            {
                return "مرفوضة";
            }

            return value ?? string.Empty;
        }

        private void ConfigureUsersGrid()
        {
            ConfigureColumn(_gridUsers, "UserId", "رقم المستخدم", true, "0");
            ConfigureColumn(_gridUsers, "Username", "اسم المستخدم", true);
            ConfigureColumn(_gridUsers, "FullName", "الاسم الكامل", true);
            ConfigureColumn(_gridUsers, "RoleName", "الدور", true);
            ConfigureColumn(_gridUsers, "IsActive", "نشط", true);
            ConfigureColumn(_gridUsers, "CreatedAt", "تاريخ الإنشاء", true, "yyyy-MM-dd HH:mm");
        }

        private static void ConfigureColumn(DataGridView grid, string propertyName,
      string headerText, bool visible, string format = null)
        {
            if (!grid.Columns.Contains(propertyName))
                return;

            var column = grid.Columns[propertyName];
            column.HeaderText = headerText;
            column.Visible = visible;
            column.SortMode = DataGridViewColumnSortMode.Automatic;
            column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

            if (!string.IsNullOrWhiteSpace(format))
                column.DefaultCellStyle.Format = format;
        }
        private static Label CreateMovementInfoLabel()
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                Height = 34,
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.FromArgb(247, 250, 250),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(10, 0, 10, 0)
            };
        }

        private static Control CreateMovementInfoBlock(string title, Label valueLabel)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                Padding = new Padding(0, 0, 0, 8),
                BackColor = Color.White
            };

            var titleLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 18,
                Text = title,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(94, 109, 116),
                Font = new Font("Tahoma", 8.8F, FontStyle.Bold)
            };

            valueLabel.Dock = DockStyle.Fill;
            panel.Controls.Add(valueLabel);
            panel.Controls.Add(titleLabel);
            return panel;
        }

        private static DataGridView CreateGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,

                BorderStyle = BorderStyle.FixedSingle,
                CellBorderStyle = DataGridViewCellBorderStyle.Single,
                ColumnHeadersHeight = 42,
                EnableHeadersVisualStyles = false,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single
            };

            UiFoundation.ApplyGridRtl(grid);

            grid.DataError += (s, e) => e.ThrowException = false;

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(229, 240, 241);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 57, 64);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Tahoma", 9F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(218, 237, 239);
            grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(26, 42, 46);
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 251, 251);

            // افتراضيًا في الوسط
            grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            return grid;
        }
        private static FlowLayoutPanel CreateTopRightFlowPanel(int height, Padding padding)
        {
            return new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = height,
                Padding = padding,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = true,
                RightToLeft = RightToLeft.No
            };
        }

        private static Label CreateFormLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight
            };
        }

        private static Button CreateButton(string text, EventHandler click)
        {
            var button = new Button
            {
                Text = text,
                Width = 140,
                Height = 38,
                Margin = new Padding(6),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(37, 58, 68),
                Font = new Font("Tahoma", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(215, 227, 229);
            button.Click += click;
            return button;
        }

        private static void Alert(string message)
        {
            MessageBox.Show(message, "معلومة", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void ShowInfo(string message, string title)
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void ShowError(string message, string title)
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        internal static Button CreateDialogButton(string text, Color backColor, Color foreColor, DialogResult dialogResult = DialogResult.None)
        {
            var button = new Button
            {
                Text = text,
                Width = 122,
                Height = 40,
                DialogResult = dialogResult,
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = foreColor,
                Font = new Font("Tahoma", 9.2F, FontStyle.Bold),
                Margin = new Padding(6),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private static string FormatBackupErrorMessage(Exception ex)
        {
            var message = ExtractMessage(ex);
            if (ContainsAny(message, "تعذر الاتصال بالخادم", "Unable to connect", "Impossible de se connecter"))
            {
                return "تعذر الاتصال بالخادم أثناء إنشاء النسخة الاحتياطية. يرجى التحقق من تشغيل الخادم والاتصال بالشبكة ثم إعادة المحاولة.";
            }

            if (ContainsAny(message, "صلاحيات", "permission", "permissions", "backup device", "operating system error"))
            {
                return "تعذر إنشاء النسخة الاحتياطية في المسار المحدد. يرجى التحقق من صلاحيات SQL Server وصلاحيات الكتابة على مجلد النسخ الاحتياطية.";
            }

            return string.IsNullOrWhiteSpace(message)
                ? "تعذر إنشاء النسخة الاحتياطية بسبب خطأ غير متوقع."
                : "تعذر إنشاء النسخة الاحتياطية.\n\nالتفاصيل:\n" + message;
        }

        private static string FormatRestoreErrorMessage(Exception ex, string backupPath)
        {
            var message = ExtractMessage(ex);
            if (ContainsAny(message, "صلاحية RESTORE DATABASE", "not authorized to restore", "autorisé à restaurer", "صلاحية استرجاع"))
            {
                return "تعذر استرجاع النسخة الاحتياطية لأن حساب SQL Server الحالي لا يملك صلاحية RESTORE DATABASE.\n\n" +
                       "هذا يعني أن المشكلة ليست بالضرورة في ملف النسخة الاحتياطية نفسه.\n" +
                       "إذا كان الخادم يستخدم الحساب stockapp فقد تحتاج العملية إلى حساب SQL أعلى صلاحية.";
            }

            if (ContainsAny(message, "غير موجود", "cannot open backup device", "impossible d'ouvrir le périphérique"))
            {
                return "تعذر الوصول إلى ملف النسخة الاحتياطية المحدد.\n\n" +
                       "تحقق من وجود الملف ومن أن خدمة SQL Server تستطيع قراءته.\n" +
                       "المسار:\n" + backupPath;
            }

            if (ContainsAny(message, "ليس نسخة احتياطية صالحة", "media family", "incorrectly formed", "headeronly", "backup set"))
            {
                return "الملف المحدد ليس نسخة احتياطية صالحة لقاعدة البيانات أو أن محتواه تالف.\nيرجى اختيار ملف backup صحيح ثم إعادة المحاولة.";
            }

            if (ContainsAny(message, "تعذر الاتصال بالخادم", "Unable to connect", "Impossible de se connecter"))
            {
                return "تعذر الاتصال بالخادم أثناء تنفيذ الاسترجاع. يرجى التحقق من تشغيل الخادم والاتصال بالشبكة ثم إعادة المحاولة.";
            }

            return string.IsNullOrWhiteSpace(message)
                ? "تعذر استرجاع النسخة الاحتياطية بسبب خطأ غير متوقع."
                : "تعذر استرجاع النسخة الاحتياطية.\n\nالتفاصيل:\n" + message;
        }

        private static string ExtractMessage(Exception ex)
        {
            var current = ex;
            while (current != null)
            {
                if (!string.IsNullOrWhiteSpace(current.Message))
                {
                    return current.Message.Trim();
                }

                current = current.InnerException;
            }

            return string.Empty;
        }

        private static bool ContainsAny(string source, params string[] values)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                return false;
            }

            foreach (var value in values)
            {
                if (!string.IsNullOrWhiteSpace(value) && source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        // ------------------------ تحميل التقرير اليومي ------------------------

        private async Task ShowDailyReportAsync(bool isIn)
        {
            var date = DateTime.Today;
            _currentDailyDate = date;
            _currentDailyType = isIn ? "IN" : "OUT";

            var movementType = isIn
                ? AppConstants.MovementIn
                : AppConstants.MovementOutFinal ?? AppConstants.MovementOut;

            try
            {
                var filter = new MovementFilterRequest
                {
                    DateFrom = date.Date,
                    DateTo = date.Date,
                    MovementType = movementType,
                    Status = AppConstants.MovementStatusApproved  // إعادة شرط الحركات المصادَقة فقط
                };
                var movements = await Task.Run(() => _apiClient.GetMovements(filter))
                       ?? new List<StockMovementDto>();

        var rows = new List<DailyReportRow>();
        int index = 1;

        foreach (var m in movements.OrderBy(x => x.MovementDate))
        {
            rows.Add(new DailyReportRow
            {
                No = index++,
                ProvenanceOrBeneficiary = ExtractProvenanceOrBeneficiary(m, isIn),
                Designation = m.ProductName,
                PieceNumber = m.DocumentNumber,
                PieceDate = m.MovementDate.Date,
                Quantity = m.Quantity,
                Notes = m.Notes,
                FicheDivision = m.ProductId.ToString(CultureInfo.InvariantCulture)
            });
        }

        _currentDailyRows = rows;
        BindDailyReportGrid(rows, isIn);
    }
    catch (Exception ex)
    {
        ShowError(
            string.IsNullOrWhiteSpace(ex.Message)
                ? "حدث خطأ أثناء جلب بيانات التقرير اليومي."
                : ex.Message,
            "التقرير اليومي");
    }
}

private static string ExtractProvenanceOrBeneficiary(StockMovementDto movement, bool isIn)
{
    if (string.IsNullOrWhiteSpace(movement.Notes))
        return isIn ? "غير محدد" : "مستفيد غير محدد";

    var lines = movement.Notes
        .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

    string key = isIn ? "SUPPLIER:" : "BENEFICIARY:";
    var line = lines.FirstOrDefault(x =>
        x.TrimStart().StartsWith(key, StringComparison.OrdinalIgnoreCase));

    if (line != null)
    {
        var value = line.Substring(key.Length).Trim();
        if (!string.IsNullOrWhiteSpace(value))
            return value;
    }

    return isIn ? "غير محدد" : "مستفيد غير محدد";
}

private void BindDailyReportGrid(List<DailyReportRow> rows, bool isIn)
{
    _gridDailyReport.DataSource = rows;

    if (_gridDailyReport.Columns.Count == 0)
        return;

    ConfigureColumn(_gridDailyReport, nameof(DailyReportRow.No), "رقم", true, null);
    ConfigureColumn(_gridDailyReport, nameof(DailyReportRow.ProvenanceOrBeneficiary),
        isIn ? "المصدر" : "المستفيد", true, null);
    ConfigureColumn(_gridDailyReport, nameof(DailyReportRow.Designation), "تعيين المادة", true, null);
    ConfigureColumn(_gridDailyReport, nameof(DailyReportRow.PieceNumber), "رقم الوثيقة", true, null);
    ConfigureColumn(_gridDailyReport, nameof(DailyReportRow.PieceDate), "تاريخ الوثيقة", true, "yyyy-MM-dd");
    ConfigureColumn(_gridDailyReport, nameof(DailyReportRow.Quantity), "الكمية", true, "0.##");
    ConfigureColumn(_gridDailyReport, nameof(DailyReportRow.Notes), "ملاحظات", true, null);
    ConfigureColumn(_gridDailyReport, nameof(DailyReportRow.FicheDivision), "بطاقة/قسم", true, null);

    foreach (DataGridViewColumn col in _gridDailyReport.Columns)
    {
        col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

        if (col.DataPropertyName == nameof(DailyReportRow.Quantity))
            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        else
            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
    }
}

// ------------------------ طباعة التقرير اليومي ------------------------

private void PrintDailyReport()
{
    if (_currentDailyRows == null || _currentDailyRows.Count == 0)
    {
        Alert("لا توجد بيانات لطباعة التقرير اليومي الحالي.");
        return;
    }

    using var printDoc = new System.Drawing.Printing.PrintDocument();
    printDoc.DefaultPageSettings.Landscape = false; // A4 عمودي
    printDoc.DocumentName = _currentDailyType == "IN"
        ? "Bulletin Journalier de Réception"
        : "Bulletin Journalier des Sorties";

    int currentRowIndex = 0;

    printDoc.PrintPage += (sender, e) =>
    {
        const int leftMargin = 60;
        const int topMargin = 80;
        int y = topMargin;

        var fontTitle = new Font("Tahoma", 12, FontStyle.Bold);
        var fontHeader = new Font("Tahoma", 9, FontStyle.Bold);
        var fontCell = new Font("Tahoma", 9, FontStyle.Regular);

        string institution = _txtInstitutionName?.Text ?? string.Empty;
        e.Graphics.DrawString(institution, fontTitle, Brushes.Black, leftMargin, y);
        y += 30;

        string title = _currentDailyType == "IN"
            ? "البيان اليومي لاستقبال المواد"
            : "البيان اليومي لخروج المواد";
        e.Graphics.DrawString(title, fontTitle, Brushes.Black, leftMargin, y);
        y += 25;

        string period = $"اليوم: {_currentDailyDate:yyyy-MM-dd}";
        e.Graphics.DrawString(period, fontCell, Brushes.Black, leftMargin, y);
        y += 30;

        int x = leftMargin;
        int rowHeight = 24;

        void DrawHeader(string text, int width)
        {
            e.Graphics.DrawRectangle(Pens.Black, x, y, width, rowHeight);
            e.Graphics.DrawString(text, fontHeader, Brushes.Black,
                new RectangleF(x, y, width, rowHeight),
                new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                });
            x += width;
        }

        DrawHeader("رقم", 40);
        DrawHeader(_currentDailyType == "IN" ? "المصدر" : "المستفيد", 120);
        DrawHeader("تعيين المادة", 180);
        DrawHeader("رقم الوثيقة", 90);
        DrawHeader("تاريخ الوثيقة", 90);
        DrawHeader("الكمية", 70);
        DrawHeader("ملاحظات", 120);
        DrawHeader("بطاقة/قسم", 80);

        y += rowHeight;
        x = leftMargin;

        while (currentRowIndex < _currentDailyRows.Count)
        {
            if (y + rowHeight > e.MarginBounds.Bottom - 120)
            {
                e.HasMorePages = true;
                return;
            }

            var row = _currentDailyRows[currentRowIndex++];

            void DrawCell(string text, int width, StringAlignment align = StringAlignment.Center)
            {
                e.Graphics.DrawRectangle(Pens.Black, x, y, width, rowHeight);
                e.Graphics.DrawString(text, fontCell, Brushes.Black,
                    new RectangleF(x, y, width, rowHeight),
                    new StringFormat
                    {
                        Alignment = align,
                        LineAlignment = StringAlignment.Center
                    });
                x += width;
            }

            DrawCell(row.No.ToString(CultureInfo.InvariantCulture), 40);
            DrawCell(row.ProvenanceOrBeneficiary, 120, StringAlignment.Near);
            DrawCell(row.Designation, 180, StringAlignment.Near);
            DrawCell(row.PieceNumber, 90, StringAlignment.Center);
            DrawCell(row.PieceDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), 90, StringAlignment.Center);
            DrawCell(row.Quantity.ToString("0.##"), 70, StringAlignment.Far);
            DrawCell(row.Notes, 120, StringAlignment.Near);
            DrawCell(row.FicheDivision, 80, StringAlignment.Center);

            y += rowHeight;
            x = leftMargin;
        }

        y = e.MarginBounds.Bottom - 90;
        var signFont = new Font("Tahoma", 9, FontStyle.Bold);

        e.Graphics.DrawString("مسؤول المخزن", signFont, Brushes.Black, leftMargin, y);
        e.Graphics.DrawString("محاسب المواد", signFont, Brushes.Black, leftMargin + 180, y);
        e.Graphics.DrawString("المدير المالي (DAF)", signFont, Brushes.Black, leftMargin + 360, y);
        e.Graphics.DrawString("المدير", signFont, Brushes.Black, leftMargin + 540, y);

        e.HasMorePages = false;
        currentRowIndex = 0;
    };

    using var dlg = new PrintPreviewDialog
    {
        Document = printDoc,
        Width = 1000,
        Height = 800
    };

    dlg.ShowDialog();
}
		

    }
	
	
	

    internal sealed class MovementDialog : Form
    {
        private sealed class DialogProductItem
        {
            public int ProductId { get; set; }
            public string DisplayText { get; set; }
            public ProductDto Product { get; set; }

            public override string ToString()
            {
                return DisplayText;
            }
        }

        private sealed class DialogValueItem
        {
            public string Text { get; set; }
            public string Value { get; set; }

            public override string ToString()
            {
                return Text;
            }
        }

        public StockMovementRequest Request { get; private set; }

        public MovementDialog(IEnumerable<ProductDto> products, string movementType)
        {
            Text = "حركات المخزون";
            Width = 760;
            Height = 820;
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = new Font("Tahoma", 9F);
            BackColor = Color.FromArgb(243, 249, 248);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var productItems = (products ?? Enumerable.Empty<ProductDto>())
                .OrderBy(p => p.ProductName ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
                .Select(p => new DialogProductItem
                {
                    ProductId = p.ProductId,
                    Product = p,
                    DisplayText = string.Format(
                        CultureInfo.CurrentCulture,
                        "{0} ({1})",
                        p.ProductName,
                        string.IsNullOrWhiteSpace(ProductExcelLayout.GetInternalCodeDisplay(p))
                            ? ProductExcelLayout.GetProductCodeDisplay(p)
                            : ProductExcelLayout.GetInternalCodeDisplay(p))
                })
                .ToList();

            var cmbProduct = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            cmbProduct.Items.AddRange(productItems.Cast<object>().ToArray());
            if (cmbProduct.Items.Count > 0) cmbProduct.SelectedIndex = 0;

            var cmbType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            cmbType.Items.Add(new DialogValueItem { Text = "استلام", Value = AppConstants.MovementIn });
            cmbType.Items.Add(new DialogValueItem { Text = "إخراج إلى المصالح", Value = AppConstants.MovementOut });
            cmbType.Items.Add(new DialogValueItem { Text = "إخراج نهائي", Value = AppConstants.MovementOutFinal });
            cmbType.Items.Add(new DialogValueItem { Text = "تخصيص", Value = AppConstants.MovementOut });
            cmbType.Items.Add(new DialogValueItem { Text = "إرجاع إلى المخزن", Value = AppConstants.MovementIn });
            if (string.Equals(movementType, AppConstants.MovementOutFinal, StringComparison.OrdinalIgnoreCase)) cmbType.SelectedIndex = 2;
            else if (string.Equals(movementType, AppConstants.MovementOut, StringComparison.OrdinalIgnoreCase)) cmbType.SelectedIndex = 1;
            else cmbType.SelectedIndex = 0;

            var txtQuantity = new TextBox { Text = "1", TextAlign = HorizontalAlignment.Right };
            var dtMovementDate = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Value = DateTime.Now };
            var dtDocumentDate = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Value = DateTime.Now };
            var cmbDocumentType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            var cmbReason = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            var txtDocumentNumber = new TextBox { TextAlign = HorizontalAlignment.Right };
            var txtBeneficiary = new TextBox { TextAlign = HorizontalAlignment.Right };
            var txtReceiver = new TextBox { TextAlign = HorizontalAlignment.Right };
            var txtSupplier = new TextBox { TextAlign = HorizontalAlignment.Right };   // ← حقل المورد الجديد
            var txtNotes = new TextBox { Multiline = true, Height = 90, TextAlign = HorizontalAlignment.Right };
            var lblName = CreateInfoLabel();
            var lblCategory = CreateInfoLabel();
            var lblQuantity = CreateInfoLabel();
            var lblInternalCode = CreateInfoLabel();

            Action refreshProductInfo = () =>
            {
                var selected = cmbProduct.SelectedItem as DialogProductItem;
                var product = selected == null ? null : selected.Product;
                lblName.Text = product == null ? string.Empty : product.ProductName;
                lblCategory.Text = product == null ? string.Empty : ProductExcelLayout.GetCategoryDisplay(product);
                lblQuantity.Text = product == null ? string.Empty : product.CurrentQuantity.ToString("0.##", CultureInfo.CurrentCulture);
                lblInternalCode.Text = product == null ? string.Empty : ProductExcelLayout.GetInternalCodeDisplay(product);
            };

            Action refreshDocumentTypes = () =>
            {
                var options = new List<DialogValueItem>
                {
                    new DialogValueItem { Text = "— اختر —", Value = null },
                    new DialogValueItem { Text = "وصل استلام", Value = "وصل استلام" },
                    new DialogValueItem { Text = "وصل خروج", Value = "وصل خروج" },
                    new DialogValueItem { Text = "فاتورة", Value = "فاتورة" },
                    new DialogValueItem { Text = "محضر تحويل", Value = "محضر تحويل" },
                    new DialogValueItem { Text = "محضر تنازل", Value = "محضر تنازل" },
                    new DialogValueItem { Text = "محضر تلف", Value = "محضر تلف" },
                    new DialogValueItem { Text = "محضر ضياع أو كسر", Value = "محضر ضياع أو كسر" }
                };

                var previous = (cmbDocumentType.SelectedItem as DialogValueItem)?.Value;
                cmbDocumentType.Items.Clear();
                cmbDocumentType.Items.AddRange(options.Cast<object>().ToArray());
                var matched = options.FirstOrDefault(x => string.Equals(x.Value, previous, StringComparison.OrdinalIgnoreCase));
                if (matched != null) cmbDocumentType.SelectedItem = matched;
                else cmbDocumentType.SelectedIndex = 0;
            };

            cmbReason.Items.AddRange(new object[]
            {
                "شراء",
                "بيع",
                "مرتجع",
                "تلف",
                "تحويل",
                "هبة",
                "جرد",
                "أسباب أخرى"
            });
            cmbReason.SelectedIndex = 0;

            cmbProduct.SelectedIndexChanged += (s, e) => refreshProductInfo();
            cmbType.SelectedIndexChanged += (s, e) => refreshDocumentTypes();
            refreshProductInfo();
            refreshDocumentTypes();

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 2, RightToLeft = RightToLeft.No, BackColor = Color.White };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            Controls.Add(layout);

            var header = new Label
            {
                Text = "إضافة حركة جديدة",
                Dock = DockStyle.Fill,
                Height = 28,
                Font = new Font("Tahoma", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(24, 68, 72),
                TextAlign = ContentAlignment.MiddleRight
            };
            layout.SetColumnSpan(header, 2);
            layout.Controls.Add(header, 0, layout.RowCount++);

            AddMovementField(layout, "اختيار المادة", cmbProduct);
            AddMovementField(layout, "اسم المادة", lblName);
            AddMovementField(layout, "الفئة", lblCategory);
            AddMovementField(layout, "الكمية الحالية", lblQuantity);
            AddMovementField(layout, "رقم الجرد", lblInternalCode);
            AddMovementField(layout, "نوع الحركة", cmbType);
            AddMovementField(layout, "الكمية", txtQuantity);
            AddMovementField(layout, "السبب", cmbReason);
            AddMovementField(layout, "المستلم", txtReceiver);
            AddMovementField(layout, "المصلحة المستفيدة (للإخراج)", txtBeneficiary);
            AddMovementField(layout, "المورد", txtSupplier);              // ← السطر الجديد
            AddMovementField(layout, "نوع الوثيقة", cmbDocumentType);
            AddMovementField(layout, "تاريخ الوثيقة", dtDocumentDate);
            AddMovementField(layout, "رقم الوثيقة / المرجع", txtDocumentNumber);
            AddMovementField(layout, "تاريخ العملية", dtMovementDate);
            AddMovementField(layout, "الملاحظات / السبب", txtNotes);
            var btnSave = new Button { Text = "إضافة حركة", Dock = DockStyle.Fill };
            btnSave.Width = 130;
            btnSave.Height = 40;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.BackColor = Color.FromArgb(25, 168, 160);
            btnSave.ForeColor = Color.White;
            btnSave.Font = new Font("Tahoma", 9.2F, FontStyle.Bold);
            btnSave.FlatAppearance.BorderSize = 0;
            var btnCancel = MainForm.CreateDialogButton("إلغاء", Color.White, Color.FromArgb(46, 65, 75), DialogResult.Cancel);
            btnSave.Click += (s, e) =>
            {
                var selectedProduct = cmbProduct.SelectedItem as DialogProductItem;
                decimal quantity;
                if (selectedProduct == null || selectedProduct.Product == null)
                {
                    MessageBox.Show("يرجى اختيار مادة من القائمة.");
                    return;
                }

                if (!decimal.TryParse(txtQuantity.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out quantity)
                    && !decimal.TryParse(txtQuantity.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out quantity))
                {
                    MessageBox.Show("يرجى إدخال كمية صحيحة.");
                    return;
                }

                if (quantity <= 0)
                {
                    MessageBox.Show("يجب أن تكون الكمية أكبر من صفر.");
                    return;
                }

                var notesParts = new List<string>();
                var selectedType = cmbType.SelectedItem as DialogValueItem;
                if (selectedType != null && !string.IsNullOrWhiteSpace(selectedType.Text))
                {
                    notesParts.Add("تصنيف الحركة: " + selectedType.Text);
                }

                if (cmbReason.SelectedItem != null && !string.IsNullOrWhiteSpace(cmbReason.SelectedItem.ToString()))
                {
                    notesParts.Add("السبب: " + cmbReason.SelectedItem);
                }

                if (!string.IsNullOrWhiteSpace(txtReceiver.Text))
                {
                    notesParts.Add("المستلم: " + txtReceiver.Text.Trim());
                }

                if (!string.IsNullOrWhiteSpace(txtBeneficiary.Text))
                {
                    notesParts.Add("المصلحة المستفيدة: " + txtBeneficiary.Text.Trim());
                }

                if (dtDocumentDate != null)
                {
                    notesParts.Add("تاريخ الوثيقة: " + dtDocumentDate.Value.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));
                }

                if (!string.IsNullOrWhiteSpace(txtNotes.Text))
                {
                    notesParts.Add(txtNotes.Text.Trim());
                }

                Request = new StockMovementRequest
                {
                    ProductId = selectedProduct.ProductId,
                    MovementType = selectedType == null ? AppConstants.MovementIn : selectedType.Value,
                    Quantity = quantity,
                    MovementDate = dtMovementDate.Value,
                    DocumentType = (cmbDocumentType.SelectedItem as DialogValueItem)?.Value,
                    DocumentNumber = txtDocumentNumber.Text.Trim(),
                    Supplier = string.IsNullOrWhiteSpace(txtSupplier.Text)
           ? null
           : txtSupplier.Text.Trim(),   // تعبئة المورد في الطلب
                    Notes = string.Join(Environment.NewLine, notesParts.Where(p => !string.IsNullOrWhiteSpace(p)))
                };
                DialogResult = DialogResult.OK;
            };

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, RightToLeft = RightToLeft.No };
            actions.Controls.Add(btnSave);
            actions.Controls.Add(btnCancel);
            layout.SetColumnSpan(actions, 2);
            layout.Controls.Add(actions, 0, layout.RowCount++);
            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        private static Label CreateInfoLabel()
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                Height = 34,
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.FromArgb(246, 250, 250),
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private static void AddMovementField(TableLayoutPanel layout, string label, Control control)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(new Label { Text = label, AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 8, 0, 0) }, 1, layout.RowCount);
            control.Dock = DockStyle.Fill;
            layout.Controls.Add(control, 0, layout.RowCount++);
        }
    }

    internal sealed class ProductDialog : Form
    {
        public CreateProductRequest Request { get; private set; }

        public ProductDialog(List<LookupItemDto> categories, List<LookupItemDto> units, ProductDto product)
        {
            Text = product == null ? "إضافة مادة" : "تعديل مادة";
            Width = 560;
            Height = 560;
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = new Font("Tahoma", 9F);
            BackColor = Color.FromArgb(243, 249, 248);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var metadata = ProductExcelLayout.ParseNotes(product == null ? null : product.Notes);
            var txtName = new TextBox { Text = product == null ? string.Empty : product.ProductName, TextAlign = HorizontalAlignment.Right };
            var txtCode = new TextBox { Text = metadata.ProductCodeDisplay ?? (product == null ? string.Empty : product.ProductCode), TextAlign = HorizontalAlignment.Right };
            var txtInternalCode = new TextBox { Text = metadata.InternalCodeDisplay ?? (product == null ? string.Empty : product.InternalCode), TextAlign = HorizontalAlignment.Right };
            var cmbCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            foreach (var c in categories) cmbCategory.Items.Add(new ComboBoxItem(c.Id, c.Name));
            if (cmbCategory.Items.Count > 0) cmbCategory.SelectedIndex = Math.Max(0, categories.FindIndex(c => product != null && c.Id == product.CategoryId));
            var txtQty = new TextBox { Text = metadata.QuantityDisplay ?? (product == null ? "0" : product.CurrentQuantity.ToString("0.##")), TextAlign = HorizontalAlignment.Right };
            var txtPurchase = new TextBox { Text = metadata.PriceDisplay ?? (product == null ? "0" : product.PurchasePrice.ToString("0.##")), TextAlign = HorizontalAlignment.Right };
            var txtSupplier = new TextBox { Text = metadata.SupplierName ?? string.Empty, TextAlign = HorizontalAlignment.Right };
            var txtDate = new TextBox
            {
                Text = metadata.DateDisplay ?? (product == null || product.CreatedAt == DateTime.MinValue ? string.Empty : product.CreatedAt.ToString("M/d/yyyy", CultureInfo.InvariantCulture)),
                TextAlign = HorizontalAlignment.Right
            };
            var cmbStockClass = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            cmbStockClass.Items.AddRange(new object[] { "تلقائي", "مخزون حي", "مخزون نائم", "مخزون ميت" });
            var selectedStockClass = ProductExcelLayout.NormalizeStockClassification(metadata.StockClassificationOverride);
            var selectedStockIndex = 0;
            if (string.Equals(selectedStockClass, "Alive", StringComparison.OrdinalIgnoreCase)) selectedStockIndex = 1;
            else if (string.Equals(selectedStockClass, "Dormant", StringComparison.OrdinalIgnoreCase)) selectedStockIndex = 2;
            else if (string.Equals(selectedStockClass, "Dead", StringComparison.OrdinalIgnoreCase)) selectedStockIndex = 3;
            cmbStockClass.SelectedIndex = selectedStockIndex;
            var txtNotes = new TextBox
            {
                Text = product == null ? string.Empty : metadata.VisibleNotes,
                Multiline = true,
                Height = 70,
                TextAlign = HorizontalAlignment.Right
            };

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 2, RightToLeft = RightToLeft.No, BackColor = Color.White };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            Controls.Add(layout);
            AddField(layout, "اسم المادة", txtName);
            AddField(layout, "رقم RGE/رقم البطاقة", txtCode);
            AddField(layout, "رقم الجرد", txtInternalCode);
            AddField(layout, "الفئة", cmbCategory);
            AddField(layout, "الكمية", txtQty);
            AddField(layout, "السعر (دج)", txtPurchase);
            AddField(layout, "المورد", txtSupplier);
            AddField(layout, "التاريخ", txtDate);
            AddField(layout, "حالة المخزون", cmbStockClass);
            AddField(layout, "ملاحظات", txtNotes);

            var btnSave = new Button { Text = "حفظ", Dock = DockStyle.Fill };
            btnSave.Width = 122;
            btnSave.Height = 40;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.BackColor = Color.FromArgb(25, 168, 160);
            btnSave.ForeColor = Color.White;
            btnSave.Font = new Font("Tahoma", 9.2F, FontStyle.Bold);
            btnSave.FlatAppearance.BorderSize = 0;
            var btnCancel = MainForm.CreateDialogButton("إلغاء", Color.White, Color.FromArgb(46, 65, 75), DialogResult.Cancel);
            btnSave.Click += (s, e) =>
            {
                decimal qty, purchase;
                if (!decimal.TryParse(txtQty.Text, out qty) || !decimal.TryParse(txtPurchase.Text, out purchase))
                {
                    MessageBox.Show("يرجى إدخال أرقام صحيحة.");
                    return;
                }

                var selectedCategory = cmbCategory.SelectedItem as ComboBoxItem;
                DateTime parsedDate;
                DateTime? createdAtOverride = null;
                if (!string.IsNullOrWhiteSpace(txtDate.Text))
                {
                    if (DateTime.TryParse(txtDate.Text.Trim(), CultureInfo.CurrentCulture, DateTimeStyles.None, out parsedDate)
                        || DateTime.TryParse(txtDate.Text.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDate))
                    {
                        createdAtOverride = parsedDate.Date;
                    }
                    else
                    {
                        MessageBox.Show("يرجى إدخال تاريخ صحيح.");
                        return;
                    }
                }

                var quantityText = txtQty.Text.Trim();
                var priceText = txtPurchase.Text.Trim();
                var totalText = (qty * purchase).ToString("0.##", CultureInfo.InvariantCulture);
                var selectedStockText = cmbStockClass.SelectedItem == null ? null : cmbStockClass.SelectedItem.ToString();
                Request = new CreateProductRequest
                {
                    InternalCode = txtInternalCode.Text.Trim(),
                    ProductName = txtName.Text.Trim(),
                    ProductCode = txtCode.Text.Trim(),
                    CategoryId = selectedCategory == null ? 0 : selectedCategory.Id,
                    CurrentQuantity = qty,
                    PurchasePrice = purchase,
                    SalePrice = product == null ? 0m : product.SalePrice,
                    MinimumStock = product == null ? 0m : product.MinimumStock,
                    UnitId = product == null ? (int?)null : product.UnitId,
                    Notes = ProductExcelLayout.BuildNotes(
                        txtNotes.Text.Trim(),
                        new ProductExcelMetadata
                        {
                            SupplierName = txtSupplier.Text.Trim(),
                            CategoryDisplay = selectedCategory == null ? string.Empty : selectedCategory.Name,
                            ProductCodeDisplay = txtCode.Text.Trim(),
                            InternalCodeDisplay = txtInternalCode.Text.Trim(),
                            PriceDisplay = priceText,
                            QuantityDisplay = quantityText,
                            TotalDisplay = totalText,
                            DateDisplay = txtDate.Text.Trim(),
                            StockClassificationOverride = ProductExcelLayout.NormalizeStockClassification(selectedStockText)
                        }),
                    CreatedAtOverride = createdAtOverride
                };
                DialogResult = DialogResult.OK;
            };
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, RightToLeft = RightToLeft.No };
            actions.Controls.Add(btnSave);
            actions.Controls.Add(btnCancel);
            layout.SetColumnSpan(actions, 2);
            layout.Controls.Add(actions, 0, layout.RowCount++);
            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        internal static void AddField(TableLayoutPanel layout, string label, Control control)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(new Label { Text = label, AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 8, 0, 0) }, 1, layout.RowCount);
            control.Dock = DockStyle.Fill;
            layout.Controls.Add(control, 0, layout.RowCount++);
        }
    }

    internal sealed class UserDialog : Form
    {
        public CreateUserRequest Request { get; private set; }

        public UserDialog()
        {
            Text = "إضافة مستخدم";
            Width = 500;
            Height = 360;
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = new Font("Tahoma", 9F);
            BackColor = Color.FromArgb(243, 249, 248);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var txtUsername = new TextBox { TextAlign = HorizontalAlignment.Right };
            var txtFullName = new TextBox { TextAlign = HorizontalAlignment.Right };
            var txtPassword = new TextBox { UseSystemPasswordChar = true, TextAlign = HorizontalAlignment.Right };
            var cmbRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
            cmbRole.Items.Add(AppConstants.RoleAdmin);
            cmbRole.Items.Add(AppConstants.RoleUser);
            cmbRole.SelectedIndex = 1;
            var chkActive = new CheckBox { Checked = true, Text = "نشط" };

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 2, RightToLeft = RightToLeft.No, BackColor = Color.White };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            Controls.Add(layout);
            ProductDialog.AddField(layout, "اسم المستخدم", txtUsername);
            ProductDialog.AddField(layout, "الاسم الكامل", txtFullName);
            ProductDialog.AddField(layout, "كلمة المرور", txtPassword);
            ProductDialog.AddField(layout, "الدور", cmbRole);
            ProductDialog.AddField(layout, "الحالة", chkActive);
            var btnSave = new Button { Text = "حفظ", Dock = DockStyle.Fill };
            btnSave.Width = 122;
            btnSave.Height = 40;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.BackColor = Color.FromArgb(25, 168, 160);
            btnSave.ForeColor = Color.White;
            btnSave.Font = new Font("Tahoma", 9.2F, FontStyle.Bold);
            btnSave.FlatAppearance.BorderSize = 0;
            var btnCancel = MainForm.CreateDialogButton("?????", Color.White, Color.FromArgb(46, 65, 75), DialogResult.Cancel);
            btnSave.Click += (s, e) =>
            {
                Request = new CreateUserRequest
                {
                    Username = txtUsername.Text.Trim(),
                    FullName = txtFullName.Text.Trim(),
                    Password = txtPassword.Text,
                    RoleName = cmbRole.SelectedItem.ToString(),
                    IsActive = chkActive.Checked
                };
                DialogResult = DialogResult.OK;
            };
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, RightToLeft = RightToLeft.No };
            actions.Controls.Add(btnSave);
            actions.Controls.Add(btnCancel);
            layout.SetColumnSpan(actions, 2);
            layout.Controls.Add(actions, 0, layout.RowCount++);
            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }
    }

    internal sealed class PromptDialog : Form
    {
        private readonly TextBox _textBox;

        private PromptDialog(string label, string title, string defaultValue)
        {
            Text = title;
            Width = 420;
            Height = 220;
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = new Font("Tahoma", 9F);
            BackColor = Color.FromArgb(243, 249, 248);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 1, RowCount = 3, RightToLeft = RightToLeft.No, BackColor = Color.White };
            Controls.Add(layout);
            layout.Controls.Add(new Label { Text = label, AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight });
            _textBox = new TextBox { Dock = DockStyle.Top, Text = defaultValue, TextAlign = HorizontalAlignment.Right };
            layout.Controls.Add(_textBox);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, RightToLeft = RightToLeft.No };
            var ok = new Button { Text = "موافق", DialogResult = DialogResult.OK, Width = 100 };
            var cancel = new Button { Text = "إلغاء", DialogResult = DialogResult.Cancel, Width = 100 };
            ok.Width = 122;
            ok.Height = 40;
            ok.FlatStyle = FlatStyle.Flat;
            ok.BackColor = Color.FromArgb(25, 168, 160);
            ok.ForeColor = Color.White;
            ok.Font = new Font("Tahoma", 9.2F, FontStyle.Bold);
            ok.FlatAppearance.BorderSize = 0;
            cancel.Width = 122;
            cancel.Height = 40;
            cancel.FlatStyle = FlatStyle.Flat;
            cancel.BackColor = Color.White;
            cancel.ForeColor = Color.FromArgb(46, 65, 75);
            cancel.Font = new Font("Tahoma", 9.2F, FontStyle.Bold);
            cancel.FlatAppearance.BorderColor = Color.FromArgb(215, 227, 229);
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        public static string ShowPrompt(string label, string title, string defaultValue)
        {
            using (var dialog = new PromptDialog(label, title, defaultValue))
            {
                return dialog.ShowDialog() == DialogResult.OK ? dialog._textBox.Text : defaultValue;
            }
        }
    }
}








