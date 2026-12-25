using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class DashboardView : UserControl
{
    private readonly ApiClient _api = new();

    public DashboardView()
    {
        InitializeComponent();

        var hour = DateTime.Now.Hour;
        var salutation = hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening";
        var name = SessionManager.CurrentUser?.FullName ?? "Admin";
        TxtGreeting.Text = $"{salutation}, {name}";

        BtnQuickSales.IsEnabled = SessionManager.HasPermission("sales.view") || SessionManager.HasPermission("sales.manage");
        BtnQuickPurchasing.IsEnabled = SessionManager.HasPermission("purchasing.view") || SessionManager.HasPermission("purchasing.manage");
        BtnQuickInventory.IsEnabled = SessionManager.HasPermission("inventory.view") || SessionManager.HasPermission("inventory.manage");
        BtnQuickStockCount.IsEnabled = SessionManager.HasPermission("stockcount.view") || SessionManager.HasPermission("stockcount.manage");

        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadDataAsync();

    private void QuickSales_Click(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.NavigateTo("sales");
    private void QuickPurchasing_Click(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.NavigateTo("purchasing");
    private void QuickInventory_Click(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.NavigateTo("inventory");
    private void QuickStockCount_Click(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.NavigateTo("stockcount");

    private async Task LoadDataAsync()
    {
        Skeleton.Show();
        try
        {
            var summary = await _api.GetAsync<DashboardSummaryDto>("api/v1/dashboard/summary");
            if (summary is null) return;

            TxtInventoryValue.Text = $"${summary.TotalInventoryValue:N2}";
            TxtBranchesSub.Text = $"{summary.TotalBranches} active branch(es)";
            TxtProducts.Text = summary.TotalProducts.ToString();
            TxtSuppliersSub.Text = $"{summary.TotalSuppliers} supplier(s)";
            TxtLowStock.Text = summary.LowStockCount.ToString();
            TxtAlertsSub.Text = $"{summary.UnreadNotifications} unread alert(s)";
            TxtPendingPos.Text = summary.PendingPurchaseOrders.ToString();
            TxtCustomersSub.Text = $"{summary.TotalCustomers} customer(s) saved";
            GridMovements.ItemsSource = summary.RecentMovements;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Dashboard Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Skeleton.Hide();
        }
    }
}
