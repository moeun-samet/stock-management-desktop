using System.Windows;
using System.Windows.Controls;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class ProductsView : UserControl
{
    private readonly ApiClient _api = new();

    public ProductsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            var categories = await _api.GetAsync<List<CategoryDto>>("api/v1/categories");
            var units = await _api.GetAsync<List<UnitDto>>("api/v1/units");
            CmbCategory.ItemsSource = categories;
            CmbUnit.ItemsSource = units;
            if (CmbCategory.SelectedIndex < 0 && categories?.Count > 0) CmbCategory.SelectedIndex = 0;
            if (CmbUnit.SelectedIndex < 0 && units?.Count > 0) CmbUnit.SelectedIndex = 0;

            var paged = await _api.GetAsync<PagedResult<ProductDto>>("api/v1/products?page=1&pageSize=100");
            GridProducts.ItemsSource = paged?.Items ?? new List<ProductDto>();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Products Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtSku.Text) || string.IsNullOrWhiteSpace(TxtName.Text) ||
            CmbCategory.SelectedValue is not Guid categoryId || CmbUnit.SelectedValue is not Guid unitId)
        {
            MessageBox.Show("SKU, Name, Category and Unit are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(TxtCost.Text, out var cost) || !decimal.TryParse(TxtPrice.Text, out var price))
        {
            MessageBox.Show("Cost and Price must be valid numbers.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _api.PostAsync<ProductDto>("api/v1/products", new CreateProductRequest
            {
                Sku = TxtSku.Text.Trim(),
                Name = TxtName.Text.Trim(),
                CostPrice = cost,
                SellingPrice = price,
                CategoryId = categoryId,
                UnitId = unitId
            });

            TxtSku.Clear();
            TxtName.Clear();
            TxtCost.Text = "0";
            TxtPrice.Text = "0";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Create Product Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (GridProducts.SelectedItem is not ProductDto product) return;

        if (MessageBox.Show($"Delete product '{product.Name}'?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        try
        {
            await _api.DeleteAsync($"api/v1/products/{product.Id}");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Delete Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
