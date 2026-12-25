using System.Windows;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class CreateBranchDialog : Window
{
    private readonly ApiClient _api = new();
    private readonly BranchDto? _editing;

    public CreateBranchDialog(BranchDto? editing = null)
    {
        InitializeComponent();
        _editing = editing;

        if (_editing is not null)
        {
            Title = $"Edit Branch — {_editing.Code}";
            TxtHeaderTitle.Text = $"Edit Branch: {_editing.Code}";
            TxtCode.Text = _editing.Code;
            TxtName.Text = _editing.Name;
            TxtAddress.Text = _editing.Address ?? string.Empty;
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
                await _api.PutAsync<BranchDto>($"api/v1/branches/{_editing.Id}", new
                {
                    Code = TxtCode.Text.Trim(),
                    Name = TxtName.Text.Trim(),
                    Address = TxtAddress.Text.Trim(),
                    Phone = TxtPhone.Text.Trim(),
                    Email = _editing.Email,
                    IsMainBranch = _editing.IsMainBranch,
                    IsActive = _editing.IsActive
                });
            }
            else
            {
                await _api.PostAsync<BranchDto>("api/v1/branches", new CreateBranchRequest
                {
                    Code = TxtCode.Text.Trim(),
                    Name = TxtName.Text.Trim(),
                    Address = TxtAddress.Text.Trim(),
                    Phone = TxtPhone.Text.Trim()
                });
            }
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Save Branch Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnSave.IsEnabled = true;
        }
    }
}
