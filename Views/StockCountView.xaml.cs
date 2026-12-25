using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class StockCountView : UserControl
{
    private readonly ApiClient _api = new();
    private StockCountSessionDto? _selectedSession;
    private StockCountItemDto? _selectedItem;

    public StockCountView()
    {
        InitializeComponent();
        var canApprove = SessionManager.CurrentUser?.RoleName is "Admin" or "Manager";
        BtnApprove.Visibility = canApprove ? Visibility.Visible : Visibility.Collapsed;
        BtnCancel.Visibility = canApprove ? Visibility.Visible : Visibility.Collapsed;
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

            var paged = await _api.GetAsync<PagedResult<StockCountSessionDto>>("api/v1/stock-counts?page=1&pageSize=100");
            GridSessions.ItemsSource = paged?.Items ?? new List<StockCountSessionDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Stock Count Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnCreate_Click(object sender, RoutedEventArgs e)
    {
        if (CmbBranch.SelectedValue is not Guid branchId) return;

        try
        {
            var created = await _api.PostAsync<StockCountSessionDto>("api/v1/stock-counts", new
            {
                BranchId = branchId,
                Notes = TxtNotes.Text.Trim()
            });
            TxtNotes.Clear();
            await LoadAsync();
            if (created is not null) ShowSessionItems(created);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Create Count Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void GridSessions_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridSessions.SelectedItem is StockCountSessionDto session)
        {
            ShowSessionItems(session);
        }
    }

    private void ShowSessionItems(StockCountSessionDto session)
    {
        _selectedSession = session;
        TxtItemsTitle.Text = $"Count Sheet Items — {session.CountNumber} ({session.BranchName}) [{session.Status}]";
        GridItems.ItemsSource = session.Items;
    }

    private void GridItems_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridItems.SelectedItem is StockCountItemDto item)
        {
            _selectedItem = item;
            TxtCountedQty.Text = item.CountedQty.ToString("0.##");
        }
    }

    private async void BtnSaveCount_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedSession is null || _selectedItem is null)
        {
            MessageBox.Show("Select a count session and an item row first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(TxtCountedQty.Text, out var qty) || qty < 0)
        {
            MessageBox.Show("Counted Qty must be 0 or greater.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var updated = await _api.PutAsync<StockCountSessionDto>(
                $"api/v1/stock-counts/{_selectedSession.Id}/items/{_selectedItem.Id}",
                new { CountedQty = qty });

            await LoadAsync();
            if (updated is not null) ShowSessionItems(updated);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Save Count Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnApprove_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedSession is null) return;
        if (MessageBox.Show($"Approve '{_selectedSession.CountNumber}' and apply {_selectedSession.VarianceItemCount} adjustment(s)?", "Confirm Approve", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        try
        {
            var updated = await _api.PostAsync<StockCountSessionDto>($"api/v1/stock-counts/{_selectedSession.Id}/approve", new { });
            await LoadAsync();
            if (updated is not null) ShowSessionItems(updated);
            MessageBox.Show("Stock count approved and inventory adjusted!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Approve Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedSession is null) return;
        try
        {
            await _api.PostAsync<StockCountSessionDto>($"api/v1/stock-counts/{_selectedSession.Id}/cancel", new { });
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Cancel Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
