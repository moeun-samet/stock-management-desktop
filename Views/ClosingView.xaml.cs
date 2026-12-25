using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class ClosingView : UserControl
{
    private readonly ApiClient _api = new();
    private List<BranchDto> _branches = new();

    public ClosingView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();
    private void BtnRowMenu_Click(object sender, RoutedEventArgs e) => RowMenuHelper.OpenRowMenu(sender);

    private async void MenuViewSnapshot_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is InventoryPeriodDto period)
            await LoadSnapshotsAsync(period);
    }

    private async void MenuReopen_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not InventoryPeriodDto period) return;
        GridPeriods.SelectedItem = period;
        await ReopenPeriodAsync(period);
    }

    private async Task LoadAsync()
    {
        Skeleton.Show();
        try
        {
            _branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active") ?? new List<BranchDto>();
            var paged = await _api.GetAsync<PagedResult<InventoryPeriodDto>>("api/v1/closing/periods?page=1&pageSize=100");
            GridPeriods.ItemsSource = paged?.Items ?? new List<InventoryPeriodDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Closing Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Skeleton.Hide();
        }
    }

    private async void BtnOpenClose_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ClosePeriodDialog(_branches) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            if (dialog.CreatedPeriod is not null)
                await LoadSnapshotsAsync(dialog.CreatedPeriod);
            MessageBox.Show("Period closed and locked successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void BtnReopen_Click(object sender, RoutedEventArgs e)
    {
        if (GridPeriods.SelectedItem is not InventoryPeriodDto period)
        {
            MessageBox.Show("Select a period row first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        await ReopenPeriodAsync(period);
    }

    private async Task ReopenPeriodAsync(InventoryPeriodDto period)
    {
        var reason = TxtReopenReason.Text.Trim();
        if (reason.Length < 5)
        {
            MessageBox.Show("Enter a reopen reason in the box above (at least 5 characters).", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtReopenReason.Focus();
            return;
        }

        try
        {
            await _api.PostAsync<InventoryPeriodDto>($"api/v1/closing/periods/{period.Id}/reopen", new ReopenPeriodRequest { Reason = reason });
            TxtReopenReason.Clear();
            await LoadAsync();
            MessageBox.Show($"Period {period.PeriodLabel} reopened.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Reopen Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void GridPeriods_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridPeriods.SelectedItem is InventoryPeriodDto period)
            await LoadSnapshotsAsync(period);
    }

    private async Task LoadSnapshotsAsync(InventoryPeriodDto period)
    {
        try
        {
            var snapshots = await _api.GetAsync<List<MonthlyStockSnapshotDto>>($"api/v1/closing/periods/{period.Id}/snapshots");
            TxtSnapshotHeader.Text = $"Monthly Stock Snapshot — {period.BranchName} ({period.PeriodLabel}) [{period.Status}]";
            GridSnapshots.ItemsSource = snapshots ?? new List<MonthlyStockSnapshotDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Snapshot Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
