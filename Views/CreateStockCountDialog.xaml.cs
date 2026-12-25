using System.Windows;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class CreateStockCountDialog : Window
{
    private readonly ApiClient _api = new();
    public StockCountSessionDto? CreatedSession { get; private set; }

    public CreateStockCountDialog(List<BranchDto> branches)
    {
        InitializeComponent();
        CmbBranch.ItemsSource = branches;
        if (branches.Count > 0) CmbBranch.SelectedIndex = 0;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private async void BtnCreate_Click(object sender, RoutedEventArgs e)
    {
        if (CmbBranch.SelectedValue is not Guid branchId) return;

        try
        {
            BtnCreate.IsEnabled = false;
            CreatedSession = await _api.PostAsync<StockCountSessionDto>("api/v1/stock-counts", new
            {
                BranchId = branchId,
                Notes = TxtNotes.Text.Trim()
            });
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Create Count Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnCreate.IsEnabled = true;
        }
    }
}
