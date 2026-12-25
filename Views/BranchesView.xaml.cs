using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class BranchesView : UserControl
{
    private readonly ApiClient _api = new();

    public BranchesView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            var paged = await _api.GetAsync<PagedResult<BranchDto>>("api/v1/branches?page=1&pageSize=100");
            GridBranches.ItemsSource = paged?.Items ?? new List<BranchDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Branches Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtCode.Text) || string.IsNullOrWhiteSpace(TxtName.Text))
        {
            MessageBox.Show("Code and Name are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _api.PostAsync<BranchDto>("api/v1/branches", new CreateBranchRequest
            {
                Code = TxtCode.Text.Trim(),
                Name = TxtName.Text.Trim(),
                Address = TxtAddress.Text.Trim(),
                Phone = TxtPhone.Text.Trim()
            });

            TxtCode.Clear();
            TxtName.Clear();
            TxtAddress.Clear();
            TxtPhone.Clear();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Create Branch Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
