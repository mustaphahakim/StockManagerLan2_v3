using System.Drawing;
using System.Windows.Forms;

namespace StockManager.Client.WinForms
{
    partial class ProductsControl
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel layoutRoot;
        private Panel pnlToolbar;
        private TableLayoutPanel layoutFilters;
        private Label lblSearchName;
        private TextBox txtSearchName;
        private Label lblSearchCode;
        private TextBox txtSearchCode;
        private Label lblCategory;
        private ComboBox cmbCategoryFilter;
        private Label lblStockClass;
        private ComboBox cmbStockClassFilter;
        private CheckBox chkLowStockOnly;
        private FlowLayoutPanel pnlActions;
        private Button btnSearch;
        private Button btnReset;
        private Button btnAdd;
        private Button btnEdit;
        private Button btnDelete;
        private Button btnDeleteAll;
        private Button btnImport;
        private Button btnExport;
        private Button btnStockIn;
        private Button btnStockOut;
        private Panel pnlGridHost;
        private DataGridView gridProducts;
        private Panel pnlState;
        private Label lblState;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.layoutRoot = new TableLayoutPanel();
            this.pnlToolbar = new Panel();
            this.layoutFilters = new TableLayoutPanel();
            this.lblSearchName = new Label();
            this.txtSearchName = new TextBox();
            this.lblSearchCode = new Label();
            this.txtSearchCode = new TextBox();
            this.lblCategory = new Label();
            this.cmbCategoryFilter = new ComboBox();
            this.lblStockClass = new Label();
            this.cmbStockClassFilter = new ComboBox();
            this.chkLowStockOnly = new CheckBox();
            this.pnlActions = new FlowLayoutPanel();
            this.btnSearch = new Button();
            this.btnReset = new Button();
            this.btnAdd = new Button();
            this.btnEdit = new Button();
            this.btnDelete = new Button();
            this.btnDeleteAll = new Button();
            this.btnImport = new Button();
            this.btnExport = new Button();
            this.btnStockIn = new Button();
            this.btnStockOut = new Button();
            this.pnlGridHost = new Panel();
            this.gridProducts = new DataGridView();
            this.pnlState = new Panel();
            this.lblState = new Label();
            this.layoutRoot.SuspendLayout();
            this.pnlToolbar.SuspendLayout();
            this.layoutFilters.SuspendLayout();
            this.pnlActions.SuspendLayout();
            this.pnlGridHost.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.gridProducts)).BeginInit();
            this.pnlState.SuspendLayout();
            this.SuspendLayout();
            // 
            // layoutRoot
            // 
            this.layoutRoot.ColumnCount = 1;
            this.layoutRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.layoutRoot.Controls.Add(this.pnlToolbar, 0, 0);
            this.layoutRoot.Controls.Add(this.pnlGridHost, 0, 1);
            this.layoutRoot.Dock = DockStyle.Fill;
            this.layoutRoot.RowCount = 2;
            this.layoutRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 164F));
            this.layoutRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.layoutRoot.Padding = new Padding(10);
            this.layoutRoot.BackColor = Color.FromArgb(243, 249, 248);
            // 
            // pnlToolbar
            // 
            this.pnlToolbar.BackColor = Color.White;
            this.pnlToolbar.Controls.Add(this.pnlActions);
            this.pnlToolbar.Controls.Add(this.layoutFilters);
            this.pnlToolbar.Dock = DockStyle.Fill;
            this.pnlToolbar.Padding = new Padding(16, 14, 16, 10);
            // 
            // layoutFilters
            // 
            this.layoutFilters.ColumnCount = 9;
            this.layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            this.layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            this.layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            this.layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            this.layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            this.layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            this.layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            this.layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            this.layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
            this.layoutFilters.Controls.Add(this.lblSearchName, 0, 0);
            this.layoutFilters.Controls.Add(this.txtSearchName, 1, 0);
            this.layoutFilters.Controls.Add(this.lblSearchCode, 2, 0);
            this.layoutFilters.Controls.Add(this.txtSearchCode, 3, 0);
            this.layoutFilters.Controls.Add(this.lblCategory, 4, 0);
            this.layoutFilters.Controls.Add(this.cmbCategoryFilter, 5, 0);
            this.layoutFilters.Controls.Add(this.lblStockClass, 6, 0);
            this.layoutFilters.Controls.Add(this.cmbStockClassFilter, 7, 0);
            this.layoutFilters.Controls.Add(this.chkLowStockOnly, 8, 0);
            this.layoutFilters.Dock = DockStyle.Top;
            this.layoutFilters.Height = 42;
            this.layoutFilters.RightToLeft = RightToLeft.Yes;
            this.layoutFilters.RowCount = 1;
            this.layoutFilters.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            // 
            // lblSearchName
            // 
            this.lblSearchName.Dock = DockStyle.Fill;
            this.lblSearchName.Font = new Font("Tahoma", 9F, FontStyle.Bold);
            this.lblSearchName.ForeColor = Color.FromArgb(32, 58, 64);
            this.lblSearchName.Text = "اسم المادة";
            this.lblSearchName.TextAlign = ContentAlignment.MiddleRight;
            // 
            // txtSearchName
            // 
            this.txtSearchName.Dock = DockStyle.Fill;
            this.txtSearchName.Font = new Font("Tahoma", 9F);
            this.txtSearchName.Margin = new Padding(3, 6, 10, 6);
            this.txtSearchName.TextAlign = HorizontalAlignment.Right;
            // 
            // lblSearchCode
            // 
            this.lblSearchCode.Dock = DockStyle.Fill;
            this.lblSearchCode.Font = new Font("Tahoma", 9F, FontStyle.Bold);
            this.lblSearchCode.ForeColor = Color.FromArgb(32, 58, 64);
            this.lblSearchCode.Text = "رمز المادة";
            this.lblSearchCode.TextAlign = ContentAlignment.MiddleRight;
            // 
            // txtSearchCode
            // 
            this.txtSearchCode.Dock = DockStyle.Fill;
            this.txtSearchCode.Font = new Font("Tahoma", 9F);
            this.txtSearchCode.Margin = new Padding(3, 6, 10, 6);
            this.txtSearchCode.TextAlign = HorizontalAlignment.Right;
            // 
            // lblCategory
            // 
            this.lblCategory.Dock = DockStyle.Fill;
            this.lblCategory.Font = new Font("Tahoma", 9F, FontStyle.Bold);
            this.lblCategory.ForeColor = Color.FromArgb(32, 58, 64);
            this.lblCategory.Text = "الصنف";
            this.lblCategory.TextAlign = ContentAlignment.MiddleRight;
            // 
            // cmbCategoryFilter
            // 
            this.cmbCategoryFilter.Dock = DockStyle.Fill;
            this.cmbCategoryFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbCategoryFilter.Font = new Font("Tahoma", 9F);
            this.cmbCategoryFilter.Margin = new Padding(3, 6, 10, 6);
            this.cmbCategoryFilter.RightToLeft = RightToLeft.Yes;
            // 
            // lblStockClass
            // 
            this.lblStockClass.Dock = DockStyle.Fill;
            this.lblStockClass.Font = new Font("Tahoma", 9F, FontStyle.Bold);
            this.lblStockClass.ForeColor = Color.FromArgb(32, 58, 64);
            this.lblStockClass.Text = "حالة المخزون";
            this.lblStockClass.TextAlign = ContentAlignment.MiddleRight;
            // 
            // cmbStockClassFilter
            // 
            this.cmbStockClassFilter.Dock = DockStyle.Fill;
            this.cmbStockClassFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbStockClassFilter.Font = new Font("Tahoma", 9F);
            this.cmbStockClassFilter.Margin = new Padding(3, 6, 10, 6);
            this.cmbStockClassFilter.RightToLeft = RightToLeft.Yes;
            // 
            // chkLowStockOnly
            // 
            this.chkLowStockOnly.Dock = DockStyle.Fill;
            this.chkLowStockOnly.Font = new Font("Tahoma", 9F, FontStyle.Bold);
            this.chkLowStockOnly.ForeColor = Color.FromArgb(110, 83, 20);
            this.chkLowStockOnly.Text = "منخفض المخزون";
            this.chkLowStockOnly.TextAlign = ContentAlignment.MiddleRight;
            this.chkLowStockOnly.CheckAlign = ContentAlignment.MiddleLeft;
            // 
            // pnlActions
            // 
            this.pnlActions.AutoScroll = true;
            this.pnlActions.Controls.Add(this.btnSearch);
            this.pnlActions.Controls.Add(this.btnReset);
            this.pnlActions.Controls.Add(this.btnAdd);
            this.pnlActions.Controls.Add(this.btnEdit);
            this.pnlActions.Controls.Add(this.btnDelete);
            this.pnlActions.Controls.Add(this.btnDeleteAll);
            this.pnlActions.Controls.Add(this.btnImport);
            this.pnlActions.Controls.Add(this.btnExport);
            this.pnlActions.Controls.Add(this.btnStockIn);
            this.pnlActions.Controls.Add(this.btnStockOut);
            this.pnlActions.Dock = DockStyle.Bottom;
            this.pnlActions.FlowDirection = FlowDirection.RightToLeft;
            this.pnlActions.Height = 82;
            this.pnlActions.Padding = new Padding(0, 12, 0, 0);
            this.pnlActions.RightToLeft = RightToLeft.No;
            this.pnlActions.WrapContents = true;
            // 
            // btnSearch
            // 
            ConfigureActionButton(this.btnSearch, "بحث");
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);
            // 
            // btnReset
            // 
            ConfigureActionButton(this.btnReset, "إعادة ضبط");
            this.btnReset.Click += new System.EventHandler(this.btnReset_Click);
            // 
            // btnAdd
            // 
            ConfigureActionButton(this.btnAdd, "إضافة مادة");
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // btnEdit
            // 
            ConfigureActionButton(this.btnEdit, "تعديل مادة");
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);
            // 
            // btnDelete
            // 
            ConfigureActionButton(this.btnDelete, "حذف مادة");
            this.btnDelete.Click += new System.EventHandler(this.btnDelete_Click);
            // 
            // btnDeleteAll
            // 
            ConfigureActionButton(this.btnDeleteAll, "حذف الكل");
            this.btnDeleteAll.Click += new System.EventHandler(this.btnDeleteAll_Click);
            // 
            // btnImport
            // 
            ConfigureActionButton(this.btnImport, "استيراد Excel");
            this.btnImport.Click += new System.EventHandler(this.btnImport_Click);
            // 
            // btnExport
            // 
            ConfigureActionButton(this.btnExport, "تصدير Excel");
            this.btnExport.Click += new System.EventHandler(this.btnExport_Click);
            // 
            // btnStockIn
            // 
            ConfigureActionButton(this.btnStockIn, "إدخال مخزون");
            this.btnStockIn.Click += new System.EventHandler(this.btnStockIn_Click);
            // 
            // btnStockOut
            // 
            ConfigureActionButton(this.btnStockOut, "إخراج مخزون");
            this.btnStockOut.Click += new System.EventHandler(this.btnStockOut_Click);
            // 
            // pnlGridHost
            // 
            this.pnlGridHost.BackColor = Color.White;
            this.pnlGridHost.Controls.Add(this.pnlState);
            this.pnlGridHost.Controls.Add(this.gridProducts);
            this.pnlGridHost.Dock = DockStyle.Fill;
            this.pnlGridHost.Padding = new Padding(8);
            // 
            // gridProducts
            // 
            this.gridProducts.AllowUserToAddRows = false;
            this.gridProducts.AllowUserToDeleteRows = false;
            this.gridProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            this.gridProducts.BackgroundColor = Color.White;
            this.gridProducts.BorderStyle = BorderStyle.None;
            this.gridProducts.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            this.gridProducts.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            this.gridProducts.ColumnHeadersHeight = 42;
            this.gridProducts.Dock = DockStyle.Fill;
            this.gridProducts.EnableHeadersVisualStyles = false;
            this.gridProducts.MultiSelect = false;
            this.gridProducts.ReadOnly = true;
            this.gridProducts.RowHeadersVisible = false;
            this.gridProducts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            // 
            // pnlState
            // 
            this.pnlState.BackColor = Color.FromArgb(250, 252, 252);
            this.pnlState.Controls.Add(this.lblState);
            this.pnlState.Dock = DockStyle.Fill;
            this.pnlState.Visible = false;
            // 
            // lblState
            // 
            this.lblState.Dock = DockStyle.Fill;
            this.lblState.Font = new Font("Tahoma", 11F, FontStyle.Bold);
            this.lblState.ForeColor = Color.FromArgb(84, 102, 108);
            this.lblState.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // ProductsControl
            // 
            this.AutoScaleDimensions = new SizeF(7F, 14F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Controls.Add(this.layoutRoot);
            this.Dock = DockStyle.Fill;
            this.Font = new Font("Tahoma", 9F);
            this.Margin = new Padding(0);
            this.Name = "ProductsControl";
            this.RightToLeft = RightToLeft.Yes;
            this.Size = new Size(1094, 632);
            this.layoutRoot.ResumeLayout(false);
            this.pnlToolbar.ResumeLayout(false);
            this.layoutFilters.ResumeLayout(false);
            this.layoutFilters.PerformLayout();
            this.pnlActions.ResumeLayout(false);
            this.pnlGridHost.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.gridProducts)).EndInit();
            this.pnlState.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        private static void ConfigureActionButton(Button button, string text)
        {
            button.Text = text;
            button.Width = 128;
            button.Height = 38;
            button.Margin = new Padding(6);
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Color.White;
            button.ForeColor = Color.FromArgb(37, 58, 68);
            button.Font = new Font("Tahoma", 9F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(215, 227, 229);
            button.UseVisualStyleBackColor = false;
        }
    }
}
