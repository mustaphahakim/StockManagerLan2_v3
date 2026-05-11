using StockManager.Common;
using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace StockManager.Client.WinForms
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("ar-SA");
            Thread.CurrentThread.CurrentCulture = new CultureInfo("ar-SA");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (sender, args) =>
            {
                AppLogger.Error("CLIENT", "Unhandled UI exception.", args.Exception);
                MessageBox.Show(args.Exception.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                AppLogger.Error("CLIENT", "Unhandled non-UI exception.", args.ExceptionObject as Exception);
            };

            var settings = ClientSettings.Load();
            var apiClient = new ApiClient(settings);
            Application.Run(new LoginForm(apiClient, settings));
        }
    }
}
