using System.Windows;
using StockManagement.Desktop.Services;
using StockManagement.Desktop.Views;

namespace StockManagement.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        if (SessionManager.CurrentUser is not null)
        {
            TxtUserName.Text = SessionManager.CurrentUser.FullName;
            TxtUserRole.Text = $"Role: {SessionManager.CurrentUser.RoleName}";
        }
        TxtServerBadge.Text = $"API: {SessionManager.BaseUrl}";

        ShowDashboard();
    }

    private void ShowDashboard()
    {
        TxtPageTitle.Text = "Dashboard";
        MainContent.Content = new DashboardView();
    }

    private void NavDashboard_Click(object sender, RoutedEventArgs e) => ShowDashboard();

    private void NavBranches_Click(object sender, RoutedEventArgs e)
    {
        TxtPageTitle.Text = "Branches";
        MainContent.Content = new BranchesView();
    }

    private void NavProducts_Click(object sender, RoutedEventArgs e)
    {
        TxtPageTitle.Text = "Products & Catalog";
        MainContent.Content = new ProductsView();
    }

    private void NavInventory_Click(object sender, RoutedEventArgs e)
    {
        TxtPageTitle.Text = "Inventory & Stock";
        MainContent.Content = new InventoryView();
    }

    private void NavPurchasing_Click(object sender, RoutedEventArgs e)
    {
        TxtPageTitle.Text = "Purchasing";
        MainContent.Content = new PurchasingView();
    }

    private void NavNotifications_Click(object sender, RoutedEventArgs e)
    {
        TxtPageTitle.Text = "Notifications";
        MainContent.Content = new NotificationsView();
    }

    private void BtnLogout_Click(object sender, RoutedEventArgs e)
    {
        SessionManager.Clear();
        var login = new LoginWindow();
        login.Show();
        Close();
    }
}
