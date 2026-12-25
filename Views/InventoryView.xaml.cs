using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class InventoryView : UserControl
{
    private readonly ApiClient _api = new();

    public InventoryView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();
    private async void BtnSearch_Click(object sender, RoutedEventArgs e) => await LoadBalancesAsync();
    private async void ChkLowStock_Changed(object sender, RoutedEventArgs e) => await LoadBalancesAsync();

    private async void TxtSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await LoadBalancesAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active");
            CmbBranch.ItemsSource = branches;
            if (CmbBranch.SelectedIndex < 0 && branches?.Count > 0) CmbBranch.SelectedIndex = 0;

            var products = await _api.GetAsync<PagedResult<ProductDto>>("api/v1/products?page=1&pageSize=100");
            CmbProduct.ItemsSource = products?.Items;
            if (CmbProduct.SelectedIndex < 0 && products?.Items.Count > 0) CmbProduct.SelectedIndex = 0;

            await LoadBalancesAsync();
            await LoadMovementsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Inventory Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadBalancesAsync()
    {
        try
        {
            var query = "api/v1/inventory/balances?page=1&pageSize=100";
            if (!string.IsNullOrWhiteSpace(TxtSearch.Text))
                query += $"&search={Uri.EscapeDataString(TxtSearch.Text.Trim())}";
            if (ChkLowStock.IsChecked == true)
                query += "&lowStockOnly=true";

            var balances = await _api.GetAsync<PagedResult<StockBalanceDto>>(query);
            GridBalances.ItemsSource = balances?.Items ?? new List<StockBalanceDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Balances Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadMovementsAsync()
    {
        try
        {
            var movements = await _api.GetAsync<PagedResult<StockMovementDto>>("api/v1/inventory/movements?page=1&pageSize=100");
            GridMovements.ItemsSource = movements?.Items ?? new List<StockMovementDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Movements Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnRecord_Click(object sender, RoutedEventArgs e)
    {
        if (CmbBranch.SelectedValue is not Guid branchId || CmbProduct.SelectedValue is not Guid productId)
        {
            MessageBox.Show("Select a Branch and Product first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(TxtQty.Text, out var qty) || qty <= 0)
        {
            MessageBox.Show("Quantity must be greater than 0.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var type = (CmbType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "In";

        try
        {
            await _api.PostAsync<object>("api/v1/inventory/movements", new RecordStockMovementRequest
            {
                BranchId = branchId,
                ProductId = productId,
                MovementType = type,
                Quantity = qty,
                ReferenceNo = TxtRef.Text.Trim()
            });

            TxtRef.Clear();
            await LoadBalancesAsync();
            await LoadMovementsAsync();
            MessageBox.Show("Stock movement recorded.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Movement Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
