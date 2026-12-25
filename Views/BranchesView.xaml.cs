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
    private void BtnRowMenu_Click(object sender, RoutedEventArgs e) => RowMenuHelper.OpenRowMenu(sender);

    private async Task LoadAsync()
    {
        Skeleton.Show();
        try
        {
            var paged = await _api.GetAsync<PagedResult<BranchDto>>("api/v1/branches?page=1&pageSize=100");
            GridBranches.ItemsSource = paged?.Items ?? new List<BranchDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Branches Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Skeleton.Hide();
        }
    }

    private async void BtnOpenCreate_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateBranchDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show("Branch added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void MenuEdit_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is BranchDto branch)
            await OpenEditAsync(branch);
    }

    private async void GridBranches_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (GridBranches.SelectedItem is BranchDto branch)
            await OpenEditAsync(branch);
    }

    private async Task OpenEditAsync(BranchDto branch)
    {
        var dialog = new CreateBranchDialog(branch) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show("Branch updated!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void MenuDelete_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not BranchDto branch) return;
        if (MessageBox.Show($"Delete branch '{branch.Name}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        try
        {
            await _api.DeleteAsync($"api/v1/branches/{branch.Id}");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Delete Branch Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
