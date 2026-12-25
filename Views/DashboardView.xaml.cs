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
        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadDataAsync();

    private async Task LoadDataAsync()
    {
        try
        {
            var summary = await _api.GetAsync<DashboardSummaryDto>("api/v1/dashboard/summary");
            if (summary is null) return;

            TxtBranches.Text = summary.TotalBranches.ToString();
            TxtProducts.Text = summary.TotalProducts.ToString();
            TxtLowStock.Text = summary.LowStockCount.ToString();
            TxtInventoryValue.Text = $"${summary.TotalInventoryValue:N2}";
            TxtPendingPos.Text = summary.PendingPurchaseOrders.ToString();
            TxtSuppliers.Text = summary.TotalSuppliers.ToString();
            TxtCustomers.Text = summary.TotalCustomers.ToString();
            TxtUnreadAlerts.Text = summary.UnreadNotifications.ToString();
            GridMovements.ItemsSource = summary.RecentMovements;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Dashboard Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
