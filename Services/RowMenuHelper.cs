using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace StockManagement.Desktop.Services;

public static class RowMenuHelper
{
    public static void OpenRowMenu(object sender)
    {
        if (sender is Button btn && btn.ContextMenu is { } menu)
        {
            menu.DataContext = btn.DataContext;
            menu.PlacementTarget = btn;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }
    }
}
