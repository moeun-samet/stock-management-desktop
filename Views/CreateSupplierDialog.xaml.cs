using System.Windows;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class CreateSupplierDialog : Window
{
    private readonly ApiClient _api = new();
    private readonly SupplierDto? _editing;

    public CreateSupplierDialog(SupplierDto? editing = null)
    {
        InitializeComponent();
        _editing = editing;

        if (_editing is not null)
        {
            Title = $"Edit Supplier — {_editing.Code}";
            TxtHeaderTitle.Text = $"Edit Supplier: {_editing.Code}";
            TxtCode.Text = _editing.Code;
            TxtName.Text = _editing.Name;
            TxtContact.Text = _editing.ContactName ?? string.Empty;
            TxtPhone.Text = _editing.Phone ?? string.Empty;
            BtnSave.Content = "Save Changes";
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private async void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtCode.Text) || string.IsNullOrWhiteSpace(TxtName.Text))
        {
            MessageBox.Show("Code and Name are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            BtnSave.IsEnabled = false;
            if (_editing is not null)
            {
                await _api.PutAsync<SupplierDto>($"api/v1/suppliers/{_editing.Id}", new
                {
                    Code = TxtCode.Text.Trim(),
                    Name = TxtName.Text.Trim(),
                    ContactName = TxtContact.Text.Trim(),
                    Phone = TxtPhone.Text.Trim(),
                    Email = _editing.Email,
                    IsActive = _editing.IsActive
                });
            }
            else
            {
                await _api.PostAsync<SupplierDto>("api/v1/suppliers", new CreateSupplierRequest
                {
                    Code = TxtCode.Text.Trim(),
                    Name = TxtName.Text.Trim(),
                    ContactName = TxtContact.Text.Trim(),
                    Phone = TxtPhone.Text.Trim()
                });
            }
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Save Supplier Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnSave.IsEnabled = true;
        }
    }
}
