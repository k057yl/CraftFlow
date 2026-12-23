using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.SemiFinished;

public partial class SemiFinishedPage : Page
{
    private const string RECIPES_ENDPOINT_FMT = "{0}?includeArchived=false";
    private const string SEMI_FINISHED_LOTS_ENDPOINT_FMT = "{0}?onlySemiFinishedProducts=true";
    private const string SOURCE_WAREHOUSE_LOTS_FMT = "{0}?warehouseId={1}";
    private const string BATCH_PREFIX = "SF-";
    private const string BATCH_DATE_FORMAT = "ddMMyy";
    private const decimal DEFAULT_CONVERSION_FACTOR = 1.0m;

    public ObservableCollection<SemiFinishedRecipeItem> Recipes { get; } = [];
    public ObservableCollection<LookupItem> Warehouses { get; } = [];
    public ObservableCollection<LookupItem> FilterWarehouses { get; } = [];
    public ObservableCollection<IngredientPreviewItem> IngredientPreviews { get; } = [];
    public ObservableCollection<StockLotDto> SemiFinishedLots { get; } = [];

    private List<ProductDto> _allProducts = [];
    private List<RawMaterialDto> _allRawMaterials = [];
    private List<UnitOfMeasureDto> _allUnits = [];
    private List<StockLotDto> _sourceWarehouseLots = [];
    private List<StockLotDto> _allSemiFinishedLots = [];
    private bool _isLoading = true;

    public SemiFinishedPage()
    {
        InitializeComponent();

        RecipeComboBox.ItemsSource = Recipes;
        SourceWarehouseComboBox.ItemsSource = Warehouses;
        DestinationWarehouseComboBox.ItemsSource = Warehouses;
        FilterWarehouseComboBox.ItemsSource = FilterWarehouses;
        IngredientsPreviewList.ItemsSource = IngredientPreviews;
        SemiFinishedLotsDataGrid.ItemsSource = SemiFinishedLots;

        _isLoading = false;

        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        _isLoading = true;
        try
        {
            var recipesUrl = string.Format(RECIPES_ENDPOINT_FMT, ApiEndpoints.Catalog.RECIPES);

            var productsTask = ApiService.Instance.GetAsync<List<ProductDto>>(ApiEndpoints.Catalog.PRODUCTS);
            var rawMaterialsTask = ApiService.Instance.GetAsync<List<RawMaterialDto>>(ApiEndpoints.Catalog.RAW_MATERIALS);
            var uomTask = ApiService.Instance.GetAsync<List<UnitOfMeasureDto>>(ApiEndpoints.Catalog.UOM);
            var recipesTask = ApiService.Instance.GetAsync<List<RecipeDto>>(recipesUrl);
            var warehousesTask = ApiService.Instance.GetAsync<List<WarehouseDto>>(ApiEndpoints.Inventory.WAREHOUSES);

            await Task.WhenAll(productsTask, rawMaterialsTask, uomTask, recipesTask, warehousesTask);

            _allProducts = productsTask.Result ?? [];
            _allRawMaterials = rawMaterialsTask.Result ?? [];
            _allUnits = uomTask.Result ?? [];

            var semiFinishedProducts = _allProducts
                .Where(p => p.IsSemiFinished)
                .ToDictionary(p => p.Id);

            var allRecipes = recipesTask.Result ?? [];
            Recipes.Clear();
            foreach (var r in allRecipes.Where(r => !r.IsArchived && semiFinishedProducts.ContainsKey(r.ProductId)))
            {
                var prod = semiFinishedProducts[r.ProductId];
                var display = $"{r.Name} ({r.TargetOutputQuantity:0.###} {prod.UnitOfMeasureCode})";
                Recipes.Add(new SemiFinishedRecipeItem(r.Id, display, r, prod.UnitOfMeasureCode));
            }

            var warehouses = warehousesTask.Result ?? [];
            Warehouses.Clear();
            FilterWarehouses.Clear();
            FilterWarehouses.Add(new LookupItem(Guid.Empty, Get("SF_FILTER_ALL_WAREHOUSES")));

            foreach (var w in warehouses)
            {
                Warehouses.Add(new LookupItem(w.Id, w.Name));
                FilterWarehouses.Add(new LookupItem(w.Id, w.Name));
            }

            if (Warehouses.Count > 0)
            {
                SourceWarehouseComboBox.SelectedIndex = 0;
                DestinationWarehouseComboBox.SelectedIndex = 0;
            }
            FilterWarehouseComboBox.SelectedIndex = 0;

            await LoadSemiFinishedLotsAsync();

            if (Recipes.Count > 0)
            {
                RecipeComboBox.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            SetStatus($"{Get("UI_MSG_DATA_LOAD_ERROR")}: {ex.Message}", Brushes.Red);
        }
        finally
        {
            _isLoading = false;
        }

        await RefreshSourceWarehouseLotsAndPreviewAsync();
    }

    private async Task LoadSemiFinishedLotsAsync()
    {
        var url = string.Format(SEMI_FINISHED_LOTS_ENDPOINT_FMT, ApiEndpoints.Inventory.STOCK_LOTS);
        _allSemiFinishedLots = await ApiService.Instance.GetAsync<List<StockLotDto>>(url) ?? [];
        ApplyWarehouseFilter();
    }

    private void ApplyWarehouseFilter()
    {
        SemiFinishedLots.Clear();
        var selectedFilter = FilterWarehouseComboBox.SelectedItem as LookupItem;

        var filtered = selectedFilter == null || selectedFilter.Id == Guid.Empty
            ? _allSemiFinishedLots
            : _allSemiFinishedLots.Where(l => string.Equals(l.WarehouseName, selectedFilter.Name, StringComparison.OrdinalIgnoreCase));

        foreach (var lot in filtered.OrderByDescending(l => l.CreatedDate))
        {
            SemiFinishedLots.Add(lot);
        }
    }

    private async Task RefreshSourceWarehouseLotsAndPreviewAsync()
    {
        if (SourceWarehouseComboBox.SelectedValue is Guid warehouseId && warehouseId != Guid.Empty)
        {
            var url = string.Format(SOURCE_WAREHOUSE_LOTS_FMT, ApiEndpoints.Inventory.STOCK_LOTS, warehouseId);
            _sourceWarehouseLots = await ApiService.Instance.GetAsync<List<StockLotDto>>(url) ?? [];
        }
        else
        {
            _sourceWarehouseLots = [];
        }

        RecalculatePreview();
    }

    private void RecipeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RecipeComboBox.SelectedItem is not SemiFinishedRecipeItem item) return;

        _isLoading = true;
        OutputQuantityTextBox.Text = item.Recipe.TargetOutputQuantity.ToString("0.###", CultureInfo.InvariantCulture);
        OutputQuantityLabel.Text = $"{Get("SF_LABEL_OUTPUT_QUANTITY")} ({item.UnitCode})";
        OverheadTextBox.Text = (item.Recipe.DefaultOverheadPercentage ?? 0m).ToString("0.##", CultureInfo.InvariantCulture);
        ShelfLifeTextBox.Text = item.Recipe.DefaultShelfLifeDays?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        BatchNumberTextBox.Text = GenerateDefaultBatchNumber();
        _isLoading = false;

        RecalculatePreview();
    }

    private async void CalculationInput_Changed(object sender, EventArgs e)
    {
        if (_isLoading) return;

        if (ReferenceEquals(sender, SourceWarehouseComboBox))
        {
            await RefreshSourceWarehouseLotsAndPreviewAsync();
        }
        else
        {
            RecalculatePreview();
        }
    }

    private void RecalculatePreview()
    {
        if (EstimatedCostTextBlock == null || ProduceButton == null) return;

        IngredientPreviews.Clear();

        if (RecipeComboBox.SelectedItem is not SemiFinishedRecipeItem selectedRecipe ||
            !TryParseDecimal(OutputQuantityTextBox.Text, out var outputQty) ||
            outputQty <= 0m)
        {
            EstimatedCostTextBlock.Text = "$0.00";
            return;
        }

        TryParseDecimal(OverheadTextBox.Text, out var overheadPct);
        if (overheadPct < 0m) overheadPct = 0m;

        decimal multiplier = outputQty / selectedRecipe.Recipe.TargetOutputQuantity;
        decimal totalCost = 0m;
        bool hasEnoughStock = true;

        foreach (var ing in selectedRecipe.Recipe.Ingredients)
        {
            decimal conversionFactor = GetItemConversionFactor(ing);
            decimal required = ing.Quantity * multiplier * conversionFactor;

            var matchingLots = _sourceWarehouseLots
                .Where(l => string.Equals(l.ItemName, ing.Name, StringComparison.OrdinalIgnoreCase) && l.Quantity > 0)
                .OrderBy(l => l.CreatedDate)
                .ToList();

            decimal available = matchingLots.Sum(l => l.Quantity);
            bool isEnough = available >= required;
            if (!isEnough) hasEnoughStock = false;

            // Оценка себестоимости по FIFO
            decimal remaining = required;
            foreach (var lot in matchingLots)
            {
                if (remaining <= 0m) break;
                decimal take = Math.Min(lot.Quantity, remaining);
                totalCost += take * lot.UnitPrice;
                remaining -= take;
            }

            string nameDisplay = $"{ing.Name} ({ing.UnitOfMeasureCode})";
            string stockDisplay = $"{required:0.###} / {available:0.###} {(isEnough ? "✓" : "✕")}";
            Brush statusBrush = isEnough ? Brushes.SeaGreen : Brushes.IndianRed;

            IngredientPreviews.Add(new IngredientPreviewItem(nameDisplay, stockDisplay, statusBrush));
        }

        decimal finalCost = totalCost * (1m + overheadPct / 100m);
        decimal unitCost = outputQty > 0m ? finalCost / outputQty : 0m;
        EstimatedCostTextBlock.Text = $"${finalCost:N2} (${unitCost:N2}/{selectedRecipe.UnitCode})";
        ProduceButton.IsEnabled = hasEnoughStock;
    }

    private decimal GetItemConversionFactor(RecipeIngredientDetailDto ing)
    {
        Guid? uomId = ing.RawMaterialId.HasValue
            ? _allRawMaterials.FirstOrDefault(r => r.Id == ing.RawMaterialId.Value)?.UnitOfMeasureId
            : ing.ProductId.HasValue
                ? _allProducts.FirstOrDefault(p => p.Id == ing.ProductId.Value)?.UnitOfMeasureId
                : null;

        if (!uomId.HasValue) return DEFAULT_CONVERSION_FACTOR;

        var uom = _allUnits.FirstOrDefault(u => u.Id == uomId.Value);
        if (uom == null) return DEFAULT_CONVERSION_FACTOR;

        return uom.Code.Equals("g", StringComparison.OrdinalIgnoreCase) ||
               uom.Code.Equals("ml", StringComparison.OrdinalIgnoreCase)
            ? 0.001m
            : DEFAULT_CONVERSION_FACTOR;
    }

    private async void Produce_Click(object sender, RoutedEventArgs e)
    {
        if (RecipeComboBox.SelectedItem is not SemiFinishedRecipeItem selectedRecipe ||
            SourceWarehouseComboBox.SelectedValue is not Guid sourceWarehouseId || sourceWarehouseId == Guid.Empty ||
            DestinationWarehouseComboBox.SelectedValue is not Guid destWarehouseId || destWarehouseId == Guid.Empty ||
            !TryParseDecimal(OutputQuantityTextBox.Text, out var outputQty) || outputQty <= 0m)
        {
            SetStatus(Get("UI_MSG_INVALID_INPUT_FIELDS"), Brushes.Red);
            return;
        }

        TryParseDecimal(OverheadTextBox.Text, out var overheadPct);
        int? shelfLifeDays = int.TryParse(ShelfLifeTextBox.Text.Trim(), out var parsedDays) && parsedDays > 0
            ? parsedDays
            : null;

        var payload = new
        {
            RecipeId = selectedRecipe.Id,
            SourceWarehouseId = sourceWarehouseId,
            DestinationWarehouseId = destWarehouseId,
            OutputQuantity = outputQty,
            OverheadPercentage = overheadPct,
            BatchNumber = BatchNumberTextBox.Text.Trim(),
            ShelfLifeDays = shelfLifeDays
        };

        var (isSuccess, response) = await ApiService.Instance.PostAndReadAsync(
            ApiEndpoints.Inventory.STOCK_LOTS_SEMI_FINISHED,
            payload);

        if (isSuccess)
        {
            var msg = Get("SF_MSG_PRODUCED_SUCCESS");
            SetStatus(msg, Brushes.Green);
            AlertWindow.ShowSuccess(Window.GetWindow(this), msg);

            BatchNumberTextBox.Text = GenerateDefaultBatchNumber();
            await LoadSemiFinishedLotsAsync();
            await RefreshSourceWarehouseLotsAndPreviewAsync();
        }
        else
        {
            SetStatus(response, Brushes.Red);
            AlertWindow.ShowError(Window.GetWindow(this), response);
        }
    }

    private void FilterWarehouseComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoading) return;
        ApplyWarehouseFilter();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await LoadSemiFinishedLotsAsync();
        await RefreshSourceWarehouseLotsAndPreviewAsync();
    }

    private static string GenerateDefaultBatchNumber() =>
        $"{BATCH_PREFIX}{DateTime.Now.ToString(BATCH_DATE_FORMAT)}-{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}";

    private void SetStatus(string text, Brush brush)
    {
        StatusTextBlock.Text = text;
        StatusTextBlock.Foreground = brush;
    }

    private static bool TryParseDecimal(string? raw, out decimal result)
    {
        var normalized = (raw ?? string.Empty).Replace(',', '.').Trim();
        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out result);
    }

    public sealed record SemiFinishedRecipeItem(
        Guid Id,
        string DisplayName,
        RecipeDto Recipe,
        string UnitCode
    );

    public sealed record IngredientPreviewItem(
        string NameDisplay,
        string StockStatusDisplay,
        Brush StatusBrush
    );
}