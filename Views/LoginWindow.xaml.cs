using System.Windows;
using System.Windows.Input;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class LoginWindow : Window
{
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
            await client.LoginAsync(TxtUsername.Text.Trim(), TxtPassword.Password);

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
