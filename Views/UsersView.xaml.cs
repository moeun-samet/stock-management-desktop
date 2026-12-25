using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class UsersView : UserControl
{
    private readonly ApiClient _api = new();
    private List<RoleDto> _roles = new();
    private List<BranchDto> _branches = new();

    public UsersView()
    {
        InitializeComponent();
        var canManageUsers = SessionManager.HasPermission("users.manage");
        BtnAddUser.Visibility = canManageUsers ? Visibility.Visible : Visibility.Collapsed;
        ColActions.Visibility = canManageUsers ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private void BtnRowMenu_Click(object sender, RoutedEventArgs e) => RowMenuHelper.OpenRowMenu(sender);

    private async Task LoadAsync()
    {
        Skeleton.Show();
        try
        {
            _roles = await _api.GetAsync<List<RoleDto>>("api/v1/users/roles") ?? new List<RoleDto>();
            _branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active") ?? new List<BranchDto>();
            var paged = await _api.GetAsync<PagedResult<UserDto>>("api/v1/users?page=1&pageSize=100");
            GridUsers.ItemsSource = paged?.Items ?? new List<UserDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Users Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Skeleton.Hide();
        }
    }

    private async void BtnOpenCreate_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateUserDialog(_roles, _branches) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show("User account created!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void MenuEditUser_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is UserDto user)
            await OpenEditDialogAsync(user);
    }

    private async void MenuPermissions_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not UserDto user) return;
        var dialog = new UserPermissionsDialog(user) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show($"Permissions updated for '{user.Username}'. They take effect immediately on API calls and next login.", "Permissions Saved", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void GridUsers_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (GridUsers.SelectedItem is UserDto user && SessionManager.HasPermission("users.manage"))
        {
            await OpenEditDialogAsync(user);
        }
    }

    private async Task OpenEditDialogAsync(UserDto user)
    {
        var dialog = new CreateUserDialog(_roles, _branches, user) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
            MessageBox.Show("User updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void MenuDeleteUser_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not UserDto user) return;

        if (MessageBox.Show($"Delete user '{user.Username}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            await _api.DeleteAsync($"api/v1/users/{user.Id}");
            await LoadAsync();
            MessageBox.Show("User deleted.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Delete User Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void MenuToggleActive_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not UserDto user) return;

        try
        {
            await _api.PutAsync<UserDto>($"api/v1/users/{user.Id}", new UpdateUserRequest
            {
                FullName = user.FullName,
                RoleName = user.RoleName,
                BranchId = user.BranchId,
                IsActive = !user.IsActive
            });
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Update User Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
