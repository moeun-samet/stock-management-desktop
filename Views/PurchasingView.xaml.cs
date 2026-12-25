using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class PurchasingView : UserControl
{
    private readonly ApiClient _api = new();
    private readonly ObservableCollection<PurchaseOrderItemDto> _draftLines = new();

    public PurchasingView()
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
            TxtPoCost.Text = p.CostPrice.ToString("0.##");
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            var suppliers = await _api.GetAsync<PagedResult<SupplierDto>>("api/v1/suppliers?page=1&pageSize=200");
            var supplierList = suppliers?.Items ?? new List<SupplierDto>();
            GridSuppliers.ItemsSource = supplierList;
            CmbSupplier.ItemsSource = supplierList;
            if (CmbSupplier.SelectedIndex < 0 && supplierList.Count > 0) CmbSupplier.SelectedIndex = 0;

            var branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active");
            CmbBranch.ItemsSource = branches;
            if (CmbBranch.SelectedIndex < 0 && branches?.Count > 0) CmbBranch.SelectedIndex = 0;

            var products = await _api.GetAsync<PagedResult<ProductDto>>("api/v1/products?page=1&pageSize=200");
            CmbProduct.ItemsSource = products?.Items;
            if (CmbProduct.SelectedIndex < 0 && products?.Items.Count > 0) CmbProduct.SelectedIndex = 0;

            var orders = await _api.GetAsync<PagedResult<PurchaseOrderDto>>("api/v1/purchase-orders?page=1&pageSize=100");
            GridOrders.ItemsSource = orders?.Items ?? new List<PurchaseOrderDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Purchasing Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnAddLine_Click(object sender, RoutedEventArgs e)
    {
        if (CmbProduct.SelectedItem is not ProductDto product) return;

        if (!decimal.TryParse(TxtPoQty.Text, out var qty) || qty <= 0 ||
            !decimal.TryParse(TxtPoCost.Text, out var cost) || cost < 0)
        {
            MessageBox.Show("Enter a valid Quantity and Unit Cost.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _draftLines.Add(new PurchaseOrderItemDto
        {
            ProductId = product.Id,
            ProductSku = product.Sku,
            ProductName = product.Name,
            Quantity = qty,
            UnitCost = cost,
            LineTotal = qty * cost
        });
        UpdateDraftTotal();
    }

    private void BtnRemoveLine_Click(object sender, RoutedEventArgs e)
    {
        if (GridDraftLines.SelectedItem is PurchaseOrderItemDto item)
        {
            _draftLines.Remove(item);
            UpdateDraftTotal();
        }
    }

    private void BtnClearDraft_Click(object sender, RoutedEventArgs e)
    {
        _draftLines.Clear();
        UpdateDraftTotal();
    }

    private void UpdateDraftTotal()
    {
        var total = _draftLines.Sum(x => x.LineTotal);
        TxtPoGrandTotal.Text = $"Draft Total: ${total:N2}";
    }

    private async void BtnCreatePo_Click(object sender, RoutedEventArgs e)
    {
        if (CmbSupplier.SelectedValue is not Guid supplierId || CmbBranch.SelectedValue is not Guid branchId)
        {
            MessageBox.Show("Select Supplier and Branch.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_draftLines.Count == 0)
        {
            MessageBox.Show("Add at least 1 product line using '+ Add Line'.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _api.PostAsync<PurchaseOrderDto>("api/v1/purchase-orders", new CreatePurchaseOrderRequest
            {
                SupplierId = supplierId,
                BranchId = branchId,
                Items = _draftLines.Select(l => new CreatePurchaseOrderItemRequest
                {
                    ProductId = l.ProductId,
                    Quantity = l.Quantity,
                    UnitCost = l.UnitCost
                }).ToList()
            });

            _draftLines.Clear();
            UpdateDraftTotal();
            await LoadAsync();
            MessageBox.Show("Multi-item Purchase Order created!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Create PO Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnReceivePo_Click(object sender, RoutedEventArgs e)
    {
        if (GridOrders.SelectedItem is not PurchaseOrderDto po)
        {
            MessageBox.Show("Select a Purchase Order row first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MessageBox.Show($"Receive '{po.OrderNumber}' ({po.Items.Count} item(s)) and stock them in atomically?", "Confirm Receive", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        try
        {
            await _api.PostAsync<PurchaseOrderDto>($"api/v1/purchase-orders/{po.Id}/receive", new { });
            await LoadAsync();
            MessageBox.Show($"PO '{po.OrderNumber}' received and stock updated!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Receive PO Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnCancelPo_Click(object sender, RoutedEventArgs e)
    {
        if (GridOrders.SelectedItem is not PurchaseOrderDto po)
        {
            MessageBox.Show("Select a Purchase Order row first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _api.PostAsync<PurchaseOrderDto>($"api/v1/purchase-orders/{po.Id}/cancel", new { });
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Cancel PO Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
