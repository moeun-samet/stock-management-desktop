using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class RecordMovementDialog : Window
{
    private readonly ApiClient _api = new();

    public RecordMovementDialog(List<BranchDto> branches, List<ProductDto> products)
    {
        InitializeComponent();
        CmbBranch.ItemsSource = branches;
        CmbProduct.ItemsSource = products;
        if (branches.Count > 0) CmbBranch.SelectedIndex = 0;
        if (products.Count > 0) CmbProduct.SelectedIndex = 0;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private async void BtnSave_Click(object sender, RoutedEventArgs e)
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
            BtnSave.IsEnabled = false;
            await _api.PostAsync<object>("api/v1/inventory/movements", new RecordStockMovementRequest
            {
                BranchId = branchId,
                ProductId = productId,
                MovementType = type,
                Quantity = qty,
                ReferenceNo = TxtRef.Text.Trim(),
                Notes = TxtNotes.Text.Trim()
            });
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Movement Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnSave.IsEnabled = true;
        }
    }
}
