using StockManager.Common;
using StockManager.Models;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace StockManager.Client.WinForms
{
    public sealed class LoginForm : Form
    {
        private readonly ApiClient _apiClient;
        private readonly ClientSettings _settings;
        private readonly TextBox _txtUsername;
        private readonly TextBox _txtPassword;
        private readonly Label _lblStatus;

        public LoginForm(ApiClient apiClient, ClientSettings settings)
        {
            _apiClient = apiClient;
            _settings = settings;

            Text = "تسجيل الدخول";
            Width = 460;
            Height = 290;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Tahoma", 9F);
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                RowCount = 5,
                ColumnCount = 2,
                RightToLeft = RightToLeft.No
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(layout);

            // اسم المستخدم
            layout.Controls.Add(CreateFieldLabel("اسم المستخدم"), 1, 0);
            _txtUsername = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = "admin",
                TextAlign = HorizontalAlignment.Right
            };
            layout.Controls.Add(_txtUsername, 0, 0);

            // كلمة المرور + زر العين
            layout.Controls.Add(CreateFieldLabel("كلمة المرور"), 1, 1);

            var passwordPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                RightToLeft = RightToLeft.No
            };
            passwordPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));    // TextBox
            passwordPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));    // زر العين

            _txtPassword = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = "ChangeMe123!",
                UseSystemPasswordChar = true,
                TextAlign = HorizontalAlignment.Right
            };

            var btnTogglePassword = new Button
            {
                Dock = DockStyle.Fill,
                Text = "👁",
                Font = new Font("Tahoma", 8F),
                TabStop = false
            };

            bool passwordVisible = false;
            btnTogglePassword.Click += (s, e) =>
            {
                passwordVisible = !passwordVisible;
                _txtPassword.UseSystemPasswordChar = !passwordVisible;
                btnTogglePassword.Text = passwordVisible ? "🙈" : "👁";
            };

            passwordPanel.Controls.Add(_txtPassword, 0, 0);
            passwordPanel.Controls.Add(btnTogglePassword, 1, 0);

            layout.Controls.Add(passwordPanel, 0, 1);

            // زر الدخول
            var btnLogin = new Button
            {
                Text = "دخول",
                Dock = DockStyle.Fill,
                Height = 36
            };
            btnLogin.Click += LoginClick;
            layout.Controls.Add(btnLogin, 0, 2);

            // زر اختبار الاتصال
            var btnTest = new Button
            {
                Text = "اختبار الاتصال",
                Dock = DockStyle.Fill,
                Height = 36
            };
            btnTest.Click += TestConnectionClick;
            layout.Controls.Add(btnTest, 0, 3);

            // حالة الاتصال / العنوان
            _lblStatus = new Label
            {
                Text = "عنوان الخادم: " + _settings.ApiBaseUrl,
                ForeColor = Color.DarkSlateGray,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No
            };
            layout.SetColumnSpan(_lblStatus, 2);
            layout.Controls.Add(_lblStatus, 0, 4);

            AcceptButton = btnLogin;
        }

        private void LoginClick(object sender, EventArgs e)
        {
            try
            {
                Enabled = false;
                var response = _apiClient.Login(_txtUsername.Text.Trim(), _txtPassword.Text);
                Hide();
                using (var main = new MainForm(_apiClient, _settings, response))
                {
                    main.ShowDialog();
                }
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Enabled = true;
            }
        }

        private void TestConnectionClick(object sender, EventArgs e)
        {
            bool ok = _apiClient.Ping();
            _lblStatus.Text = ok ? "الاتصال ناجح مع الخادم." : "تعذر الوصول إلى الخادم.";
            _lblStatus.ForeColor = ok ? Color.DarkGreen : Color.DarkRed;
        }

        private static Label CreateFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Margin = new Padding(5, 12, 5, 12)
            };
        }
    }
}