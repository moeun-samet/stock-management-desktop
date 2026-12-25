using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class ClosingView : UserControl
{
    private readonly ApiClient _api = new();

    public ClosingView()
    {
        InitializeComponent();

        var now = DateTime.Now;
        TxtYear.Text = now.Year.ToString();
        for (var m = 1; m <= 12; m++)
        {
            CmbMonth.Items.Add(m);
        }
        CmbMonth.SelectedItem = now.Month;

        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            var branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active");
            CmbBranch.ItemsSource = branches;
            if (CmbBranch.SelectedIndex < 0 && branches?.Count > 0) CmbBranch.SelectedIndex = 0;

            var paged = await _api.GetAsync<PagedResult<InventoryPeriodDto>>("api/v1/closing/periods?page=1&pageSize=100");
            GridPeriods.ItemsSource = paged?.Items ?? new List<InventoryPeriodDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Closing Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnClosePeriod_Click(object sender, RoutedEventArgs e)
    {
        if (CmbBranch.SelectedValue is not Guid branchId)
        {
            MessageBox.Show("Please select a branch.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(TxtYear.Text, out var year) || year < 2020 || year > 2100)
        {
            MessageBox.Show("Please enter a valid year (2020-2100).", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CmbMonth.SelectedItem is not int month)
        {
            MessageBox.Show("Please select a month.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MessageBox.Show(
                $"Close and lock period {year:D4}-{month:D2}? Staff will not be able to record movements in this closed month.",
                "Confirm Month-End Closing",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            var period = await _api.PostAsync<InventoryPeriodDto>("api/v1/closing/periods/close", new ClosePeriodRequest
            {
                BranchId = branchId,
                Year = year,
                Month = month,
                Notes = TxtNotes.Text.Trim()
            });

            TxtNotes.Clear();
            await LoadAsync();
            if (period is not null)
            {
                await LoadSnapshotsAsync(period);
            }
            MessageBox.Show($"Period {year:D4}-{month:D2} closed and locked successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Close Period Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnReopen_Click(object sender, RoutedEventArgs e)
    {
        if (GridPeriods.SelectedItem is not InventoryPeriodDto period)
        {
            MessageBox.Show("Select a period row first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var reason = TxtReopenReason.Text.Trim();
        if (reason.Length < 5)
        {
            MessageBox.Show("Enter a reopen reason (at least 5 characters).", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _api.PostAsync<InventoryPeriodDto>($"api/v1/closing/periods/{period.Id}/reopen", new ReopenPeriodRequest
            {
                Reason = reason
            });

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
        {
            await LoadSnapshotsAsync(period);
        }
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
