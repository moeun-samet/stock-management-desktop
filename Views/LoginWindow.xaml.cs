using System.Windows;
using System.Windows.Input;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class LoginWindow : Window
{
    private bool _showPassword;

    public LoginWindow()
    {
        InitializeComponent();
        TxtPassword.Password = "Admin@123";
    }

    private async void BtnLogin_Click(object sender, RoutedEventArgs e)
    {
        await DoLoginAsync();
    }

    private async void TxtPassword_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await DoLoginAsync();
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

    private async Task DoLoginAsync()
    {
        TxtError.Visibility = Visibility.Collapsed;
        ErrorBanner.Visibility = Visibility.Collapsed;
        BtnLogin.IsEnabled = false;
        BtnLogin.Content = "Signing in...";

        try
        {
            SessionManager.BaseUrl = TxtServerUrl.Text.Trim();
            var client = new ApiClient();
            var password = _showPassword ? TxtPasswordVisible.Text : TxtPassword.Password;
            await client.LoginAsync(TxtUsername.Text.Trim(), password);

            var mainWindow = new MainWindow();
            mainWindow.Show();
            Close();
        }
        catch (Exception ex)
        {
            TxtError.Text = ex.Message;
            TxtError.Visibility = Visibility.Visible;
            ErrorBanner.Visibility = Visibility.Visible;
        }
        finally
        {
            BtnLogin.IsEnabled = true;
            BtnLogin.Content = "Sign In";
        }
    }
}
