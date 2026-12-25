using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class PurchasingView : UserControl
{
    private readonly ApiClient _api = new();

    public PurchasingView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            var suppliers = await _api.GetAsync<PagedResult<SupplierDto>>("api/v1/suppliers?page=1&pageSize=100");
            GridSuppliers.ItemsSource = suppliers?.Items ?? new List<SupplierDto>();

            var orders = await _api.GetAsync<PagedResult<PurchaseOrderDto>>("api/v1/purchase-orders?page=1&pageSize=100");
            GridOrders.ItemsSource = orders?.Items ?? new List<PurchaseOrderDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Purchasing Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnAddSupplier_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtCode.Text) || string.IsNullOrWhiteSpace(TxtName.Text))
        {
            MessageBox.Show("Code and Name are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _api.PostAsync<SupplierDto>("api/v1/suppliers", new CreateSupplierRequest
            {
                Code = TxtCode.Text.Trim(),
                Name = TxtName.Text.Trim(),
                ContactName = TxtContact.Text.Trim(),
                Phone = TxtPhone.Text.Trim()
            });

            TxtCode.Clear();
            TxtName.Clear();
            TxtContact.Clear();
            TxtPhone.Clear();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Create Supplier Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
