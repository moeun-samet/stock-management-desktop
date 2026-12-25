using System.Windows;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class CreateCustomerDialog : Window
{
    private readonly ApiClient _api = new();
    private readonly CustomerDto? _editing;

    public CreateCustomerDialog(CustomerDto? editing = null)
    {
        InitializeComponent();
        _editing = editing;

        if (_editing is not null)
        {
            Title = $"Edit Customer — {_editing.Code}";
            TxtHeaderTitle.Text = $"Edit Customer: {_editing.Code}";
            TxtCode.Text = _editing.Code;
            TxtName.Text = _editing.Name;
            TxtPhone.Text = _editing.Phone ?? string.Empty;
            TxtAddress.Text = _editing.Address ?? string.Empty;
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
                await _api.PutAsync<CustomerDto>($"api/v1/customers/{_editing.Id}", new
                {
                    Code = TxtCode.Text.Trim(),
                    Name = TxtName.Text.Trim(),
                    Phone = TxtPhone.Text.Trim(),
                    Email = _editing.Email,
                    Address = TxtAddress.Text.Trim(),
                    IsActive = _editing.IsActive
                });
            }
            else
            {
                await _api.PostAsync<CustomerDto>("api/v1/customers", new CreateCustomerRequest
                {
                    Code = TxtCode.Text.Trim(),
                    Name = TxtName.Text.Trim(),
                    Phone = TxtPhone.Text.Trim(),
                    Address = TxtAddress.Text.Trim()
                });
            }
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Save Customer Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnSave.IsEnabled = true;
        }
    }
}
