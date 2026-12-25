using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class UsersView : UserControl
{
    private readonly ApiClient _api = new();

    public UsersView()
    {
        InitializeComponent();
        var isAdmin = string.Equals(SessionManager.CurrentUser?.RoleName, "Admin", StringComparison.OrdinalIgnoreCase);
        BtnAddUser.IsEnabled = isAdmin;
        BtnToggleActive.IsEnabled = isAdmin;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            var roles = await _api.GetAsync<List<RoleDto>>("api/v1/users/roles");
            CmbRole.ItemsSource = roles;
            if (CmbRole.SelectedIndex < 0 && roles?.Count > 0) CmbRole.SelectedValue = "Staff";

            var branches = await _api.GetAsync<List<BranchDto>>("api/v1/branches/active");
            CmbBranch.ItemsSource = branches;
            if (CmbBranch.SelectedIndex < 0 && branches?.Count > 0) CmbBranch.SelectedIndex = 0;

            var paged = await _api.GetAsync<PagedResult<UserDto>>("api/v1/users?page=1&pageSize=100");
            GridUsers.ItemsSource = paged?.Items ?? new List<UserDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Users Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnAddUser_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtUsername.Text) ||
            string.IsNullOrWhiteSpace(TxtEmail.Text) ||
            string.IsNullOrWhiteSpace(TxtFullName.Text) ||
            TxtPassword.Password.Length < 6)
        {
            MessageBox.Show("Username, Email, Full Name, and Password (min 6 chars) are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _api.PostAsync<UserDto>("api/v1/users", new CreateUserRequest
            {
                Username = TxtUsername.Text.Trim(),
                Email = TxtEmail.Text.Trim(),
                FullName = TxtFullName.Text.Trim(),
                Password = TxtPassword.Password,
                RoleName = CmbRole.SelectedValue?.ToString() ?? "Staff",
                BranchId = CmbBranch.SelectedValue as Guid?
            });

            TxtUsername.Clear();
            TxtEmail.Clear();
            TxtFullName.Clear();
            TxtPassword.Clear();
            await LoadAsync();
            MessageBox.Show("User account created!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Create User Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnToggleActive_Click(object sender, RoutedEventArgs e)
    {
        if (GridUsers.SelectedItem is not UserDto user) return;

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
