using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class ReportsView : UserControl
{
    private readonly ApiClient _api = new();
    private List<StockValuationItemDto> _valuationItems = new();
    private List<LowStockReportItemDto> _lowStockItems = new();

    public ReportsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            var val = await _api.GetAsync<StockValuationReportDto>("api/v1/reports/stock-valuation");
            if (val is not null)
            {
                TxtSkuCount.Text = val.TotalSkuEntries.ToString();
                TxtCostTotal.Text = $"${val.GrandTotalCostValue:N2}";
                TxtRetailTotal.Text = $"${val.GrandTotalRetailValue:N2}";
                _valuationItems = val.Items;
                GridValuation.ItemsSource = _valuationItems;
            }

            var low = await _api.GetAsync<List<LowStockReportItemDto>>("api/v1/reports/low-stock");
            _lowStockItems = low ?? new List<LowStockReportItemDto>();
            GridLowStock.ItemsSource = _lowStockItems;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Reports Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnExportValuation_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "CSV Files (*.csv)|*.csv", FileName = $"stock-valuation-{DateTime.Now:yyyyMMdd}.csv" };
        if (dialog.ShowDialog() != true) return;
        var sb = new StringBuilder("Branch,SKU,Product,Qty,CostPrice,SellingPrice,TotalCost,TotalRetail\n");
        foreach (var i in _valuationItems)
            sb.AppendLine($"\"{i.BranchName}\",\"{i.Sku}\",\"{i.ProductName}\",{i.QuantityOnHand},{i.CostPrice},{i.SellingPrice},{i.TotalCostValue},{i.TotalRetailValue}");
        File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show("Valuation report exported!", "Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnExportLowStock_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "CSV Files (*.csv)|*.csv", FileName = $"low-stock-{DateTime.Now:yyyyMMdd}.csv" };
        if (dialog.ShowDialog() != true) return;
        var sb = new StringBuilder("Branch,SKU,Product,OnHand,ReorderLevel,Deficit\n");
        foreach (var i in _lowStockItems)
            sb.AppendLine($"\"{i.BranchName}\",\"{i.Sku}\",\"{i.ProductName}\",{i.QuantityOnHand},{i.ReorderLevel},{i.Deficit}");
        File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show("Low stock report exported!", "Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
