using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class CreatePurchaseOrderDialog : Window
{
    private readonly ApiClient _api = new();
    private readonly ObservableCollection<PurchaseOrderItemDto> _lines = new();

    public CreatePurchaseOrderDialog(List<SupplierDto> suppliers, List<BranchDto> branches, List<ProductDto> products)
    {
        InitializeComponent();
        CmbSupplier.ItemsSource = suppliers;
        CmbBranch.ItemsSource = branches;
        CmbProduct.ItemsSource = products;
        GridLines.ItemsSource = _lines;
        if (suppliers.Count > 0) CmbSupplier.SelectedIndex = 0;
        if (branches.Count > 0) CmbBranch.SelectedIndex = 0;
        if (products.Count > 0) CmbProduct.SelectedIndex = 0;
    }

    private void CmbProduct_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CmbProduct.SelectedItem is ProductDto p) TxtCost.Text = p.CostPrice.ToString("0.##");
    }

    private void BtnAddLine_Click(object sender, RoutedEventArgs e)
    {
        if (CmbProduct.SelectedItem is not ProductDto product) return;
        if (!decimal.TryParse(TxtQty.Text, out var qty) || qty <= 0 || !decimal.TryParse(TxtCost.Text, out var cost) || cost < 0)
        {
            MessageBox.Show("Enter a valid Quantity and Unit Cost.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        _lines.Add(new PurchaseOrderItemDto
        {
            ProductId = product.Id,
            ProductSku = product.Sku,
            ProductName = product.Name,
            Quantity = qty,
            UnitCost = cost,
            LineTotal = qty * cost
        });
        TxtTotal.Text = $"Total: ${_lines.Sum(l => l.LineTotal):N2}";
    }

    private void BtnRemoveLine_Click(object sender, RoutedEventArgs e)
    {
        if (GridLines.SelectedItem is PurchaseOrderItemDto item)
        {
            _lines.Remove(item);
            TxtTotal.Text = $"Total: ${_lines.Sum(l => l.LineTotal):N2}";
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private async void BtnSubmit_Click(object sender, RoutedEventArgs e)
    {
        if (CmbSupplier.SelectedValue is not Guid supplierId || CmbBranch.SelectedValue is not Guid branchId)
        {
            MessageBox.Show("Select Supplier and Branch.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_lines.Count == 0)
        {
            MessageBox.Show("Add at least 1 product line.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            BtnSubmit.IsEnabled = false;
            await _api.PostAsync<PurchaseOrderDto>("api/v1/purchase-orders", new CreatePurchaseOrderRequest
            {
                SupplierId = supplierId,
                BranchId = branchId,
                Items = _lines.Select(l => new CreatePurchaseOrderItemRequest { ProductId = l.ProductId, Quantity = l.Quantity, UnitCost = l.UnitCost }).ToList()
            });
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Create PO Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnSubmit.IsEnabled = true;
        }
    }
}
