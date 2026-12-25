using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class StockCountView : UserControl
{
    private readonly ApiClient _api = new();
    private List<BranchDto> _branches = new();
    private StockCountSessionDto? _selectedSession;
    private StockCountItemDto? _selectedItem;

    public StockCountView()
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
            _branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active") ?? new List<BranchDto>();
            var paged = await _api.GetAsync<PagedResult<StockCountSessionDto>>("api/v1/stock-counts?page=1&pageSize=100");
            GridSessions.ItemsSource = paged?.Items ?? new List<StockCountSessionDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Stock Count Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Skeleton.Hide();
        }
    }

    private async void BtnOpenCreate_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateStockCountDialog(_branches) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            if (dialog.CreatedSession is not null) ShowSessionItems(dialog.CreatedSession);
        }
    }

    private void GridSessions_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridSessions.SelectedItem is StockCountSessionDto session)
            ShowSessionItems(session);
    }

    private void MenuViewItems_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is StockCountSessionDto session)
            ShowSessionItems(session);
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

    private async void MenuApprove_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not StockCountSessionDto session) return;
        if (!SessionManager.HasPermission("stockcount.manage"))
        {
            MessageBox.Show("You do not have permission to approve stock counts.", "Permission", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show($"Approve '{session.CountNumber}' and apply {session.VarianceItemCount} adjustment(s)?", "Confirm Approve", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        try
        {
            var updated = await _api.PostAsync<StockCountSessionDto>($"api/v1/stock-counts/{session.Id}/approve", new { });
            await LoadAsync();
            if (updated is not null) ShowSessionItems(updated);
            MessageBox.Show("Stock count approved and inventory adjusted!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Approve Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void MenuCancel_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not StockCountSessionDto session) return;
        if (MessageBox.Show($"Cancel count session '{session.CountNumber}'?", "Confirm Cancel", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        try
        {
            await _api.PostAsync<StockCountSessionDto>($"api/v1/stock-counts/{session.Id}/cancel", new { });
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Cancel Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
