using System.Windows;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class ClosePeriodDialog : Window
{
    private readonly ApiClient _api = new();
    public InventoryPeriodDto? CreatedPeriod { get; private set; }

    public ClosePeriodDialog(List<BranchDto> branches)
    {
        InitializeComponent();
        CmbBranch.ItemsSource = branches;
        if (branches.Count > 0) CmbBranch.SelectedIndex = 0;

        var now = DateTime.Now;
        TxtYear.Text = now.Year.ToString();
        for (var m = 1; m <= 12; m++) CmbMonth.Items.Add(m);
        CmbMonth.SelectedItem = now.Month;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private async void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        if (CmbBranch.SelectedValue is not Guid branchId ||
            !int.TryParse(TxtYear.Text, out var year) || year < 2020 || year > 2100 ||
            CmbMonth.SelectedItem is not int month)
        {
            MessageBox.Show("Please select a valid Branch, Year, and Month.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            BtnClose.IsEnabled = false;
            CreatedPeriod = await _api.PostAsync<InventoryPeriodDto>("api/v1/closing/periods/close", new ClosePeriodRequest
            {
                BranchId = branchId,
                Year = year,
                Month = month,
                Notes = TxtNotes.Text.Trim()
            });
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Close Period Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnClose.IsEnabled = true;
        }
    }
}
