using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class NotificationsView : UserControl
{
    private readonly ApiClient _api = new();

    public NotificationsView()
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
            var paged = await _api.GetAsync<PagedResult<NotificationDto>>("api/v1/notifications?page=1&pageSize=100");
            GridNotifications.ItemsSource = paged?.Items ?? new List<NotificationDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Notifications Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Skeleton.Hide();
        }
    }

    private async void BtnMarkAllRead_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await _api.PatchAsync("api/v1/notifications/read-all");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void MenuMarkRead_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not NotificationDto n) return;
        try
        {
            await _api.PatchAsync($"api/v1/notifications/{n.Id}/read");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void MenuDelete_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not NotificationDto n) return;
        try
        {
            await _api.DeleteAsync($"api/v1/notifications/{n.Id}");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Delete Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
