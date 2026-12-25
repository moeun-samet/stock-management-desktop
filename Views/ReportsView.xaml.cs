using System.Windows;
using System.Windows.Controls;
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
        Skeleton.Show();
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
        finally
        {
            Skeleton.Hide();
        }
    }

    private static readonly string[] ValuationHeaders = { "Branch", "SKU", "Product", "Qty", "Cost ($)", "Retail ($)", "Total Cost ($)", "Total Retail ($)" };
    private List<string[]> ValuationRows() => _valuationItems
        .Select(i => new[] { i.BranchName, i.Sku, i.ProductName, $"{i.QuantityOnHand:0.##}", $"{i.CostPrice:0.00}", $"{i.SellingPrice:0.00}", $"{i.TotalCostValue:0.00}", $"{i.TotalRetailValue:0.00}" })
        .ToList();

    private static readonly string[] LowStockHeaders = { "Branch", "SKU", "Product", "On Hand", "Reorder Level", "Deficit" };
    private List<string[]> LowStockRows() => _lowStockItems
        .Select(i => new[] { i.BranchName, i.Sku, i.ProductName, $"{i.QuantityOnHand:0.##}", $"{i.ReorderLevel:0.##}", $"{i.Deficit:0.##}" })
        .ToList();

    private void BtnExportValuationExcel_Click(object sender, RoutedEventArgs e)
        => ExportService.ExportToExcel("Stock Valuation Report", ValuationHeaders, ValuationRows(), $"stock-valuation-{DateTime.Now:yyyyMMdd}");

    private void BtnExportValuationWord_Click(object sender, RoutedEventArgs e)
        => ExportService.ExportToWord("Stock Valuation Report", ValuationHeaders, ValuationRows(), $"stock-valuation-{DateTime.Now:yyyyMMdd}");

    private void BtnExportLowStockExcel_Click(object sender, RoutedEventArgs e)
        => ExportService.ExportToExcel("Low Stock Report", LowStockHeaders, LowStockRows(), $"low-stock-{DateTime.Now:yyyyMMdd}");

    private void BtnExportLowStockWord_Click(object sender, RoutedEventArgs e)
        => ExportService.ExportToWord("Low Stock Report", LowStockHeaders, LowStockRows(), $"low-stock-{DateTime.Now:yyyyMMdd}");
}
