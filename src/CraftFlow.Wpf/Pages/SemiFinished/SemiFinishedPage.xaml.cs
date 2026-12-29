using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Pages;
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
    private const string WAREHOUSE_LOCATIONS_FMT = "{0}?warehouseId={1}";
    private const string BATCH_PREFIX = "SF-";
    private const string BATCH_DATE_FORMAT = "ddMMyy";

    private const string KEY_MSG_WRITEOFF_SUCCESS = "WRITEOFF_MSG_LOT_SUCCESS";
    private const string KEY_ERR_INVALID_INPUT = "UI_MSG_INVALID_INPUT_FIELDS";

    private const string CODE_GRAM = "g";
    private const string CODE_MILLILITER = "ml";
    private const decimal FACTOR_BASE = 1.0m;
    private const decimal FACTOR_MILLI = 0.001m;
    private const decimal QUANTITY_EPSILON = 0.0001m;

    public ObservableCollection<SemiFinishedRecipeItem> Recipes { get; } = [];
    public ObservableCollection<LookupItem> Warehouses { get; } = [];
    public ObservableCollection<LookupItem> FilterWarehouses { get; } = [];
    public ObservableCollection<DestinationLocationItem> DestinationLocations { get; } = [];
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
        DestinationLocationComboBox.ItemsSource = DestinationLocations;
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
            await LoadDestinationLocationsAsync();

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

    private async Task LoadDestinationLocationsAsync()
    {
        var previousSelectedId = DestinationLocationComboBox.SelectedValue as Guid?;

        DestinationLocations.Clear();
        DestinationLocations.Add(new DestinationLocationItem(
            Guid.Empty,
            Get("SF_OPTION_NO_LOCATION"),
            null,
            string.Empty));

        if (DestinationWarehouseComboBox.SelectedValue is Guid warehouseId && warehouseId != Guid.Empty)
        {
            var url = string.Format(WAREHOUSE_LOCATIONS_FMT, ApiEndpoints.Inventory.WAREHOUSES_LOCATIONS, warehouseId);
            var locations = await ApiService.Instance.GetAsync<List<StorageLocationDto>>(url) ?? [];

            foreach (var loc in locations.Where(l =>
                l.LocationType != StorageLocationType.BREWING_VESSEL &&
                l.Status == StorageLocationStatus.AVAILABLE))
            {
                decimal? free = loc.Capacity.HasValue
                    ? Math.Max(0m, loc.Capacity.Value - loc.CurrentVolume)
                    : null;

                string capText = loc.Capacity.HasValue
                    ? $" [{free:0.###} / {loc.Capacity.Value:0.###} {loc.UnitOfMeasure}]"
                    : string.Empty;

                DestinationLocations.Add(new DestinationLocationItem(
                    loc.Id,
                    $"{loc.Name}{capText}",
                    free,
                    loc.UnitOfMeasure ?? string.Empty));
            }
        }

        if (previousSelectedId.HasValue && DestinationLocations.Any(l => l.Id == previousSelectedId.Value))
        {
            DestinationLocationComboBox.SelectedValue = previousSelectedId.Value;
        }
        else
        {
            DestinationLocationComboBox.SelectedIndex = 0;
        }
    }

    private async Task LoadSemiFinishedLotsAsync()
    {
        var selectedId = (SemiFinishedLotsDataGrid.SelectedItem as StockLotDto)?.Id;
        var url = string.Format(SEMI_FINISHED_LOTS_ENDPOINT_FMT, ApiEndpoints.Inventory.STOCK_LOTS);
        _allSemiFinishedLots = await ApiService.Instance.GetAsync<List<StockLotDto>>(url) ?? [];
        ApplyWarehouseFilter(selectedId);
    }

    private void ApplyWarehouseFilter(Guid? preserveSelectedId = null)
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

        if (preserveSelectedId.HasValue)
        {
            SemiFinishedLotsDataGrid.SelectedItem = SemiFinishedLots.FirstOrDefault(l => l.Id == preserveSelectedId.Value);
        }

        UpdateWriteOffButtonState();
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

    private async void DestinationWarehouseComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoading) return;
        await LoadDestinationLocationsAsync();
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
            UpdateLocationCapacityStatus(0m);
            ProduceButton.IsEnabled = false;
            return;
        }

        TryParseDecimal(OverheadTextBox.Text, out var overheadPct);
        if (overheadPct < 0m) overheadPct = 0m;

        decimal multiplier = outputQty / selectedRecipe.Recipe.TargetOutputQuantity;
        decimal totalCost = 0m;
        bool hasEnoughStock = true;

        foreach (var ing in selectedRecipe.Recipe.Ingredients)
        {
            string ingUomCode = ResolveIngredientUomCode(ing);
            decimal requiredInIngUom = ing.Quantity * multiplier;

            var matchingLots = _sourceWarehouseLots
                .Where(l => string.Equals(l.ItemName, ing.Name, StringComparison.OrdinalIgnoreCase) && l.Quantity > 0)
                .OrderBy(l => l.CreatedDate)
                .ToList();

            decimal availableInIngUom = matchingLots
                .Sum(l => ConvertQuantity(l.Quantity, l.UnitOfMeasureCode, ingUomCode));

            bool isEnough = availableInIngUom + QUANTITY_EPSILON >= requiredInIngUom;
            if (!isEnough) hasEnoughStock = false;

            decimal remainingInIngUom = requiredInIngUom;
            foreach (var lot in matchingLots)
            {
                if (remainingInIngUom <= QUANTITY_EPSILON) break;

                decimal neededInLotUom = ConvertQuantity(remainingInIngUom, ingUomCode, lot.UnitOfMeasureCode);
                decimal takeInLotUom = Math.Min(lot.Quantity, neededInLotUom);

                totalCost += takeInLotUom * lot.UnitPrice;
                remainingInIngUom -= ConvertQuantity(takeInLotUom, lot.UnitOfMeasureCode, ingUomCode);
            }

            string nameDisplay = $"{ing.Name} ({ingUomCode})";
            string stockDisplay = $"{requiredInIngUom:0.###} / {availableInIngUom:0.###} {(isEnough ? "✓" : "✕")}";
            Brush statusBrush = isEnough ? Brushes.SeaGreen : Brushes.IndianRed;

            IngredientPreviews.Add(new IngredientPreviewItem(nameDisplay, stockDisplay, statusBrush));
        }

        bool hasLocationCapacity = UpdateLocationCapacityStatus(outputQty);

        decimal finalCost = totalCost * (1m + overheadPct / 100m);
        decimal unitCost = outputQty > 0m ? finalCost / outputQty : 0m;
        EstimatedCostTextBlock.Text = $"${finalCost:N2} (${unitCost:N2}/{selectedRecipe.UnitCode})";
        ProduceButton.IsEnabled = hasEnoughStock && hasLocationCapacity;
    }

    private bool UpdateLocationCapacityStatus(decimal outputQty)
    {
        if (LocationCapacityWarningTextBlock == null) return true;

        if (DestinationLocationComboBox.SelectedItem is not DestinationLocationItem selectedLocation ||
            selectedLocation.Id == Guid.Empty ||
            !selectedLocation.FreeCapacity.HasValue ||
            outputQty <= 0m)
        {
            LocationCapacityWarningTextBlock.Visibility = Visibility.Collapsed;
            return true;
        }

        bool fits = selectedLocation.FreeCapacity.Value + QUANTITY_EPSILON >= outputQty;
        LocationCapacityWarningTextBlock.Visibility = Visibility.Visible;

        if (fits)
        {
            LocationCapacityWarningTextBlock.Text = string.Format(
                Get("SF_LOCATION_CAPACITY_OK_FMT"),
                selectedLocation.FreeCapacity.Value,
                selectedLocation.UnitCode);
            LocationCapacityWarningTextBlock.Foreground = Brushes.SeaGreen;
        }
        else
        {
            LocationCapacityWarningTextBlock.Text = string.Format(
                Get("SF_LOCATION_CAPACITY_EXCEEDED_FMT"),
                outputQty,
                selectedLocation.FreeCapacity.Value,
                selectedLocation.UnitCode);
            LocationCapacityWarningTextBlock.Foreground = Brushes.IndianRed;
        }

        return fits;
    }

    private string ResolveIngredientUomCode(RecipeIngredientDetailDto ing)
    {
        if (!string.IsNullOrWhiteSpace(ing.UnitOfMeasureCode))
            return ing.UnitOfMeasureCode;

        Guid? uomId = ing.RawMaterialId.HasValue
            ? _allRawMaterials.FirstOrDefault(r => r.Id == ing.RawMaterialId.Value)?.UnitOfMeasureId
            : ing.ProductId.HasValue
                ? _allProducts.FirstOrDefault(p => p.Id == ing.ProductId.Value)?.UnitOfMeasureId
                : null;

        if (!uomId.HasValue) return string.Empty;

        return _allUnits.FirstOrDefault(u => u.Id == uomId.Value)?.Code ?? string.Empty;
    }

    private static decimal ConvertQuantity(decimal quantity, string? fromCode, string? toCode)
    {
        if (string.IsNullOrWhiteSpace(fromCode) ||
            string.IsNullOrWhiteSpace(toCode) ||
            string.Equals(fromCode, toCode, StringComparison.OrdinalIgnoreCase))
        {
            return quantity;
        }

        decimal fromFactor = GetUnitFactor(fromCode);
        decimal toFactor = GetUnitFactor(toCode);

        return (quantity * fromFactor) / toFactor;
    }

    private static decimal GetUnitFactor(string code) =>
        code.Equals(CODE_GRAM, StringComparison.OrdinalIgnoreCase) ||
        code.Equals(CODE_MILLILITER, StringComparison.OrdinalIgnoreCase)
            ? FACTOR_MILLI
            : FACTOR_BASE;

    private async void Produce_Click(object sender, RoutedEventArgs e)
    {
        if (RecipeComboBox.SelectedItem is not SemiFinishedRecipeItem selectedRecipe ||
            SourceWarehouseComboBox.SelectedValue is not Guid sourceWarehouseId || sourceWarehouseId == Guid.Empty ||
            DestinationWarehouseComboBox.SelectedValue is not Guid destWarehouseId || destWarehouseId == Guid.Empty ||
            !TryParseDecimal(OutputQuantityTextBox.Text, out var outputQty) || outputQty <= 0m)
        {
            SetStatus(Get(KEY_ERR_INVALID_INPUT), Brushes.Red);
            return;
        }

        TryParseDecimal(OverheadTextBox.Text, out var overheadPct);
        int? shelfLifeDays = int.TryParse(ShelfLifeTextBox.Text.Trim(), out var parsedDays) && parsedDays > 0
            ? parsedDays
            : null;

        Guid? storageLocationId = DestinationLocationComboBox.SelectedValue is Guid locId && locId != Guid.Empty
            ? locId
            : null;

        var payload = new
        {
            RecipeId = selectedRecipe.Id,
            SourceWarehouseId = sourceWarehouseId,
            DestinationWarehouseId = destWarehouseId,
            OutputQuantity = outputQty,
            OverheadPercentage = overheadPct,
            BatchNumber = BatchNumberTextBox.Text.Trim(),
            ShelfLifeDays = shelfLifeDays,
            StorageLocationId = storageLocationId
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
            await LoadDestinationLocationsAsync();
            await RefreshSourceWarehouseLotsAndPreviewAsync();
        }
        else
        {
            SetStatus(response, Brushes.Red);
            AlertWindow.ShowError(Window.GetWindow(this), response);
        }
    }

    private void SemiFinishedLotsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateWriteOffButtonState();
    }

    private void UpdateWriteOffButtonState()
    {
        if (WriteOffButton == null) return;
        WriteOffButton.IsEnabled = SemiFinishedLotsDataGrid.SelectedItem is StockLotDto lot && lot.Quantity > 0m;
    }

    private async void WriteOff_Click(object sender, RoutedEventArgs e)
    {
        if (SemiFinishedLotsDataGrid.SelectedItem is not StockLotDto selectedLot || selectedLot.Quantity <= 0m)
        {
            SetStatus(Get(KEY_ERR_INVALID_INPUT), Brushes.Red);
            return;
        }

        var lotTitle = string.IsNullOrWhiteSpace(selectedLot.BatchNumber)
            ? selectedLot.ItemName
            : $"{selectedLot.BatchNumber} — {selectedLot.ItemName}";

        var locationTitle = string.IsNullOrWhiteSpace(selectedLot.StorageLocationsInfo)
            ? selectedLot.WarehouseName
            : $"{selectedLot.WarehouseName} / {selectedLot.StorageLocationsInfo}";

        var dialog = new WriteOffDialog(lotTitle, locationTitle, selectedLot.Quantity)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() != true)
            return;

        var (isSuccess, response) = await ApiService.Instance.PostAndReadAsync(
            ApiEndpoints.Inventory.STOCK_LOTS_WRITE_OFF,
            new
            {
                StockLotId = selectedLot.Id,
                QuantityToWriteOff = dialog.QuantityToWriteOff,
                Reason = dialog.Reason
            });

        if (isSuccess)
        {
            SetStatus(Get(KEY_MSG_WRITEOFF_SUCCESS), Brushes.OrangeRed);
            await LoadSemiFinishedLotsAsync();
            await LoadDestinationLocationsAsync();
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
        await LoadDestinationLocationsAsync();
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

    public sealed record DestinationLocationItem(
        Guid Id,
        string DisplayName,
        decimal? FreeCapacity,
        string UnitCode
    );

    public sealed record IngredientPreviewItem(
        string NameDisplay,
        string StockStatusDisplay,
        Brush StatusBrush
    );
}