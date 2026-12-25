using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class InventoryView : UserControl
{
    private readonly ApiClient _api = new();
    private List<BranchDto> _branches = new();
    private List<ProductDto> _products = new();
    private List<StockBalanceDto> _currentBalances = new();
    private List<StockMovementDto> _currentMovements = new();

    public InventoryView()
    {
        InitializeComponent();
        DpFromDate.SelectedDate = DateTime.Today.AddDays(-30);
        DpToDate.SelectedDate = DateTime.Today;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();
    private async void BtnSearch_Click(object sender, RoutedEventArgs e) => await LoadBalancesAsync();
    private async void ChkLowStock_Changed(object sender, RoutedEventArgs e) => await LoadBalancesAsync();
    private async void BtnFilterMovements_Click(object sender, RoutedEventArgs e) => await LoadMovementsAsync();

    private async void TxtSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await LoadBalancesAsync();
    }

    private async void TxtFilterSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await LoadMovementsAsync();
    }

    private async Task LoadAsync()
    {
        Skeleton.Show();
        try
        {
            _branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active") ?? new List<BranchDto>();
            CmbFromBranch.ItemsSource = _branches;
            CmbToBranch.ItemsSource = _branches;

            var filterBranches = new List<BranchDto> { new() { Id = Guid.Empty, Name = "All Branches" } };
            filterBranches.AddRange(_branches);
            CmbFilterBranch.ItemsSource = filterBranches;
            if (CmbFilterBranch.SelectedIndex < 0) CmbFilterBranch.SelectedIndex = 0;

            if (CmbFromBranch.SelectedIndex < 0 && _branches.Count > 0) CmbFromBranch.SelectedIndex = 0;
            if (CmbToBranch.SelectedIndex < 0 && _branches.Count > 1) CmbToBranch.SelectedIndex = 1;
            else if (CmbToBranch.SelectedIndex < 0 && _branches.Count > 0) CmbToBranch.SelectedIndex = 0;

            var products = await _api.GetAsync<PagedResult<ProductDto>>("api/v1/products?page=1&pageSize=200");
            _products = products?.Items ?? new List<ProductDto>();
            CmbTransferProduct.ItemsSource = _products;
            if (CmbTransferProduct.SelectedIndex < 0 && _products.Count > 0) CmbTransferProduct.SelectedIndex = 0;

            await LoadBalancesAsync();
            await LoadMovementsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Inventory Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Skeleton.Hide();
        }
    }

    private async void BtnOpenMovementModal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new RecordMovementDialog(_branches, _products) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadBalancesAsync();
            await LoadMovementsAsync();
            MessageBox.Show("Stock movement recorded!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async Task LoadBalancesAsync()
    {
        try
        {
            var query = "api/v1/inventory/balances?page=1&pageSize=200";
            if (!string.IsNullOrWhiteSpace(TxtSearch.Text))
                query += $"&search={Uri.EscapeDataString(TxtSearch.Text.Trim())}";
            if (ChkLowStock.IsChecked == true)
                query += "&lowStockOnly=true";

            var balances = await _api.GetAsync<PagedResult<StockBalanceDto>>(query);
            _currentBalances = balances?.Items ?? new List<StockBalanceDto>();
            GridBalances.ItemsSource = _currentBalances;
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
            var sb = new StringBuilder("api/v1/inventory/movements?page=1&pageSize=500");

            if (DpFromDate.SelectedDate.HasValue)
                sb.Append($"&fromDate={DpFromDate.SelectedDate.Value.AddDays(-1):yyyy-MM-dd}T00:00:00Z");

            if (DpToDate.SelectedDate.HasValue)
                sb.Append($"&toDate={DpToDate.SelectedDate.Value.AddDays(1):yyyy-MM-dd}T23:59:59Z");

            if (CmbFilterBranch.SelectedValue is Guid branchId && branchId != Guid.Empty)
                sb.Append($"&branchId={branchId}");

            var typeStr = (CmbFilterType.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (!string.IsNullOrWhiteSpace(typeStr) && typeStr != "All")
                sb.Append($"&movementType={typeStr}");

            if (!string.IsNullOrWhiteSpace(TxtFilterSearch.Text))
                sb.Append($"&search={Uri.EscapeDataString(TxtFilterSearch.Text.Trim())}");

            var movements = await _api.GetAsync<PagedResult<StockMovementDto>>(sb.ToString());
            _currentMovements = movements?.Items ?? new List<StockMovementDto>();
            GridMovements.ItemsSource = _currentMovements;

            var totalIn = _currentMovements.Where(m => m.MovementType is "In" or "TransferIn").Sum(m => m.Quantity);
            var totalOut = _currentMovements.Where(m => m.MovementType is "Out" or "TransferOut").Sum(m => m.Quantity);
            var netAdjust = _currentMovements.Where(m => m.MovementType == "Adjust").Sum(m => m.QuantityAfter - m.QuantityBefore);
            var net = totalIn - totalOut + netAdjust;

            TxtTotalIn.Text = $"+{totalIn:0.##}";
            TxtTotalOut.Text = $"-{totalOut:0.##}";
            TxtNetChange.Text = net >= 0 ? $"+{net:0.##}" : $"{net:0.##}";
            TxtTxCount.Text = _currentMovements.Count.ToString();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Movements Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnTransfer_Click(object sender, RoutedEventArgs e)
    {
        if (CmbFromBranch.SelectedValue is not Guid fromBranchId ||
            CmbToBranch.SelectedValue is not Guid toBranchId ||
            CmbTransferProduct.SelectedValue is not Guid productId)
        {
            MessageBox.Show("Select From Branch, To Branch, and Product.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (fromBranchId == toBranchId)
        {
            MessageBox.Show("Source and destination branches must be different.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(TxtTransferQty.Text, out var qty) || qty <= 0)
        {
            MessageBox.Show("Quantity must be greater than 0.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _api.PostAsync<object>("api/v1/inventory/transfers", new TransferStockRequest
            {
                FromBranchId = fromBranchId,
                ToBranchId = toBranchId,
                ProductId = productId,
                Quantity = qty,
                ReferenceNo = TxtTransferRef.Text.Trim(),
                Notes = TxtTransferNotes.Text.Trim()
            });

            TxtTransferRef.Clear();
            TxtTransferNotes.Clear();
            await LoadBalancesAsync();
            await LoadMovementsAsync();
            MessageBox.Show("Stock transferred successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Transfer Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static readonly string[] BalanceHeaders = { "Branch", "SKU", "Product", "On Hand", "Reorder", "Low Stock", "Updated" };
    private List<string[]> BalanceRows() => _currentBalances
        .Select(b => new[] { b.BranchName, b.ProductSku, b.ProductName, $"{b.QuantityOnHand:0.##}", $"{b.ReorderLevel:0.##}", b.IsLowStock ? "Yes" : "No", b.UpdatedAt.ToString("yyyy-MM-dd HH:mm") })
        .ToList();

    private static readonly string[] MovementHeaders = { "Date", "Branch", "SKU", "Product", "Type", "Qty", "Before", "After", "By User", "Ref #", "Notes" };
    private List<string[]> MovementRows() => _currentMovements
        .Select(m => new[] { m.CreatedAt.ToString("yyyy-MM-dd HH:mm"), m.BranchName, m.ProductSku, m.ProductName, m.MovementType, $"{m.Quantity:0.##}", $"{m.QuantityBefore:0.##}", $"{m.QuantityAfter:0.##}", m.CreatedByName ?? "", m.ReferenceNo ?? "", m.Notes ?? "" })
        .ToList();

    private void BtnExportBalancesExcel_Click(object sender, RoutedEventArgs e)
        => ExportService.ExportToExcel("Stock Balances", BalanceHeaders, BalanceRows(), $"stock-balances-{DateTime.Now:yyyyMMdd}");

    private void BtnExportBalancesWord_Click(object sender, RoutedEventArgs e)
        => ExportService.ExportToWord("Stock Balances", BalanceHeaders, BalanceRows(), $"stock-balances-{DateTime.Now:yyyyMMdd}");

    private void BtnExportMovementsExcel_Click(object sender, RoutedEventArgs e)
        => ExportService.ExportToExcel("Stock Movements", MovementHeaders, MovementRows(), $"stock-movements-{DateTime.Now:yyyyMMdd}");

    private void BtnExportMovementsWord_Click(object sender, RoutedEventArgs e)
        => ExportService.ExportToWord("Stock Movements", MovementHeaders, MovementRows(), $"stock-movements-{DateTime.Now:yyyyMMdd}");
}
