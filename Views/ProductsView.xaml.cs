using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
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
        var canEdit = SessionManager.CurrentUser?.RoleName is "Admin" or "Manager";
        BtnSave.Visibility = canEdit ? Visibility.Visible : Visibility.Collapsed;
        BtnDelete.Visibility = canEdit ? Visibility.Visible : Visibility.Collapsed;
        BtnUploadImage.Visibility = canEdit ? Visibility.Visible : Visibility.Collapsed;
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
            var categories = await _api.GetAsync<List<CategoryDto>>("api/v1/categories") ?? new List<CategoryDto>();
            var brands = await _api.GetAsync<List<BrandDto>>("api/v1/brands") ?? new List<BrandDto>();
            var units = await _api.GetAsync<List<UnitDto>>("api/v1/units") ?? new List<UnitDto>();

            CmbCategory.ItemsSource = categories;
            CmbUnit.ItemsSource = units;
            GridCategories.ItemsSource = categories;
            GridBrands.ItemsSource = brands;
            GridUnits.ItemsSource = units;

            if (CmbCategory.SelectedIndex < 0 && categories.Count > 0) CmbCategory.SelectedIndex = 0;
            if (CmbUnit.SelectedIndex < 0 && units.Count > 0) CmbUnit.SelectedIndex = 0;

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
                ? "api/v1/products?page=1&pageSize=200"
                : $"api/v1/products?page=1&pageSize=200&search={search}";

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
        BtnSave.Content = "Save";
        TxtSku.Text = p.Sku;
        TxtSku.IsEnabled = false;
        TxtName.Text = p.Name;
        TxtCost.Text = p.CostPrice.ToString("0.##");
        TxtPrice.Text = p.SellingPrice.ToString("0.##");
        TxtReorder.Text = p.ReorderLevel.ToString();
        CmbCategory.SelectedValue = p.CategoryId;
        CmbUnit.SelectedValue = p.UnitId;
        ShowPreviewImage(p.ImageUrl);
    }

    private void ShowPreviewImage(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            ImgPreview.Source = null;
            TxtNoImage.Visibility = Visibility.Visible;
            return;
        }

        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(url, UriKind.Absolute);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            ImgPreview.Source = bmp;
            TxtNoImage.Visibility = Visibility.Collapsed;
        }
        catch
        {
            ImgPreview.Source = null;
            TxtNoImage.Visibility = Visibility.Visible;
        }
    }

    private void ClearForm()
    {
        _editingProductId = null;
        TxtFormTitle.Text = "Add New Product";
        BtnSave.Content = "+ Add";
        TxtSku.Clear();
        TxtSku.IsEnabled = true;
        TxtName.Clear();
        TxtCost.Text = "0";
        TxtPrice.Text = "0";
        TxtReorder.Text = "10";
        GridProducts.SelectedItem = null;
        ShowPreviewImage(null);
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e) => ClearForm();

    private async void BtnUploadImage_Click(object sender, RoutedEventArgs e)
    {
        if (!_editingProductId.HasValue)
        {
            MessageBox.Show("Select a product row first, then click Upload Image.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new OpenFileDialog
        {
            Filter = "Images (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp"
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            BtnUploadImage.IsEnabled = false;
            BtnUploadImage.Content = "Uploading...";
            var updated = await _api.UploadFileAsync<ProductDto>($"api/v1/products/{_editingProductId.Value}/image", dialog.FileName);
            ShowPreviewImage(updated?.ImageUrl);
            await LoadProductsOnlyAsync();
            MessageBox.Show("Image uploaded to Cloudinary!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Upload Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnUploadImage.IsEnabled = true;
            BtnUploadImage.Content = "Upload Image";
        }
    }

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

    private async void BtnAddCategory_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtNewCategory.Text)) return;
        try
        {
            await _api.PostAsync<CategoryDto>("api/v1/categories", new { Name = TxtNewCategory.Text.Trim(), IsActive = true });
            TxtNewCategory.Clear();
            await LoadAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void BtnAddBrand_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtNewBrand.Text)) return;
        try
        {
            await _api.PostAsync<BrandDto>("api/v1/brands", new { Name = TxtNewBrand.Text.Trim(), IsActive = true });
            TxtNewBrand.Clear();
            await LoadAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void BtnAddUnit_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtNewUnitName.Text) || string.IsNullOrWhiteSpace(TxtNewUnitAbbr.Text)) return;
        try
        {
            await _api.PostAsync<UnitDto>("api/v1/units", new { Name = TxtNewUnitName.Text.Trim(), Abbreviation = TxtNewUnitAbbr.Text.Trim() });
            TxtNewUnitName.Clear();
            TxtNewUnitAbbr.Clear();
            await LoadAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}
