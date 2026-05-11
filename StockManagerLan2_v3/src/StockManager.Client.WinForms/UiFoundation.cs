using System.Drawing;
using System.Windows.Forms;

namespace StockManager.Client.WinForms
{
    internal static class UiFoundation
    {
        public static void ApplyGridRtl(DataGridView grid)
        {
            grid.RightToLeft = RightToLeft.Yes;
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.RowsDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.AlternatingRowsDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
    }
}
