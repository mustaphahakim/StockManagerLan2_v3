using StockManager.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

namespace StockManager.Client.WinForms
{
    public partial class ProductsControl : UserControl
    {
        private sealed class ProductGridRow
        {
            public ProductDto Product { get; set; }
            public string RowNumber { get; set; }
            public string CategoryName { get; set; }
            public string ProductName { get; set; }
            public string ProductCode { get; set; }
            public string InternalCode { get; set; }
            public string PurchasePrice { get; set; }
            public string CurrentQuantity { get; set; }
            public string TotalValue { get; set; }
            public string SupplierName { get; set; }
            public string DateText { get; set; }
            public string StockClassification { get; set; }
        }

        private sealed class LookupComboItem
        {
            public int? Id { get; private set; }
            public string Name { get; private set; }

            public LookupComboItem(int? id, string name)
            {
                Id = id;
                Name = name ?? string.Empty;
            }

            public override string ToString()
            {
                return Name;
            }
        }

        private readonly BindingSource _productsBindingSource;
        private readonly List<ProductDto> _allProducts;
        private readonly List<ProductDto> _displayedProducts;
        private readonly Dictionary<int, string> _stockClassifications;
        private bool _isUpdatingCategoryFilter;

        public event EventHandler SearchRequested;
        public event EventHandler ResetRequested;
        public event EventHandler AddRequested;
        public event EventHandler EditRequested;
        public event EventHandler DeleteRequested;
        public event EventHandler DeleteAllRequested;
        public event EventHandler ImportExcelRequested;
        public event EventHandler ExportExcelRequested;
        public event EventHandler StockInRequested;
        public event EventHandler StockOutRequested;

        public ProductsControl()
        {
            _productsBindingSource = new BindingSource();
            _allProducts = new List<ProductDto>();
            _displayedProducts = new List<ProductDto>();
            _stockClassifications = new Dictionary<int, string>();

            InitializeComponent();
            ConfigureGrid();
            ConfigureInitialState();
        }

        public void SetStockClassifications(IDictionary<int, string> classifications)
        {
            _stockClassifications.Clear();
            if (classifications == null)
            {
                return;
            }

            foreach (var item in classifications)
            {
                _stockClassifications[item.Key] = item.Value ?? string.Empty;
            }
        }

        public void SetCategories(IEnumerable<LookupItemDto> categories)
        {
            PopulateCategoryFilter(_allProducts.Any()
                ? _allProducts.Select(CreateGridRow).Select(row => row.CategoryName)
                : (categories ?? Enumerable.Empty<LookupItemDto>()).Select(category => category.Name));
        }

        public ProductFilterRequest GetFilters()
        {
            var selectedCategory = cmbCategoryFilter.SelectedItem as LookupComboItem;

            return new ProductFilterRequest
            {
                Name = string.IsNullOrWhiteSpace(txtSearchName.Text) ? null : txtSearchName.Text.Trim(),
                ProductCode = string.IsNullOrWhiteSpace(txtSearchCode.Text) ? null : txtSearchCode.Text.Trim(),
                CategoryId = selectedCategory == null ? null : selectedCategory.Id,
                LowStockOnly = chkLowStockOnly.Checked ? (bool?)true : null
            };
        }

        public void SetLoading()
        {
            SetState(true, "\u062c\u0627\u0631\u064a \u062a\u062d\u0645\u064a\u0644 \u0627\u0644\u0645\u0648\u0627\u062f...");
        }

        public void SetEmpty(string message)
        {
            _allProducts.Clear();
            _displayedProducts.Clear();
            _productsBindingSource.DataSource = new BindingList<ProductGridRow>();
            PopulateCategoryFilter(Enumerable.Empty<string>());
            gridProducts.ClearSelection();
            SetState(true, string.IsNullOrWhiteSpace(message) ? "\u0644\u0627 \u062a\u0648\u062c\u062f \u0628\u064a\u0627\u0646\u0627\u062a." : message);
            UpdateActionButtons();
        }

        public void BindProducts(IEnumerable<ProductDto> products)
        {
            _allProducts.Clear();
            _allProducts.AddRange(SortProductsForDisplay(products));
            PopulateCategoryFilter(_allProducts.Select(CreateGridRow).Select(row => row.CategoryName));
            ApplyCurrentFilters();
        }

        public void SetError(string message)
        {
            _allProducts.Clear();
            _displayedProducts.Clear();
            _productsBindingSource.DataSource = new BindingList<ProductGridRow>();
            PopulateCategoryFilter(Enumerable.Empty<string>());
            gridProducts.ClearSelection();
            SetState(true, string.IsNullOrWhiteSpace(message) ? "\u062d\u062f\u062b \u062e\u0637\u0623 \u0623\u062b\u0646\u0627\u0621 \u062a\u062d\u0645\u064a\u0644 \u0627\u0644\u0645\u0648\u0627\u062f." : message);
            UpdateActionButtons();
        }

        public void SetLowStockFilter(bool enabled)
        {
            chkLowStockOnly.Checked = enabled;
        }

        public ProductDto GetSelectedProduct()
        {
            var row = gridProducts.CurrentRow == null ? null : gridProducts.CurrentRow.DataBoundItem as ProductGridRow;
            return row == null ? null : row.Product;
        }

        public IEnumerable<ProductDto> GetDisplayedProducts()
        {
            return _displayedProducts.ToList();
        }

        private void ConfigureGrid()
        {
            gridProducts.AutoGenerateColumns = false;
            gridProducts.DataSource = _productsBindingSource;
            UiFoundation.ApplyGridRtl(gridProducts);
            gridProducts.RightToLeft = RightToLeft.Yes;
            gridProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridProducts.RowTemplate.Height = 30;
            gridProducts.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            gridProducts.GridColor = System.Drawing.Color.Gray;
            gridProducts.EnableHeadersVisualStyles = false;
            gridProducts.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            gridProducts.ColumnHeadersDefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(0, 120, 100);
            gridProducts.ColumnHeadersDefaultCellStyle.ForeColor = System.Drawing.Color.White;
            gridProducts.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridProducts.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridProducts.RowsDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridProducts.AlternatingRowsDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridProducts.DataError += gridProducts_DataError;
            pnlState.Dock = DockStyle.None;
            pnlState.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            pnlGridHost.Resize += (s, e) => UpdateStateOverlayBounds();
            gridProducts.Resize += (s, e) => UpdateStateOverlayBounds();

            if (gridProducts.Columns.Count == 0)
            {
                gridProducts.Columns.Add(CreateCenteredTextColumn("RowNumber", ProductExcelLayout.HeaderRowNumber, 70));
                gridProducts.Columns.Add(CreateTextColumn("CategoryName", ProductExcelLayout.HeaderCategory, 130));
                gridProducts.Columns.Add(CreateTextColumn("ProductName", ProductExcelLayout.HeaderProductName, 180));
                gridProducts.Columns.Add(CreateTextColumn("ProductCode", ProductExcelLayout.HeaderProductCode, 150));
                gridProducts.Columns.Add(CreateTextColumn("InternalCode", ProductExcelLayout.HeaderInternalCode, 120));
                gridProducts.Columns.Add(CreateCenteredTextColumn("PurchasePrice", "السعر (دج)", 110));
                gridProducts.Columns.Add(CreateCenteredTextColumn("CurrentQuantity", ProductExcelLayout.HeaderQuantity, 90));
                gridProducts.Columns.Add(CreateCenteredTextColumn("TotalValue", ProductExcelLayout.HeaderTotal, 120));
                gridProducts.Columns.Add(CreateTextColumn("SupplierName", ProductExcelLayout.HeaderSupplier, 160));
                gridProducts.Columns.Add(CreateCenteredTextColumn("DateText", ProductExcelLayout.HeaderDate, 110));
                gridProducts.Columns.Add(CreateCenteredTextColumn("StockClassification", "حالة المخزون", 120));
            }

            ApplyColumnAlignments();
            gridProducts.SelectionChanged += (s, e) => UpdateActionButtons();
            cmbCategoryFilter.SelectedIndexChanged += cmbCategoryFilter_SelectedIndexChanged;
            cmbStockClassFilter.SelectedIndexChanged += cmbStockClassFilter_SelectedIndexChanged;
        }

        private void ConfigureInitialState()
        {
            lblSearchName.Text = "اسم المادة";
            lblSearchCode.Text = "رقم الجرد";
            lblCategory.Text = "الفئة";
            lblStockClass.Text = "حالة المخزون";
            SetCategories(Enumerable.Empty<LookupItemDto>());
            PopulateStockClassificationFilter();
            btnEdit.Visible = false;
            btnEdit.Enabled = false;
            btnStockIn.Visible = false;
            btnStockIn.Enabled = false;
            btnStockOut.Visible = false;
            btnStockOut.Enabled = false;
            SetEmpty("\u0644\u0627 \u062a\u0648\u062c\u062f \u0645\u0648\u0627\u062f \u0628\u0639\u062f.");
        }

        private void SetState(bool showOverlay, string message)
        {
            pnlState.Visible = showOverlay;
            lblState.Text = message ?? string.Empty;
            gridProducts.Enabled = !showOverlay || _displayedProducts.Count > 0;
            UpdateStateOverlayBounds();
        }

        private void UpdateStateOverlayBounds()
        {
            if (pnlGridHost == null || pnlState == null || gridProducts == null)
            {
                return;
            }

            var padding = pnlGridHost.Padding;
            var left = padding.Left;
            var top = padding.Top + Math.Max(gridProducts.ColumnHeadersHeight, 0);
            var width = Math.Max(0, pnlGridHost.ClientSize.Width - padding.Left - padding.Right);
            var height = Math.Max(0, pnlGridHost.ClientSize.Height - top - padding.Bottom);
            pnlState.Bounds = new System.Drawing.Rectangle(left, top, width, height);
            pnlState.BringToFront();
        }

        private void UpdateActionButtons()
        {
            var hasSelection = GetSelectedProduct() != null;
            var hasRows = _displayedProducts.Count > 0;

            btnDelete.Enabled = hasSelection;
            btnDeleteAll.Enabled = hasRows;
            btnExport.Enabled = hasRows;
        }

        private static DataGridViewTextBoxColumn CreateTextColumn(string propertyName, string headerText, int minimumWidth)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = propertyName,
                HeaderText = headerText,
                MinimumWidth = minimumWidth,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    NullValue = string.Empty
                }
            };
        }

        private static DataGridViewTextBoxColumn CreateNumericColumn(string propertyName, string headerText, int minimumWidth)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = propertyName,
                HeaderText = headerText,
                MinimumWidth = minimumWidth,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Format = "N2",
                    NullValue = string.Empty
                },
                ValueType = typeof(decimal)
            };
        }

        private static DataGridViewTextBoxColumn CreateIntegerColumn(string propertyName, string headerText, int minimumWidth)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = propertyName,
                HeaderText = headerText,
                MinimumWidth = minimumWidth,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Format = "N0",
                    NullValue = string.Empty
                },
                ValueType = typeof(int)
            };
        }

        private static DataGridViewTextBoxColumn CreateCenteredTextColumn(string propertyName, string headerText, int minimumWidth)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = propertyName,
                HeaderText = headerText,
                MinimumWidth = minimumWidth,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    NullValue = string.Empty
                }
            };
        }

        private ProductGridRow CreateGridRow(ProductDto product)
        {
            if (product == null)
            {
                return new ProductGridRow
                {
                    RowNumber = string.Empty,
                    CategoryName = string.Empty,
                    ProductName = string.Empty,
                    ProductCode = string.Empty,
                    InternalCode = string.Empty,
                    PurchasePrice = string.Empty,
                    CurrentQuantity = string.Empty,
                    TotalValue = string.Empty,
                    SupplierName = string.Empty,
                    DateText = string.Empty,
                    StockClassification = string.Empty
                };
            }

            var metadata = ProductExcelLayout.ParseNotes(product.Notes);
            string stockClassification;
            if (!_stockClassifications.TryGetValue(product.ProductId, out stockClassification))
            {
                stockClassification = ProductExcelLayout.ToStockClassificationDisplay(metadata.StockClassificationOverride);
            }

            return new ProductGridRow
            {
                Product = product,
                RowNumber = metadata.RowNumberDisplay ?? string.Empty,
                CategoryName = metadata.CategoryDisplay ?? (product.CategoryName ?? string.Empty),
                ProductName = product.ProductName ?? string.Empty,
                ProductCode = metadata.ProductCodeDisplay ?? (product.ProductCode ?? string.Empty),
                InternalCode = metadata.InternalCodeDisplay ?? (product.InternalCode ?? string.Empty),
                PurchasePrice = metadata.PriceDisplay ?? string.Empty,
                CurrentQuantity = metadata.QuantityDisplay ?? string.Empty,
                TotalValue = metadata.TotalDisplay ?? string.Empty,
                SupplierName = metadata.SupplierName ?? string.Empty,
                DateText = metadata.DateDisplay ?? string.Empty,
                StockClassification = stockClassification ?? string.Empty
            };
        }

        private static IEnumerable<ProductDto> SortProductsForDisplay(IEnumerable<ProductDto> products)
        {
            var list = (products ?? Enumerable.Empty<ProductDto>()).ToList();
            if (list.Count == 0)
            {
                return list;
            }

            var sortable = list
                .Select((product, index) => new
                {
                    Product = product,
                    Index = index,
                    RowNumber = ProductExcelLayout.GetRowNumberSortValue(product)
                })
                .ToList();

            if (!sortable.Any(item => item.RowNumber.HasValue))
            {
                return list;
            }

            return sortable
                .OrderBy(item => item.RowNumber.HasValue ? 0 : 1)
                .ThenBy(item => item.RowNumber.GetValueOrDefault(int.MaxValue))
                .ThenBy(item => item.Index)
                .Select(item => item.Product)
                .ToList();
        }

        private void ApplyColumnAlignments()
        {
            gridProducts.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridProducts.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridProducts.RowsDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridProducts.AlternatingRowsDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            foreach (DataGridViewColumn column in gridProducts.Columns)
            {
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }

            if (gridProducts.Columns.Contains("ProductName"))
            {
                gridProducts.Columns["ProductName"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }

        private void PopulateCategoryFilter(IEnumerable<string> categoryNames)
        {
            var selectedName = (cmbCategoryFilter.SelectedItem as LookupComboItem)?.Name;
            var items = new List<LookupComboItem>
            {
                new LookupComboItem(null, "الكل")
            };

            foreach (var categoryName in (categoryNames ?? Enumerable.Empty<string>())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.CurrentCulture))
            {
                items.Add(new LookupComboItem(null, categoryName));
            }

            _isUpdatingCategoryFilter = true;
            cmbCategoryFilter.BeginUpdate();
            cmbCategoryFilter.Items.Clear();
            cmbCategoryFilter.Items.AddRange(items.Cast<object>().ToArray());

            var selectedIndex = 0;
            if (!string.IsNullOrWhiteSpace(selectedName))
            {
                for (var i = 0; i < items.Count; i++)
                {
                    if (string.Equals(items[i].Name, selectedName, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }

            cmbCategoryFilter.SelectedIndex = Math.Max(0, selectedIndex);
            cmbCategoryFilter.EndUpdate();
            _isUpdatingCategoryFilter = false;
        }

        private void PopulateStockClassificationFilter()
        {
            var items = new[]
            {
                "الكل",
                "مخزون حي",
                "مخزون نائم",
                "مخزون ميت"
            };

            cmbStockClassFilter.BeginUpdate();
            cmbStockClassFilter.Items.Clear();
            cmbStockClassFilter.Items.AddRange(items);
            cmbStockClassFilter.SelectedIndex = 0;
            cmbStockClassFilter.EndUpdate();
        }

        private void ApplyCurrentFilters()
        {
            var selectedCategory = cmbCategoryFilter.SelectedItem as LookupComboItem;
            var selectedCategoryName = selectedCategory == null ? string.Empty : selectedCategory.Name;
            var selectedStockClass = cmbStockClassFilter.SelectedItem == null ? string.Empty : cmbStockClassFilter.SelectedItem.ToString();
            var nameFilter = (txtSearchName.Text ?? string.Empty).Trim();
            var internalCodeFilter = (txtSearchCode.Text ?? string.Empty).Trim();

            var filteredProducts = SortProductsForDisplay(_allProducts.Where(product =>
            {
                var row = CreateGridRow(product);
                if (!string.IsNullOrWhiteSpace(selectedCategoryName)
                    && !string.Equals(selectedCategoryName, "الكل", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(row.CategoryName ?? string.Empty, selectedCategoryName, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(nameFilter)
                    && (row.ProductName ?? string.Empty).IndexOf(nameFilter, StringComparison.CurrentCultureIgnoreCase) < 0)
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(internalCodeFilter)
                    && (row.InternalCode ?? string.Empty).IndexOf(internalCodeFilter, StringComparison.CurrentCultureIgnoreCase) < 0)
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(selectedStockClass)
                    && !string.Equals(selectedStockClass, "الكل", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(row.StockClassification ?? string.Empty, selectedStockClass, StringComparison.CurrentCultureIgnoreCase))
                {
                    return false;
                }

                if (chkLowStockOnly.Checked && product != null && !product.IsLowStock)
                {
                    return false;
                }

                return true;
            }));

            _displayedProducts.Clear();
            _displayedProducts.AddRange(filteredProducts);

            var rows = _displayedProducts.Select(CreateGridRow).ToList();
            _productsBindingSource.DataSource = new BindingList<ProductGridRow>(rows);
            gridProducts.ClearSelection();
            SetState(rows.Count == 0, rows.Count == 0 ? "لا توجد مواد مطابقة." : string.Empty);
            UpdateActionButtons();
        }

        private void gridProducts_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
        }

        private void OnSearchRequested()
        {
            SearchRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            ApplyCurrentFilters();
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            txtSearchName.Clear();
            txtSearchCode.Clear();
            chkLowStockOnly.Checked = false;
            if (cmbCategoryFilter.Items.Count > 0)
            {
                cmbCategoryFilter.SelectedIndex = 0;
            }
            if (cmbStockClassFilter.Items.Count > 0)
            {
                cmbStockClassFilter.SelectedIndex = 0;
            }

            ApplyCurrentFilters();
            ResetRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            AddRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            EditRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            DeleteRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnDeleteAll_Click(object sender, EventArgs e)
        {
            DeleteAllRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnImport_Click(object sender, EventArgs e)
        {
            ImportExcelRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            ExportExcelRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnStockIn_Click(object sender, EventArgs e)
        {
            StockInRequested?.Invoke(this, EventArgs.Empty);
        }

        private void btnStockOut_Click(object sender, EventArgs e)
        {
            StockOutRequested?.Invoke(this, EventArgs.Empty);
        }

        private void cmbCategoryFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isUpdatingCategoryFilter)
            {
                return;
            }

            ApplyCurrentFilters();
        }

        private void cmbStockClassFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyCurrentFilters();
        }
    }
}
