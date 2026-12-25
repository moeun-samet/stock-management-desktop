using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class PurchasingView : UserControl
{
    private readonly ApiClient _api = new();
    private List<SupplierDto> _suppliers = new();
    private List<BranchDto> _branches = new();
    private List<ProductDto> _products = new();

    public PurchasingView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();
    private void BtnRowMenu_Click(object sender, RoutedEventArgs e) => RowMenuHelper.OpenRowMenu(sender);

    private async Task LoadAsync()
    {
        Skeleton.Show();
        try
        {
            var suppliers = await _api.GetAsync<PagedResult<SupplierDto>>("api/v1/suppliers?page=1&pageSize=200");
            _suppliers = suppliers?.Items ?? new List<SupplierDto>();
            GridSuppliers.ItemsSource = _suppliers;

            _branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active") ?? new List<BranchDto>();

            var products = await _api.GetAsync<PagedResult<ProductDto>>("api/v1/products?page=1&pageSize=200");
            _products = products?.Items ?? new List<ProductDto>();

            var orders = await _api.GetAsync<PagedResult<PurchaseOrderDto>>("api/v1/purchase-orders?page=1&pageSize=100");
            GridOrders.ItemsSource = orders?.Items ?? new List<PurchaseOrderDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Purchasing Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Skeleton.Hide();
        }
    }

    private async void BtnOpenPoModal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreatePurchaseOrderDialog(_suppliers, _branches, _products) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show("Purchase Order created!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void MenuViewPo_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is PurchaseOrderDto po) ShowPoDetails(po);
    }

    private void GridOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (GridOrders.SelectedItem is PurchaseOrderDto po) ShowPoDetails(po);
    }

    private static void ShowPoDetails(PurchaseOrderDto po)
    {
        var lines = string.Join("\n", po.Items.Select(i => $"• {i.ProductSku} — {i.ProductName}: {i.Quantity} × ${i.UnitCost:N2} = ${i.LineTotal:N2}"));
        MessageBox.Show(
            $"Order: {po.OrderNumber}\nSupplier: {po.SupplierName}\nBranch: {po.BranchName}\nStatus: {po.Status}\nTotal: ${po.TotalAmount:N2}\n\nItems:\n{lines}",
            "Purchase Order Details",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private async void MenuReceivePo_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not PurchaseOrderDto po) return;
        if (MessageBox.Show($"Receive '{po.OrderNumber}' ({po.Items.Count} item(s)) and stock them in atomically?", "Confirm Receive", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        try
        {
            await _api.PostAsync<PurchaseOrderDto>($"api/v1/purchase-orders/{po.Id}/receive", new { });
            await LoadAsync();
            MessageBox.Show($"PO '{po.OrderNumber}' received and stock updated!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Receive PO Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void MenuCancelPo_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not PurchaseOrderDto po) return;
        if (MessageBox.Show($"Cancel Purchase Order '{po.OrderNumber}'?", "Confirm Cancel", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        try
        {
            await _api.PostAsync<PurchaseOrderDto>($"api/v1/purchase-orders/{po.Id}/cancel", new { });
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Cancel PO Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnOpenSupplierModal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateSupplierDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show("Supplier added!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void MenuEditSupplier_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is SupplierDto supplier)
            await EditSupplierAsync(supplier);
    }

    private async void GridSuppliers_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (GridSuppliers.SelectedItem is SupplierDto supplier)
            await EditSupplierAsync(supplier);
    }

    private async Task EditSupplierAsync(SupplierDto supplier)
    {
        var dialog = new CreateSupplierDialog(supplier) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show("Supplier updated!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void MenuDeleteSupplier_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not SupplierDto supplier) return;
        if (MessageBox.Show($"Delete supplier '{supplier.Name}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        try
        {
            await _api.DeleteAsync($"api/v1/suppliers/{supplier.Id}");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Delete Supplier Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
