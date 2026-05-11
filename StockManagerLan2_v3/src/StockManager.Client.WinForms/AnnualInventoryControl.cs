using Newtonsoft.Json;
using ClosedXML.Excel;
using StockManager.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace StockManager.Client.WinForms
{
    public class AnnualInventoryControl : UserControl
    {
        private readonly ApiClient _apiClient;

        private TextBox txtYear;
        private Button btnStartNew;
        private Button btnOpenLast;
        private Button btnExportDiffExcel;
        private Button _btnApproveInventory;
        private Button _btnDeleteInventory;
        private DataGridView gridInventory;

        private CheckBox _chkShowOnlyDifferences;

        private Label _lblTotalItems;
        private Label _lblDiffItems;
        private Label _lblDiffSum;

        private List<InventoryRow> _currentRows;

        private const string InventoryFolderName = "AnnualInventories";

        public AnnualInventoryControl(ApiClient apiClient)
        {
            _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
            InitializeLayout();
            InitializeEvents();
            EnsureInventoryFolder();
        }

        private void InitializeLayout()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(243, 249, 248);
            RightToLeft = RightToLeft.Yes;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(16),
                BackColor = BackColor
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));   // رأس الجرد
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));   // شريط الإحصائيات
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));  // سنة الجرد + الأزرار
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // جدول الجرد

            // رأس الجرد
            var headerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(18, 92, 89),
                Padding = new Padding(22, 18, 22, 14)
            };

            var lblHeader = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                Text = "الجرد السنوي",
                Font = new Font("Tahoma", 16F, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleRight
            };

            var lblSubtitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 20,
                Text = "الجرد يأخذ لقطة من الكميات، ثم يتم تسجيل الكمية المعدودة لإظهار الفروقات.",
                Font = new Font("Tahoma", 9F),
                ForeColor = Color.FromArgb(219, 241, 239),
                TextAlign = ContentAlignment.MiddleRight
            };

            headerPanel.Controls.Add(lblSubtitle);
            headerPanel.Controls.Add(lblHeader);
            layout.Controls.Add(headerPanel, 0, 0);

            // شريط الإحصائيات
            var statsPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                BackColor = Color.FromArgb(13, 72, 69),
                Padding = new Padding(10, 4, 10, 4),
                Margin = new Padding(0, 4, 0, 8)
            };
            statsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            statsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            statsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

            _lblTotalItems = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Tahoma", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "عدد المواد: 0"
            };

            _lblDiffItems = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(255, 234, 180),
                Font = new Font("Tahoma", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "مواد بها فرق: 0"
            };

            _lblDiffSum = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(195, 249, 211),
                Font = new Font("Tahoma", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "مجموع الفروقات: 0"
            };

            statsPanel.Controls.Add(_lblTotalItems, 0, 0);
            statsPanel.Controls.Add(_lblDiffItems, 1, 0);
            statsPanel.Controls.Add(_lblDiffSum, 2, 0);

            layout.Controls.Add(statsPanel, 0, 1);

            // سنة الجرد + الأزرار
            var yearPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                BackColor = Color.White,
                Padding = new Padding(18, 12, 18, 12)
            };
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16)); // الفروقات Excel
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16)); // فتح آخر جرد
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16)); // بدء جرد جديد
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16)); // اعتماد الجرد
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16)); // حذف الجرد
            yearPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20)); // سنة الجرد + الفلتر

            txtYear = new TextBox
            {
                Dock = DockStyle.Top,
                TextAlign = HorizontalAlignment.Right,
                Text = DateTime.Now.Year.ToString()
            };

            _chkShowOnlyDifferences = new CheckBox
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                Text = "إظهار المواد ذات الفروقات فقط",
                TextAlign = ContentAlignment.MiddleRight
            };

            var yearRightPanel = new Panel
            {
                Dock = DockStyle.Fill
            };
            yearRightPanel.Controls.Add(_chkShowOnlyDifferences);
            yearRightPanel.Controls.Add(txtYear);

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

            _btnApproveInventory = new Button
            {
                Text = "اعتماد الجرد",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(0, 150, 100),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            _btnDeleteInventory = new Button
            {
                Text = "حذف هذا الجرد",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            yearPanel.Controls.Add(btnExportDiffExcel, 0, 0);
            yearPanel.Controls.Add(btnOpenLast, 1, 0);
            yearPanel.Controls.Add(btnStartNew, 2, 0);
            yearPanel.Controls.Add(_btnApproveInventory, 3, 0);
            yearPanel.Controls.Add(_btnDeleteInventory, 4, 0);
            yearPanel.Controls.Add(yearRightPanel, 5, 0);

            layout.Controls.Add(yearPanel, 0, 2);

            // جدول الجرد
            gridInventory = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = false,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                RightToLeft = RightToLeft.Yes
            };

            ConfigureGridColumns();

            var gridCard = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(18, 14, 18, 18),
                BorderStyle = BorderStyle.FixedSingle
            };
            gridCard.Controls.Add(gridInventory);

            layout.Controls.Add(gridCard, 0, 3);

            Controls.Add(layout);
        }

        private void InitializeEvents()
        {
            btnStartNew.Click += (s, e) => StartNewInventory();
            btnOpenLast.Click += (s, e) => OpenLastInventory();
            btnExportDiffExcel.Click += (s, e) => ExportDifferencesToExcel();
            _btnApproveInventory.Click += (s, e) => ApproveInventory();
            _btnDeleteInventory.Click += (s, e) => DeleteInventory();
            _chkShowOnlyDifferences.CheckedChanged += (s, e) => ApplyDifferencesFilter();
        }

        private void ConfigureGridColumns()
        {
            gridInventory.Columns.Clear();

            gridInventory.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ProductId",
                HeaderText = "ID",
                DataPropertyName = "ProductId",
                Visible = false
            });

            gridInventory.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "InternalCode",
                HeaderText = "الرمز الداخلي",
                DataPropertyName = "InternalCode",
                ReadOnly = true
            });

            gridInventory.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ProductName",
                HeaderText = "اسم المادة",
                DataPropertyName = "ProductName",
                ReadOnly = true
            });

            gridInventory.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "CurrentQuantity",
                HeaderText = "الكمية في النظام",
                DataPropertyName = "CurrentQuantity",
                ReadOnly = true
            });

            gridInventory.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "CountedQuantity",
                HeaderText = "الكمية المجرودة",
                DataPropertyName = "CountedQuantity"
            });

            gridInventory.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Difference",
                HeaderText = "الفرق",
                DataPropertyName = "Difference",
                ReadOnly = true
            });

            gridInventory.CellEndEdit += GridInventory_CellEndEdit;
        }

        private void GridInventory_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            if (gridInventory.Columns[e.ColumnIndex].Name != "CountedQuantity")
                return;

            var row = gridInventory.Rows[e.RowIndex];

            var currentObj = row.Cells["CurrentQuantity"].Value;
            var countedObj = row.Cells["CountedQuantity"].Value;

            if (!decimal.TryParse(Convert.ToString(currentObj), out var currentQty))
                currentQty = 0m;

            if (!decimal.TryParse(Convert.ToString(countedObj), out var countedQty))
                countedQty = 0m;

            row.Cells["Difference"].Value = countedQty - currentQty;

            // مزامنة التعديل مع القائمة الأصلية
            if (gridInventory.DataSource is List<InventoryRow> viewRows && _currentRows != null)
            {
                var editedRow = viewRows[e.RowIndex];
                var original = _currentRows.FirstOrDefault(r => r.ProductId == editedRow.ProductId);
                if (original != null)
                {
                    original.CountedQuantity = editedRow.CountedQuantity;
                    original.Difference = editedRow.Difference;
                }
            }

            UpdateStatistics();

            try
            {
                if (_currentRows != null)
                {
                    var year = GetSelectedYear();
                    SaveInventoryToFile(year, _currentRows);
                }
            }
            catch
            {
            }
        }

        private void UpdateStatistics()
        {
            if (_lblTotalItems == null || _currentRows == null)
            {
                return;
            }

            var total = _currentRows.Count;
            var diffItems = _currentRows.Count(r => r.Difference != 0m);
            var diffSum = _currentRows.Sum(r => r.Difference);

            _lblTotalItems.Text = $"عدد المواد: {total}";
            _lblDiffItems.Text = $"مواد بها فرق: {diffItems}";
            _lblDiffSum.Text = $"مجموع الفروقات: {diffSum}";
        }

        private void ApplyDifferencesFilter()
        {
            if (_currentRows == null)
            {
                gridInventory.DataSource = null;
                return;
            }

            List<InventoryRow> view;

            if (_chkShowOnlyDifferences != null && _chkShowOnlyDifferences.Checked)
            {
                view = _currentRows.Where(r => r.Difference != 0m).ToList();
            }
            else
            {
                view = _currentRows.ToList();
            }

            gridInventory.DataSource = view;
        }

        private void StartNewInventory()
        {
            try
            {
                var year = GetSelectedYear();

                var products = _apiClient.GetProducts(new ProductFilterRequest()) ?? new List<ProductDto>();

                _currentRows = products
                    .Where(p => p != null)
                    .Select(p => new InventoryRow
                    {
                        ProductId = p.ProductId,
                        InternalCode = p.InternalCode,
                        ProductName = p.ProductName,
                        CurrentQuantity = p.CurrentQuantity,
                        CountedQuantity = 0m,
                        Difference = -p.CurrentQuantity
                    })
                    .ToList();

                ApplyDifferencesFilter();
                UpdateStatistics();
                SaveInventoryToFile(year, _currentRows);

                MessageBox.Show("تم إنشاء جرد جديد وحفظ لقطة أولية للكميات.", "الجرد السنوي",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء إنشاء الجرد الجديد:\n" + ex.Message,
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenLastInventory()
        {
            try
            {
                var year = GetSelectedYear();
                var path = GetInventoryFilePath(year);

                if (!File.Exists(path))
                {
                    MessageBox.Show("لا يوجد ملف جرد محفوظ لهذه السنة.", "الجرد السنوي",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                _currentRows = LoadInventoryFromFile(path);
                ApplyDifferencesFilter();
                UpdateStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء فتح الجرد:\n" + ex.Message,
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportDifferencesToExcel()
        {
            try
            {
                if (_currentRows == null || _currentRows.Count == 0)
                {
                    MessageBox.Show("لا توجد بيانات لتصديرها.", "الجرد السنوي",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var rows = _currentRows;
                var year = GetSelectedYear();

                using (var dialog = new SaveFileDialog())
                {
                    dialog.Title = "اختيار مكان حفظ ملف الفروقات";
                    dialog.Filter = "ملفات Excel (*.xlsx)|*.xlsx|كل الملفات (*.*)|*.*";
                    dialog.FileName = $"InventoryDifferences_{year}.xlsx";
                    dialog.AddExtension = true;
                    dialog.DefaultExt = "xlsx";

                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }

                    var savePath = dialog.FileName;

                    using (var workbook = new XLWorkbook())
                    {
                        var ws = workbook.AddWorksheet("الجرد السنوي");

                        ws.Cell(1, 1).Value = "الرمز الداخلي";
                        ws.Cell(1, 2).Value = "اسم المادة";
                        ws.Cell(1, 3).Value = "الكمية في النظام";
                        ws.Cell(1, 4).Value = "الكمية المجرودة";
                        ws.Cell(1, 5).Value = "الفرق";

                        int rowIndex = 2;
                        foreach (var row in rows)
                        {
                            ws.Cell(rowIndex, 1).Value = row.InternalCode;
                            ws.Cell(rowIndex, 2).Value = row.ProductName;
                            ws.Cell(rowIndex, 3).Value = row.CurrentQuantity;
                            ws.Cell(rowIndex, 4).Value = row.CountedQuantity;
                            ws.Cell(rowIndex, 5).Value = row.Difference;
                            rowIndex++;
                        }

                        ws.Columns().AdjustToContents();

                        workbook.SaveAs(savePath);
                    }

                    MessageBox.Show(
                        $"تم تصدير الفروقات إلى الملف:\n{savePath}",
                        "الجرد السنوي",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء التصدير إلى Excel:\n" + ex.Message,
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApproveInventory()
        {
            try
            {
                if (_currentRows == null || _currentRows.Count == 0)
                {
                    MessageBox.Show("لا يوجد جرد لاعتماده.", "الجرد السنوي",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var year = GetSelectedYear();
                var result = MessageBox.Show(
                    $"سيتم اعتماد جرد سنة {year}.\nهل أنت متأكد؟",
                    "اعتماد الجرد",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result != DialogResult.Yes)
                {
                    return;
                }

                var path = GetInventoryFilePath(year);
                var wrapper = new InventoryFile
                {
                    Year = year,
                    Approved = true,
                    Rows = _currentRows
                };

                var json = JsonConvert.SerializeObject(wrapper, Formatting.Indented);
                File.WriteAllText(path, json);

                MessageBox.Show("تم اعتماد الجرد وحفظه.", "الجرد السنوي",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء اعتماد الجرد:\n" + ex.Message,
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteInventory()
        {
            try
            {
                var year = GetSelectedYear();
                var path = GetInventoryFilePath(year);

                if (!File.Exists(path))
                {
                    MessageBox.Show("لا يوجد ملف جرد محفوظ لهذه السنة لحذفه.", "الجرد السنوي",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var result = MessageBox.Show(
                    $"سيتم حذف ملف جرد سنة {year} نهائيًا من الجهاز.\nهل أنت متأكد؟",
                    "حذف الجرد",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result != DialogResult.Yes)
                {
                    return;
                }

                File.Delete(path);
                _currentRows = null;
                ApplyDifferencesFilter();
                UpdateStatistics();

                MessageBox.Show("تم حذف ملف الجرد لهذه السنة.", "الجرد السنوي",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء حذف الجرد:\n" + ex.Message,
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int GetSelectedYear()
        {
            if (!int.TryParse(txtYear.Text, out var year))
            {
                year = DateTime.Now.Year;
                txtYear.Text = year.ToString();
            }

            return year;
        }

        private void EnsureInventoryFolder()
        {
            var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, InventoryFolderName);
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
        }

        private string GetInventoryFilePath(int year)
        {
            var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, InventoryFolderName);
            return Path.Combine(folder, $"Inventory_{year}.json");
        }

        private void SaveInventoryToFile(int year, List<InventoryRow> rows)
        {
            EnsureInventoryFolder();
            var path = GetInventoryFilePath(year);

            var wrapper = new InventoryFile
            {
                Year = year,
                Approved = false,
                Rows = rows
            };

            var json = JsonConvert.SerializeObject(wrapper, Formatting.Indented);
            File.WriteAllText(path, json);
        }

        private List<InventoryRow> LoadInventoryFromFile(string path)
        {
            var json = File.ReadAllText(path);

            try
            {
                var wrapper = JsonConvert.DeserializeObject<InventoryFile>(json);
                if (wrapper != null && wrapper.Rows != null)
                {
                    return wrapper.Rows;
                }
            }
            catch
            {
                // قد يكون الملف بالشكل القديم (قائمة فقط)
            }

            var rows = JsonConvert.DeserializeObject<List<InventoryRow>>(json);
            return rows ?? new List<InventoryRow>();
        }

        private sealed class InventoryRow
        {
            public int ProductId { get; set; }
            public string InternalCode { get; set; }
            public string ProductName { get; set; }
            public decimal CurrentQuantity { get; set; }
            public decimal CountedQuantity { get; set; }
            public decimal Difference { get; set; }
        }

        private sealed class InventoryFile
        {
            public int Year { get; set; }
            public bool Approved { get; set; }
            public List<InventoryRow> Rows { get; set; }
        }
    }
}