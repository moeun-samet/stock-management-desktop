using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class SalesView : UserControl
{
    private readonly ApiClient _api = new();
    private List<CustomerDto> _customers = new();
    private List<BranchDto> _branches = new();
    private List<ProductDto> _products = new();

    public SalesView()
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
            var customers = await _api.GetAsync<PagedResult<CustomerDto>>("api/v1/customers?page=1&pageSize=200");
            _customers = customers?.Items ?? new List<CustomerDto>();
            GridCustomers.ItemsSource = _customers;

            _branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active") ?? new List<BranchDto>();

            var products = await _api.GetAsync<PagedResult<ProductDto>>("api/v1/products?page=1&pageSize=200");
            _products = products?.Items ?? new List<ProductDto>();

            var issues = await _api.GetAsync<PagedResult<StockIssueOrderDto>>("api/v1/stock-issues?page=1&pageSize=100");
            GridIssues.ItemsSource = issues?.Items ?? new List<StockIssueOrderDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Sales Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Skeleton.Hide();
        }
    }

    private async void BtnOpenIssueModal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateStockIssueDialog(_customers, _branches, _products) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show($"Issue '{dialog.CreatedIssue?.IssueNumber}' completed! Stock deducted and profit recorded.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void MenuViewIssue_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is StockIssueOrderDto issue) ShowIssueDetails(issue);
    }

    private void GridIssues_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (GridIssues.SelectedItem is StockIssueOrderDto issue) ShowIssueDetails(issue);
    }

    private static void ShowIssueDetails(StockIssueOrderDto issue)
    {
        var lines = string.Join("\n", issue.Items.Select(i => $"• {i.ProductSku} — {i.ProductName}: {i.Quantity} × ${i.UnitPrice:N2} = ${i.LineTotal:N2} (Profit: ${i.LineProfit:N2})"));
        MessageBox.Show(
            $"Issue: {issue.IssueNumber}\nCustomer: {issue.CustomerName}\nBranch: {issue.BranchName}\nStatus: {issue.Status}\nTotal: ${issue.TotalAmount:N2} | Profit: ${issue.GrossProfit:N2}\n\nItems:\n{lines}",
            "Stock Issue Details",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private async void MenuVoidIssue_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not StockIssueOrderDto issue) return;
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

    private async void BtnOpenCustomerModal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateCustomerDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show("Customer added!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void MenuEditCustomer_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is CustomerDto customer)
            await EditCustomerAsync(customer);
    }

    private async void GridCustomers_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (GridCustomers.SelectedItem is CustomerDto customer)
            await EditCustomerAsync(customer);
    }

    private async Task EditCustomerAsync(CustomerDto customer)
    {
        var dialog = new CreateCustomerDialog(customer) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show("Customer updated!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void MenuDeleteCustomer_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not CustomerDto customer) return;
        if (MessageBox.Show($"Delete customer '{customer.Name}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        try
        {
            await _api.DeleteAsync($"api/v1/customers/{customer.Id}");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Delete Customer Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
