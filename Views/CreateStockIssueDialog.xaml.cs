using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class CreateStockIssueDialog : Window
{
    private readonly ApiClient _api = new();
    private readonly ObservableCollection<StockIssueItemDto> _lines = new();
    public StockIssueOrderDto? CreatedIssue { get; private set; }

    public CreateStockIssueDialog(List<CustomerDto> customers, List<BranchDto> branches, List<ProductDto> products)
    {
        InitializeComponent();
        var pickerCustomers = new List<CustomerDto> { new() { Id = Guid.Empty, Name = "Walk-in Customer" } };
        pickerCustomers.AddRange(customers);
        CmbCustomer.ItemsSource = pickerCustomers;
        CmbCustomer.SelectedIndex = 0;

        CmbBranch.ItemsSource = branches;
        CmbProduct.ItemsSource = products;
        GridLines.ItemsSource = _lines;
        if (branches.Count > 0) CmbBranch.SelectedIndex = 0;
        if (products.Count > 0) CmbProduct.SelectedIndex = 0;
    }

    private void CmbProduct_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CmbProduct.SelectedItem is ProductDto p) TxtPrice.Text = p.SellingPrice.ToString("0.##");
    }

    private void BtnAddLine_Click(object sender, RoutedEventArgs e)
    {
        if (CmbProduct.SelectedItem is not ProductDto product) return;
        if (!decimal.TryParse(TxtQty.Text, out var qty) || qty <= 0 || !decimal.TryParse(TxtPrice.Text, out var price) || price < 0)
        {
            MessageBox.Show("Enter a valid Quantity and Unit Price.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var lineTotal = qty * price;
        var lineCost = qty * product.CostPrice;
        _lines.Add(new StockIssueItemDto
        {
            ProductId = product.Id,
            ProductSku = product.Sku,
            ProductName = product.Name,
            Quantity = qty,
            UnitCost = product.CostPrice,
            UnitPrice = price,
            LineTotal = lineTotal,
            LineProfit = lineTotal - lineCost
        });
        UpdateTotals();
    }

    private void BtnRemoveLine_Click(object sender, RoutedEventArgs e)
    {
        if (GridLines.SelectedItem is StockIssueItemDto item)
        {
            _lines.Remove(item);
            UpdateTotals();
        }
    }

    private void UpdateTotals()
        => TxtTotals.Text = $"Total: ${_lines.Sum(l => l.LineTotal):N2} | Profit: ${_lines.Sum(l => l.LineProfit):N2}";

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private async void BtnSubmit_Click(object sender, RoutedEventArgs e)
    {
        if (CmbBranch.SelectedValue is not Guid branchId) return;
        if (_lines.Count == 0)
        {
            MessageBox.Show("Add at least 1 product line.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Guid? customerId = CmbCustomer.SelectedValue is Guid cid && cid != Guid.Empty ? cid : null;

        try
        {
            BtnSubmit.IsEnabled = false;
            CreatedIssue = await _api.PostAsync<StockIssueOrderDto>("api/v1/stock-issues", new CreateStockIssueRequest
            {
                CustomerId = customerId,
                BranchId = branchId,
                CompleteImmediately = true,
                Items = _lines.Select(l => new CreateStockIssueItemRequest { ProductId = l.ProductId, Quantity = l.Quantity, UnitPrice = l.UnitPrice }).ToList()
            });
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Issue Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnSubmit.IsEnabled = true;
        }
    }
}
