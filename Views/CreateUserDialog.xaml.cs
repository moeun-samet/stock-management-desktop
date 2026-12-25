using System.Windows;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class CreateUserDialog : Window
{
    private readonly ApiClient _api = new();
    private readonly UserDto? _editingUser;
    private bool _showPassword;

    public CreateUserDialog(List<RoleDto> roles, List<BranchDto> branches, UserDto? editingUser = null)
    {
        InitializeComponent();
        _editingUser = editingUser;
        CmbRole.ItemsSource = roles;
        CmbBranch.ItemsSource = branches;

        if (_editingUser is not null)
        {
            Title = $"Edit User — {_editingUser.Username}";
            TxtHeaderTitle.Text = $"Edit User: {_editingUser.Username}";
            TxtHeaderSub.Text = "Update user details, password (optional), role, or branch.";
            LblPassword.Text = "New Password (leave blank to keep current)";
            TxtUsername.Text = _editingUser.Username;
            TxtEmail.Text = _editingUser.Email;
            TxtFullName.Text = _editingUser.FullName;
            CmbRole.SelectedValue = _editingUser.RoleName;
            if (_editingUser.BranchId.HasValue)
                CmbBranch.SelectedValue = _editingUser.BranchId.Value;
            else if (branches.Count > 0)
                CmbBranch.SelectedIndex = 0;
            BtnSave.Content = "Save Changes";
        }
        else
        {
            CmbRole.SelectedValue = "Staff";
            if (branches.Count > 0) CmbBranch.SelectedIndex = 0;
        }
    }

    private void BtnTogglePassword_Click(object sender, RoutedEventArgs e)
    {
        _showPassword = !_showPassword;
        if (_showPassword)
        {
            TxtPasswordVisible.Text = TxtPassword.Password;
            TxtPassword.Visibility = Visibility.Collapsed;
            TxtPasswordVisible.Visibility = Visibility.Visible;
            IconEye.Text = "\uED1A";
        }
        else
        {
            TxtPassword.Password = TxtPasswordVisible.Text;
            TxtPasswordVisible.Visibility = Visibility.Collapsed;
            TxtPassword.Visibility = Visibility.Visible;
            IconEye.Text = "\uE7B3";
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private async void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        var password = _showPassword ? TxtPasswordVisible.Text : TxtPassword.Password;

        if (_editingUser is not null)
        {
            if (string.IsNullOrWhiteSpace(TxtUsername.Text) ||
                string.IsNullOrWhiteSpace(TxtEmail.Text) ||
                string.IsNullOrWhiteSpace(TxtFullName.Text))
            {
                MessageBox.Show("Username, Email, and Full Name are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!string.IsNullOrEmpty(password) && password.Length < 6)
            {
                MessageBox.Show("New Password must be at least 6 characters (or leave blank).", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                BtnSave.IsEnabled = false;
                await _api.PutAsync<UserDto>($"api/v1/users/{_editingUser.Id}", new UpdateUserRequest
                {
                    Username = TxtUsername.Text.Trim(),
                    Email = TxtEmail.Text.Trim(),
                    NewPassword = string.IsNullOrWhiteSpace(password) ? null : password,
                    FullName = TxtFullName.Text.Trim(),
                    RoleName = CmbRole.SelectedValue?.ToString() ?? _editingUser.RoleName,
                    BranchId = CmbBranch.SelectedValue as Guid?,
                    IsActive = _editingUser.IsActive
                });
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Update User Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnSave.IsEnabled = true;
            }
            return;
        }

        if (string.IsNullOrWhiteSpace(TxtUsername.Text) ||
            string.IsNullOrWhiteSpace(TxtEmail.Text) ||
            string.IsNullOrWhiteSpace(TxtFullName.Text) ||
            password.Length < 6)
        {
            MessageBox.Show("Username, Email, Full Name, and Password (min 6 chars) are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            BtnSave.IsEnabled = false;
            await _api.PostAsync<UserDto>("api/v1/users", new CreateUserRequest
            {
                Username = TxtUsername.Text.Trim(),
                Email = TxtEmail.Text.Trim(),
                FullName = TxtFullName.Text.Trim(),
                Password = password,
                RoleName = CmbRole.SelectedValue?.ToString() ?? "Staff",
                BranchId = CmbBranch.SelectedValue as Guid?
            });
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Create User Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnSave.IsEnabled = true;
        }
    }
}
