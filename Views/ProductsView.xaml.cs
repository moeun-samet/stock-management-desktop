using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StockManagement.Desktop.Models;
using StockManagement.Desktop.Services;

namespace StockManagement.Desktop.Views;

public partial class ProductsView : UserControl
{
    private readonly ApiClient _api = new();
    private Guid? _editingProductId;

    public ProductsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();
    private async void BtnSearch_Click(object sender, RoutedEventArgs e) => await LoadProductsOnlyAsync();

    private async void TxtSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await LoadProductsOnlyAsync();
    }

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

            await LoadProductsOnlyAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Products Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadProductsOnlyAsync()
    {
        try
        {
            var search = Uri.EscapeDataString(TxtSearch.Text.Trim());
            var url = string.IsNullOrWhiteSpace(search)
                ? "api/v1/products?page=1&pageSize=100"
                : $"api/v1/products?page=1&pageSize=100&search={search}";

            var paged = await _api.GetAsync<PagedResult<ProductDto>>(url);
            var items = paged?.Items ?? new List<ProductDto>();
            GridProducts.ItemsSource = items;
            TxtCount.Text = $"{items.Count} product(s)";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Load Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void GridProducts_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridProducts.SelectedItem is not ProductDto p) return;

        _editingProductId = p.Id;
        TxtFormTitle.Text = $"Edit Product: {p.Sku}";
        BtnSave.Content = "Save Changes";
        TxtSku.Text = p.Sku;
        TxtSku.IsEnabled = false;
        TxtName.Text = p.Name;
        TxtCost.Text = p.CostPrice.ToString("0.##");
        TxtPrice.Text = p.SellingPrice.ToString("0.##");
        TxtReorder.Text = p.ReorderLevel.ToString();
        CmbCategory.SelectedValue = p.CategoryId;
        CmbUnit.SelectedValue = p.UnitId;
    }

    private void ClearForm()
    {
        _editingProductId = null;
        TxtFormTitle.Text = "Add New Product";
        BtnSave.Content = "+ Add Product";
        TxtSku.Clear();
        TxtSku.IsEnabled = true;
        TxtName.Clear();
        TxtCost.Text = "0";
        TxtPrice.Text = "0";
        TxtReorder.Text = "10";
        GridProducts.SelectedItem = null;
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e) => ClearForm();

    private async void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtName.Text) ||
            CmbCategory.SelectedValue is not Guid categoryId ||
            CmbUnit.SelectedValue is not Guid unitId)
        {
            MessageBox.Show("Name, Category, and Unit are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(TxtCost.Text, out var cost) ||
            !decimal.TryParse(TxtPrice.Text, out var price) ||
            !int.TryParse(TxtReorder.Text, out var reorder))
        {
            MessageBox.Show("Cost, Price, and Reorder Level must be valid numbers.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            if (_editingProductId.HasValue)
            {
                await _api.PutAsync<ProductDto>($"api/v1/products/{_editingProductId.Value}", new UpdateProductRequest
                {
                    Name = TxtName.Text.Trim(),
                    CostPrice = cost,
                    SellingPrice = price,
                    ReorderLevel = reorder,
                    CategoryId = categoryId,
                    UnitId = unitId,
                    IsActive = true
                });
            }
            else
            {
                if (string.IsNullOrWhiteSpace(TxtSku.Text))
                {
                    MessageBox.Show("SKU is required for a new product.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                await _api.PostAsync<ProductDto>("api/v1/products", new CreateProductRequest
                {
                    Sku = TxtSku.Text.Trim(),
                    Name = TxtName.Text.Trim(),
                    CostPrice = cost,
                    SellingPrice = price,
                    ReorderLevel = reorder,
                    CategoryId = categoryId,
                    UnitId = unitId
                });
            }

            ClearForm();
            await LoadProductsOnlyAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Save Product Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
            ClearForm();
            await LoadProductsOnlyAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Delete Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
