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
    private readonly Brush _activeBg = new SolidColorBrush(Color.FromRgb(238, 242, 255));
    private readonly Brush _activeFg = new SolidColorBrush(Color.FromRgb(79, 70, 229));
    private readonly Brush _inactiveBg = Brushes.Transparent;
    private readonly Brush _inactiveFg = new SolidColorBrush(Color.FromRgb(100, 116, 139));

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

            NavDashboard.Visibility = SessionManager.HasPermission("dashboard.view") ? Visibility.Visible : Visibility.Collapsed;
            NavProducts.Visibility = (SessionManager.HasPermission("products.view") || SessionManager.HasPermission("products.manage")) ? Visibility.Visible : Visibility.Collapsed;
            NavInventory.Visibility = (SessionManager.HasPermission("inventory.view") || SessionManager.HasPermission("inventory.manage")) ? Visibility.Visible : Visibility.Collapsed;
            NavSales.Visibility = (SessionManager.HasPermission("sales.view") || SessionManager.HasPermission("sales.manage")) ? Visibility.Visible : Visibility.Collapsed;
            NavPurchasing.Visibility = (SessionManager.HasPermission("purchasing.view") || SessionManager.HasPermission("purchasing.manage")) ? Visibility.Visible : Visibility.Collapsed;
            NavStockCount.Visibility = (SessionManager.HasPermission("stockcount.view") || SessionManager.HasPermission("stockcount.manage")) ? Visibility.Visible : Visibility.Collapsed;
            NavReports.Visibility = SessionManager.HasPermission("reports.view") ? Visibility.Visible : Visibility.Collapsed;
            NavClosing.Visibility = SessionManager.HasPermission("closing.manage") ? Visibility.Visible : Visibility.Collapsed;
            NavUsers.Visibility = SessionManager.HasPermission("users.manage") ? Visibility.Visible : Visibility.Collapsed;
            NavBranches.Visibility = SessionManager.HasPermission("branches.manage") ? Visibility.Visible : Visibility.Collapsed;
        }

        if (NavDashboard.Visibility == Visibility.Visible) OpenDashboard();
        else if (NavProducts.Visibility == Visibility.Visible) OpenProducts();
        else if (NavInventory.Visibility == Visibility.Visible) OpenInventory();
        else if (NavSales.Visibility == Visibility.Visible) OpenSales();
        else if (NavPurchasing.Visibility == Visibility.Visible) OpenPurchasing();
        else OpenDashboard();
        _ = RefreshUnreadCountAsync();
    }

    public void NavigateTo(string key)
    {
        switch (key)
        {
            case "sales": OpenSales(); break;
            case "purchasing": OpenPurchasing(); break;
            case "inventory": OpenInventory(); break;
            case "stockcount": OpenStockCount(); break;
            case "products": OpenProducts(); break;
            default: OpenDashboard(); break;
        }
    }

    private void Navigate(Button? activeButton, UserControl view)
    {
        foreach (var btn in new[] { NavDashboard, NavProducts, NavInventory, NavSales, NavPurchasing, NavStockCount, NavReports, NavClosing, NavUsers, NavBranches })
        {
            btn.Background = _inactiveBg;
            btn.Foreground = _inactiveFg;
        }

        if (activeButton is not null)
        {
            activeButton.Background = _activeBg;
            activeButton.Foreground = _activeFg;
        }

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
                    ? new SolidColorBrush(Color.FromRgb(225, 29, 72))
                    : new SolidColorBrush(Color.FromRgb(51, 65, 85));
            }
        }
        catch { }
    }

    private void OpenDashboard() => Navigate(NavDashboard, new DashboardView());
    private void OpenProducts() => Navigate(NavProducts, new ProductsView());
    private void OpenInventory() => Navigate(NavInventory, new InventoryView());
    private void OpenSales() => Navigate(NavSales, new SalesView());
    private void OpenPurchasing() => Navigate(NavPurchasing, new PurchasingView());
    private void OpenStockCount() => Navigate(NavStockCount, new StockCountView());

    private void NavDashboard_Click(object sender, RoutedEventArgs e) => OpenDashboard();
    private void NavProducts_Click(object sender, RoutedEventArgs e) => OpenProducts();
    private void NavInventory_Click(object sender, RoutedEventArgs e) => OpenInventory();
    private void NavSales_Click(object sender, RoutedEventArgs e) => OpenSales();
    private void NavPurchasing_Click(object sender, RoutedEventArgs e) => OpenPurchasing();
    private void NavStockCount_Click(object sender, RoutedEventArgs e) => OpenStockCount();
    private void NavReports_Click(object sender, RoutedEventArgs e) => Navigate(NavReports, new ReportsView());
    private void NavClosing_Click(object sender, RoutedEventArgs e) => Navigate(NavClosing, new ClosingView());
    private void NavUsers_Click(object sender, RoutedEventArgs e) => Navigate(NavUsers, new UsersView());
    private void NavBranches_Click(object sender, RoutedEventArgs e) => Navigate(NavBranches, new BranchesView());
    private void BtnAlerts_Click(object sender, RoutedEventArgs e) => Navigate(null, new NotificationsView());

    private void BtnLogout_Click(object sender, RoutedEventArgs e)
    {
        SessionManager.Clear();
        new LoginWindow().Show();
        Close();
    }
}
