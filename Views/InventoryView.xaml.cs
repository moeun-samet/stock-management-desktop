using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class InventoryView : UserControl
{
    private readonly ApiClient _api = new();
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
        try
        {
            var branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active") ?? new List<BranchDto>();
            CmbBranch.ItemsSource = branches;
            CmbFromBranch.ItemsSource = branches;
            CmbToBranch.ItemsSource = branches;

            var filterBranches = new List<BranchDto> { new() { Id = Guid.Empty, Name = "All Branches" } };
            filterBranches.AddRange(branches);
            CmbFilterBranch.ItemsSource = filterBranches;
            if (CmbFilterBranch.SelectedIndex < 0) CmbFilterBranch.SelectedIndex = 0;

            if (CmbBranch.SelectedIndex < 0 && branches.Count > 0) CmbBranch.SelectedIndex = 0;
            if (CmbFromBranch.SelectedIndex < 0 && branches.Count > 0) CmbFromBranch.SelectedIndex = 0;
            if (CmbToBranch.SelectedIndex < 0 && branches.Count > 1) CmbToBranch.SelectedIndex = 1;
            else if (CmbToBranch.SelectedIndex < 0 && branches.Count > 0) CmbToBranch.SelectedIndex = 0;

            var products = await _api.GetAsync<PagedResult<ProductDto>>("api/v1/products?page=1&pageSize=200");
            var prodItems = products?.Items ?? new List<ProductDto>();
            CmbProduct.ItemsSource = prodItems;
            CmbTransferProduct.ItemsSource = prodItems;
            if (CmbProduct.SelectedIndex < 0 && prodItems.Count > 0) CmbProduct.SelectedIndex = 0;
            if (CmbTransferProduct.SelectedIndex < 0 && prodItems.Count > 0) CmbTransferProduct.SelectedIndex = 0;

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
                sb.Append($"&fromDate={DpFromDate.SelectedDate.Value:yyyy-MM-dd}T00:00:00Z");

            if (DpToDate.SelectedDate.HasValue)
                sb.Append($"&toDate={DpToDate.SelectedDate.Value:yyyy-MM-dd}T23:59:59Z");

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

            var totalIn = _currentMovements
                .Where(m => m.MovementType is "In" or "TransferIn")
                .Sum(m => m.Quantity);
            var totalOut = _currentMovements
                .Where(m => m.MovementType is "Out" or "TransferOut")
                .Sum(m => m.Quantity);
            var netAdjust = _currentMovements
                .Where(m => m.MovementType == "Adjust")
                .Sum(m => m.QuantityAfter - m.QuantityBefore);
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
                ReferenceNo = TxtRef.Text.Trim(),
                Notes = TxtNotes.Text.Trim()
            });

            TxtRef.Clear();
            TxtNotes.Clear();
            await LoadBalancesAsync();
            await LoadMovementsAsync();
            MessageBox.Show("Stock movement recorded.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Movement Error", MessageBoxButton.OK, MessageBoxImage.Error);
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

    private void BtnExportBalancesCsv_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "CSV Files (*.csv)|*.csv",
            FileName = $"stock-balances-{DateTime.Now:yyyyMMdd}.csv"
        };
        if (dialog.ShowDialog() != true) return;

        var sb = new StringBuilder();
        sb.AppendLine("Branch,SKU,Product,OnHand,ReorderLevel,IsLowStock,UpdatedAt");
        foreach (var b in _currentBalances)
        {
            sb.AppendLine($"{Csv(b.BranchName)},{Csv(b.ProductSku)},{Csv(b.ProductName)},{b.QuantityOnHand},{b.ReorderLevel},{b.IsLowStock},{b.UpdatedAt:yyyy-MM-dd HH:mm}");
        }
        File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show($"Exported {_currentBalances.Count} rows to CSV.", "Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnExportMovementsCsv_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "CSV Files (*.csv)|*.csv",
            FileName = $"stock-movements-{DateTime.Now:yyyyMMdd}.csv"
        };
        if (dialog.ShowDialog() != true) return;

        var sb = new StringBuilder();
        sb.AppendLine("Date,Branch,SKU,Product,Type,Quantity,Before,After,ByUser,ReferenceNo,Notes");
        foreach (var m in _currentMovements)
        {
            sb.AppendLine($"{m.CreatedAt:yyyy-MM-dd HH:mm},{Csv(m.BranchName)},{Csv(m.ProductSku)},{Csv(m.ProductName)},{Csv(m.MovementType)},{m.Quantity},{m.QuantityBefore},{m.QuantityAfter},{Csv(m.CreatedByName)},{Csv(m.ReferenceNo)},{Csv(m.Notes)}");
        }
        File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show($"Exported {_currentMovements.Count} movements to CSV.", "Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }
}
