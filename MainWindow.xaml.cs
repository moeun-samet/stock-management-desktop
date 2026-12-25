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
            TxtUserRole.Text = SessionManager.CurrentUser.RoleName;
            TxtUserInitial.Text = string.IsNullOrWhiteSpace(SessionManager.CurrentUser.FullName)
                ? "U"
                : SessionManager.CurrentUser.FullName[..1].ToUpperInvariant();
            var isAdminOrManager = SessionManager.CurrentUser.RoleName is "Admin" or "Manager";
            if (!isAdminOrManager)
            {
                LblAdmin.Visibility = Visibility.Collapsed;
                NavClosing.Visibility = Visibility.Collapsed;
                NavUsers.Visibility = Visibility.Collapsed;
                NavReports.Visibility = Visibility.Collapsed;
            }
        }
        TxtServerBadge.Text = $"API Online";

        Navigate(NavDashboard, "Dashboard", "Real-time overview of your inventory", new DashboardView());
        _ = RefreshUnreadCountAsync();
    }

    private void Navigate(Button? activeButton, string title, string subtitle, UserControl view)
    {
        foreach (var btn in new[] { NavDashboard, NavProducts, NavInventory, NavSales, NavPurchasing, NavStockCount, NavReports, NavClosing, NavUsers, NavBranches })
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
                TxtAlertsLabel.Text = count > 0 ? $"Alerts ({count})" : "Alerts";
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

    private void NavSales_Click(object sender, RoutedEventArgs e)
        => Navigate(NavSales, "Sales & Stock Issue", "Multi-item stock issue orders, customers, profit, and void reversals", new SalesView());

    private void NavPurchasing_Click(object sender, RoutedEventArgs e)
        => Navigate(NavPurchasing, "Purchasing", "Create & receive purchase orders and manage suppliers", new PurchasingView());

    private void NavStockCount_Click(object sender, RoutedEventArgs e)
        => Navigate(NavStockCount, "Physical Stock Count", "Count shelves, check variances, and approve adjustments", new StockCountView());

    private void NavReports_Click(object sender, RoutedEventArgs e)
        => Navigate(NavReports, "Reports", "Stock valuation and low-stock reports with CSV export", new ReportsView());

    private void NavClosing_Click(object sender, RoutedEventArgs e)
        => Navigate(NavClosing, "Month-End Closing", "Close monthly periods, lock movements, and review snapshots", new ClosingView());

    private void NavUsers_Click(object sender, RoutedEventArgs e)
        => Navigate(NavUsers, "Users & Roles", "Manage staff accounts, roles, and branch assignments", new UsersView());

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
