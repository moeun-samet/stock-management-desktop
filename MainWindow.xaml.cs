using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using StockManagement.Desktop.Services;
using StockManagement.Desktop.Views;

namespace StockManagement.Desktop;

public partial class MainWindow : Window
{
    private readonly ApiClient _api = new();
    private readonly Brush _activeNavBrush = new SolidColorBrush(Color.FromRgb(37, 99, 235));
    private readonly Brush _inactiveNavBrush = Brushes.Transparent;
    private readonly Brush _activeTextBrush = Brushes.White;
    private readonly Brush _inactiveTextBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225));

    public MainWindow()
    {
        InitializeComponent();

        if (SessionManager.CurrentUser is not null)
        {
            TxtUserName.Text = SessionManager.CurrentUser.FullName;
            TxtUserRole.Text = $"Role: {SessionManager.CurrentUser.RoleName}";
        }
        TxtServerBadge.Text = $"API Online";

        Navigate(NavDashboard, "Dashboard", "Real-time overview of your inventory", new DashboardView());
        _ = RefreshUnreadCountAsync();
    }

    private void Navigate(Button? activeButton, string title, string subtitle, UserControl view)
    {
        foreach (var btn in new[] { NavDashboard, NavProducts, NavInventory, NavPurchasing, NavClosing, NavBranches })
        {
            btn.Background = _inactiveNavBrush;
            btn.Foreground = _inactiveTextBrush;
        }

        if (activeButton is not null)
        {
            activeButton.Background = _activeNavBrush;
            activeButton.Foreground = _activeTextBrush;
        }

        TxtPageTitle.Text = title;
        TxtPageSubtitle.Text = subtitle;
        MainContent.Content = view;
        _ = RefreshUnreadCountAsync();
    }

    private async Task RefreshUnreadCountAsync()
    {
        try
        {
            var data = await _api.GetAsync<JsonElement>("api/v1/notifications/unread-count");
            if (data.ValueKind == JsonValueKind.Object && data.TryGetProperty("unreadCount", out var prop))
            {
                var count = prop.GetInt32();
                BtnAlerts.Content = count > 0 ? $"Alerts ({count})" : "Alerts";
                BtnAlerts.Foreground = count > 0
                    ? new SolidColorBrush(Color.FromRgb(220, 38, 38))
                    : new SolidColorBrush(Color.FromRgb(51, 65, 85));
            }
        }
        catch
        {
            // Keep UI quiet on background badge poll errors
        }
    }

    private void NavDashboard_Click(object sender, RoutedEventArgs e)
        => Navigate(NavDashboard, "Dashboard", "Real-time overview of your inventory", new DashboardView());

    private void NavProducts_Click(object sender, RoutedEventArgs e)
        => Navigate(NavProducts, "Products", "Search, add, update, and manage catalog items", new ProductsView());

    private void NavInventory_Click(object sender, RoutedEventArgs e)
        => Navigate(NavInventory, "Inventory", "Stock balances, low-stock filter, movements, and history", new InventoryView());

    private void NavPurchasing_Click(object sender, RoutedEventArgs e)
        => Navigate(NavPurchasing, "Purchasing", "Create & receive purchase orders and manage suppliers", new PurchasingView());

    private void NavClosing_Click(object sender, RoutedEventArgs e)
        => Navigate(NavClosing, "Month-End Closing", "Close monthly periods, lock movements, and review snapshots", new ClosingView());

    private void NavBranches_Click(object sender, RoutedEventArgs e)
        => Navigate(NavBranches, "Branches", "Manage office and warehouse branch locations", new BranchesView());

    private void BtnAlerts_Click(object sender, RoutedEventArgs e)
        => Navigate(null, "Alerts & Notifications", "Low-stock warnings and system messages", new NotificationsView());

    private void BtnLogout_Click(object sender, RoutedEventArgs e)
    {
        SessionManager.Clear();
        var login = new LoginWindow();
        login.Show();
        Close();
    }
}
