using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class UserPermissionsDialog : Window
{
    private readonly ApiClient _api = new();
    private readonly UserDto _user;
    private readonly Dictionary<string, CheckBox> _checkBoxes = new(StringComparer.OrdinalIgnoreCase);

    public UserPermissionsDialog(UserDto user)
    {
        InitializeComponent();
        _user = user;
        TxtTitle.Text = $"Permissions — {user.FullName} ({user.Username})";
        TxtSubtitle.Text = $"Role: {user.RoleName}  •  Check exactly what this user can access.";
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var all = await _api.GetAsync<List<PermissionDefinitionDto>>("api/v1/users/permissions") ?? new();
            var userPerms = await _api.GetAsync<UserPermissionsDto>($"api/v1/users/{_user.Id}/permissions");

            var granted = userPerms?.Permissions.ToHashSet(StringComparer.OrdinalIgnoreCase) ?? new HashSet<string>();
            TxtMode.Text = userPerms?.HasCustomPermissions == true ? "Custom Permissions" : "Role Default";

            PermissionsHost.Children.Clear();
            _checkBoxes.Clear();

            foreach (var group in all.GroupBy(p => p.Group))
            {
                var groupHeader = new TextBlock
                {
                    Text = group.Key.ToUpperInvariant(),
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(79, 70, 229)),
                    Margin = new Thickness(0, 10, 0, 6)
                };
                PermissionsHost.Children.Add(groupHeader);

                var groupCard = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 4)
                };

                var stack = new StackPanel();
                foreach (var perm in group)
                {
                    var cb = new CheckBox
                    {
                        IsChecked = granted.Contains(perm.Key),
                        Margin = new Thickness(0, 4, 0, 4),
                        VerticalContentAlignment = VerticalAlignment.Center,
                        Content = new StackPanel
                        {
                            Children =
                            {
                                new TextBlock
                                {
                                    Text = perm.Label,
                                    FontSize = 12.5,
                                    FontWeight = FontWeights.SemiBold,
                                    Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42))
                                },
                                new TextBlock
                                {
                                    Text = perm.Description,
                                    FontSize = 11,
                                    Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139))
                                }
                            }
                        }
                    };
                    _checkBoxes[perm.Key] = cb;
                    stack.Children.Add(cb);
                }

                groupCard.Child = stack;
                PermissionsHost.Children.Add(groupCard);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Load Permissions Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnSelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var cb in _checkBoxes.Values) cb.IsChecked = true;
    }

    private void BtnClearAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var cb in _checkBoxes.Values) cb.IsChecked = false;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private async void BtnResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            BtnSave.IsEnabled = false;
            await _api.PutAsync<UserPermissionsDto>($"api/v1/users/{_user.Id}/permissions", new UpdateUserPermissionsRequest
            {
                UseRoleDefaults = true,
                Permissions = new List<string>()
            });
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Reset Permissions Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnSave.IsEnabled = true;
        }
    }

    private async void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            BtnSave.IsEnabled = false;
            var selected = _checkBoxes.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToList();
            await _api.PutAsync<UserPermissionsDto>($"api/v1/users/{_user.Id}/permissions", new UpdateUserPermissionsRequest
            {
                UseRoleDefaults = false,
                Permissions = selected
            });
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Save Permissions Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnSave.IsEnabled = true;
        }
    }
}
