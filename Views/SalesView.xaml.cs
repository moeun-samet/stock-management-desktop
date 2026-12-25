using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class SalesView : UserControl
{
    private readonly ApiClient _api = new();
    private readonly ObservableCollection<StockIssueItemDto> _draftLines = new();

    public SalesView()
    {
        InitializeComponent();
        GridDraftLines.ItemsSource = _draftLines;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private void CmbProduct_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CmbProduct.SelectedItem is ProductDto p)
        {
            TxtPrice.Text = p.SellingPrice.ToString("0.##");
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            var customers = await _api.GetAsync<PagedResult<CustomerDto>>("api/v1/customers?page=1&pageSize=200");
            var custList = customers?.Items ?? new List<CustomerDto>();
            GridCustomers.ItemsSource = custList;

            var pickerCustomers = new List<CustomerDto> { new() { Id = Guid.Empty, Name = "Walk-in Customer" } };
            pickerCustomers.AddRange(custList);
            CmbCustomer.ItemsSource = pickerCustomers;
            if (CmbCustomer.SelectedIndex < 0) CmbCustomer.SelectedIndex = 0;

            var branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active");
            CmbBranch.ItemsSource = branches;
            if (CmbBranch.SelectedIndex < 0 && branches?.Count > 0) CmbBranch.SelectedIndex = 0;

            var products = await _api.GetAsync<PagedResult<ProductDto>>("api/v1/products?page=1&pageSize=200");
            CmbProduct.ItemsSource = products?.Items;
            if (CmbProduct.SelectedIndex < 0 && products?.Items.Count > 0) CmbProduct.SelectedIndex = 0;

            var issues = await _api.GetAsync<PagedResult<StockIssueOrderDto>>("api/v1/stock-issues?page=1&pageSize=100");
            GridIssues.ItemsSource = issues?.Items ?? new List<StockIssueOrderDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Sales Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnAddLine_Click(object sender, RoutedEventArgs e)
    {
        if (CmbProduct.SelectedItem is not ProductDto product) return;

        if (!decimal.TryParse(TxtQty.Text, out var qty) || qty <= 0 ||
            !decimal.TryParse(TxtPrice.Text, out var price) || price < 0)
        {
            MessageBox.Show("Enter a valid Quantity and Unit Price.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var lineTotal = qty * price;
        var lineCost = qty * product.CostPrice;

        _draftLines.Add(new StockIssueItemDto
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
        if (GridDraftLines.SelectedItem is StockIssueItemDto item)
        {
            _draftLines.Remove(item);
            UpdateTotals();
        }
    }

    private void BtnClearDraft_Click(object sender, RoutedEventArgs e)
    {
        _draftLines.Clear();
        UpdateTotals();
    }

    private void UpdateTotals()
    {
        var total = _draftLines.Sum(l => l.LineTotal);
        var profit = _draftLines.Sum(l => l.LineProfit);
        TxtIssueGrandTotal.Text = $"Total: ${total:N2} | Est. Profit: ${profit:N2}";
    }

    private async void BtnCompleteNow_Click(object sender, RoutedEventArgs e)
    {
        if (CmbBranch.SelectedValue is not Guid branchId)
        {
            MessageBox.Show("Select a Branch.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_draftLines.Count == 0)
        {
            MessageBox.Show("Add at least 1 product line first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Guid? customerId = CmbCustomer.SelectedValue is Guid cid && cid != Guid.Empty ? cid : null;

        try
        {
            var created = await _api.PostAsync<StockIssueOrderDto>("api/v1/stock-issues", new CreateStockIssueRequest
            {
                CustomerId = customerId,
                BranchId = branchId,
                CompleteImmediately = true,
                Items = _draftLines.Select(l => new CreateStockIssueItemRequest
                {
                    ProductId = l.ProductId,
                    Quantity = l.Quantity,
                    UnitPrice = l.UnitPrice
                }).ToList()
            });

            _draftLines.Clear();
            UpdateTotals();
            await LoadAsync();
            MessageBox.Show($"Issue '{created?.IssueNumber}' completed! Stock deducted and profit recorded.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Issue Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnVoid_Click(object sender, RoutedEventArgs e)
    {
        if (GridIssues.SelectedItem is not StockIssueOrderDto issue)
        {
            MessageBox.Show("Select an Issue Order row first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MessageBox.Show($"Void '{issue.IssueNumber}' and reverse stock back into inventory?", "Confirm Void", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            await _api.PostAsync<StockIssueOrderDto>($"api/v1/stock-issues/{issue.Id}/void", new { });
            await LoadAsync();
            MessageBox.Show($"Issue '{issue.IssueNumber}' voided and stock reversed.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Void Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnAddCustomer_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtCustCode.Text) || string.IsNullOrWhiteSpace(TxtCustName.Text))
        {
            MessageBox.Show("Code and Customer Name are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _api.PostAsync<CustomerDto>("api/v1/customers", new CreateCustomerRequest
            {
                Code = TxtCustCode.Text.Trim(),
                Name = TxtCustName.Text.Trim(),
                Phone = TxtCustPhone.Text.Trim(),
                Address = TxtCustAddress.Text.Trim()
            });

            TxtCustCode.Clear();
            TxtCustName.Clear();
            TxtCustPhone.Clear();
            TxtCustAddress.Clear();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Create Customer Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
