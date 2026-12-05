using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog.Inventory;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Production;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.CheeseMaking.Controls.Windows;

public partial class StartBatchWindow : Window
{
    public ObservableCollection<LookupItem> RawMaterialWarehouses { get; } = [];
    public ObservableCollection<LookupItem> BreweryWarehouses { get; } = [];
    public ObservableCollection<LookupItem> DestinationWarehouses { get; } = [];
    public ObservableCollection<LookupItem> EquipmentLocations { get; } = [];
    public ObservableCollection<LookupItem> ResponsibleUsers { get; } = [];
    public ObservableCollection<LookupItem> Recipes { get; } = [];

    public class RequirementItemUiModel
    {
        public string MaterialName { get; set; } = string.Empty;
        public decimal RequiredQty { get; set; }
        public decimal AvailableQty { get; set; }
        public bool IsSufficient { get; set; }

        public string FormattedInfo =>
            $"{MaterialName}: {Get("CHEESE_BREWHOUSE_LABEL_REQ_NEED")} {RequiredQty:0.####} | {Get("CHEESE_BREWHOUSE_LABEL_REQ_AVAIL")} {AvailableQty:0.####} {(IsSufficient ? "✔" : "❌")}";
    }

    private readonly ObservableCollection<RequirementItemUiModel> _uiRequirements = [];
    private readonly AppModule _targetModule;
    private bool _isInitializing = true;

    public StartBatchWindow(AppModule targetModule = AppModule.CHEESE_MAKING)
    {
        _targetModule = targetModule;
        InitializeComponent();

        RawWarehouseComboBox.ItemsSource = RawMaterialWarehouses;
        BreweryWarehouseComboBox.ItemsSource = BreweryWarehouses;
        DestinationWarehouseComboBox.ItemsSource = DestinationWarehouses;
        EquipmentLocationComboBox.ItemsSource = EquipmentLocations;
        ResponsibleUserComboBox.ItemsSource = ResponsibleUsers;
        BatchRecipeComboBox.ItemsSource = Recipes;
        RequirementsListBox.ItemsSource = _uiRequirements;

        GenerateDefaultBatchName();
        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        _isInitializing = true;
        try
        {
            var warehouses = await ApiService.Instance.GetAsync<List<WarehouseDto>>(InventoryConstants.WAREHOUSES) ?? [];

            RawMaterialWarehouses.Clear();
            BreweryWarehouses.Clear();
            DestinationWarehouses.Clear();

            foreach (var w in warehouses)
            {
                var item = new LookupItem(w.Id, w.Name);

                if (w.Type == WarehouseType.PRODUCTION_WORKSHOP)
                {
                    BreweryWarehouses.Add(item);
                }
                else
                {
                    RawMaterialWarehouses.Add(item);
                    DestinationWarehouses.Add(item);
                }
            }

            if (BreweryWarehouses.Count == 0)
                warehouses.ForEach(w => BreweryWarehouses.Add(new LookupItem(w.Id, w.Name)));

            if (RawMaterialWarehouses.Count == 0)
                warehouses.ForEach(w => RawMaterialWarehouses.Add(new LookupItem(w.Id, w.Name)));

            var recipes = await ApiService.Instance.GetAsync<List<LookupDto>>($"{CatalogConstants.RECIPES}?includeArchived=false&module={_targetModule}");
            Recipes.Clear();
            recipes?.ForEach(r => Recipes.Add(new LookupItem(r.Id, r.Name)));

            var usersLookup = await ApiService.Instance.GetAsync<List<LookupDto>>($"{IdentityConstants.USERS}/lookup");
            ResponsibleUsers.Clear();
            ResponsibleUsers.Add(new LookupItem(Guid.Empty, Get("CHEESE_BREWHOUSE_RESPONSIBLE_CURRENT_USER")));
            usersLookup?.ForEach(u => ResponsibleUsers.Add(new LookupItem(u.Id, u.Name)));
            ResponsibleUserComboBox.SelectedIndex = 0;

            if (Recipes.Count > 0)
                BatchRecipeComboBox.SelectedIndex = 0;

            if (RawMaterialWarehouses.Count > 0)
                RawWarehouseComboBox.SelectedIndex = 0;

            if (BreweryWarehouses.Count > 0)
                BreweryWarehouseComboBox.SelectedIndex = 0;

            if (DestinationWarehouses.Count > 0)
                DestinationWarehouseComboBox.SelectedIndex = DestinationWarehouses.Count > 1 ? 1 : 0;

            if (BreweryWarehouseComboBox.SelectedValue is Guid selectedBreweryId && selectedBreweryId != Guid.Empty)
            {
                await LoadEquipmentLocationsAsync(selectedBreweryId);
            }
        }
        catch (Exception ex)
        {
            SetStatusFormatted("UI_ERR_DATA_LOAD_FMT", Brushes.Red, ex.Message);
        }
        finally
        {
            _isInitializing = false;
            BatchInputs_Changed(this, null!);
        }
    }

    private async void BreweryWarehouseComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BreweryWarehouseComboBox.SelectedValue is Guid breweryWarehouseId && breweryWarehouseId != Guid.Empty)
        {
            await LoadEquipmentLocationsAsync(breweryWarehouseId);
        }
        else
        {
            EquipmentLocations.Clear();
        }
    }

    private async Task LoadEquipmentLocationsAsync(Guid warehouseId)
    {
        try
        {
            var url = $"{InventoryConstants.WAREHOUSES_LOCATIONS}?warehouseId={warehouseId}";
            var locations = await ApiService.Instance.GetAsync<List<StorageLocationDto>>(url);

            EquipmentLocations.Clear();

            if (locations != null && locations.Count > 0)
            {
                var validLocations = locations.Where(l =>
                    l.LocationType == StorageLocationType.BREWING_VESSEL
                    || l.LocationType == StorageLocationType.VAT_TANK
                    || l.LocationType == StorageLocationType.CONTAINER
                ).ToList();

                if (validLocations.Count == 0)
                    validLocations = locations;

                var availableLocations = validLocations
                    .Where(l => l.Status == StorageLocationStatus.AVAILABLE || string.Equals(l.Status.ToString(), "AVAILABLE", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                var defaultUnit = Get("UI_UNIT_LITERS");
                foreach (var l in availableLocations)
                {
                    var capacityText = l.Capacity.HasValue ? $" ({l.Capacity.Value:0.##} {l.UnitOfMeasure ?? defaultUnit})" : string.Empty;
                    EquipmentLocations.Add(new LookupItem(l.Id, $"{l.Name}{capacityText}"));
                }

                if (EquipmentLocations.Count > 0)
                    EquipmentLocationComboBox.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            SetStatusFormatted("CHEESE_BREWHOUSE_ERR_EQUIPMENT_LOAD_FMT", Brushes.Red, ex.Message);
        }
    }

    private async void QuickCreateEquipment_Click(object sender, RoutedEventArgs e)
    {
        Guid? currentWarehouseId = BreweryWarehouseComboBox.SelectedValue as Guid?;

        var dialog = new CreateStorageLocationWindow(currentWarehouseId)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true && currentWarehouseId.HasValue && currentWarehouseId != Guid.Empty)
        {
            await LoadEquipmentLocationsAsync(currentWarehouseId.Value);
        }
    }

    private static bool TryParseDecimal(string text, out decimal result)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            result = 0;
            return false;
        }

        var normalized = text.Trim().Replace('.', ',');
        if (decimal.TryParse(normalized, out result)) return true;

        normalized = text.Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out result);
    }

    private void GenerateDefaultBatchName()
    {
        var shortCode = Guid.NewGuid().ToString()[..8].ToUpperInvariant();
        BatchNameTextBox.Text = string.Concat("BATCH-", shortCode);
    }

    private async void BatchInputs_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || EstimatedCostTextBlock == null || RequirementsListBox == null) return;

        if (BatchRecipeComboBox?.SelectedValue is not Guid recipeId || recipeId == Guid.Empty ||
            RawWarehouseComboBox?.SelectedValue is not Guid warehouseId || warehouseId == Guid.Empty ||
            !TryParseDecimal(BatchQuantityTextBox?.Text ?? string.Empty, out var plannedQty) || plannedQty <= 0)
        {
            _uiRequirements.Clear();
            EstimatedCostTextBlock.Text = "$ 0.00";
            return;
        }

        try
        {
            var qtyStr = plannedQty.ToString(CultureInfo.InvariantCulture);

            var calc = await ApiService.Instance.GetAsync<List<RequirementCalculationDto>>(
                $"{ProductionConstants.CALCULATE_REQUIREMENTS}?recipeId={recipeId}&warehouseId={warehouseId}&plannedQty={qtyStr}");

            _uiRequirements.Clear();

            if (calc != null)
            {
                foreach (var req in calc)
                {
                    _uiRequirements.Add(new RequirementItemUiModel
                    {
                        MaterialName = req.MaterialName,
                        RequiredQty = req.RequiredQty,
                        AvailableQty = req.AvailableQty,
                        IsSufficient = req.IsSufficient
                    });
                }
            }

            var estimatedCost = await ApiService.Instance.GetAsync<decimal>(
                $"{ProductionConstants.ESTIMATE_COST}?recipeId={recipeId}&plannedQty={qtyStr}");

            EstimatedCostTextBlock.Text = $"$ {estimatedCost:F2}";
        }
        catch { }
    }

    private async void CalculateMaxQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (BatchRecipeComboBox.SelectedValue is not Guid recipeId ||
            RawWarehouseComboBox.SelectedValue is not Guid warehouseId)
        {
            SetStatus("UI_ERR_INVALID_INPUT_FIELDS", Brushes.Red);
            return;
        }

        try
        {
            var maxQty = await ApiService.Instance.GetAsync<decimal>(
                $"{ProductionConstants.CALCULATE_MAX_OUTPUT}?recipeId={recipeId}&warehouseId={warehouseId}");

            if (maxQty > 0)
            {
                var roundedQty = Math.Round(maxQty, 2);
                BatchQuantityTextBox.Text = roundedQty.ToString("0.##", CultureInfo.InvariantCulture);
                BatchInputs_Changed(this, null!);
                SetStatusFormatted("CHEESE_BREWHOUSE_MSG_MAX_CALCULATED_FMT", Brushes.Green, roundedQty);
            }
            else
            {
                SetStatus("CHEESE_BREWHOUSE_ERR_INSUFFICIENT_RAW_MATERIAL", Brushes.OrangeRed);
            }
        }
        catch (Exception ex)
        {
            SetStatusFormatted("CHEESE_BREWHOUSE_ERR_CALC_FMT", Brushes.Red, ex.Message);
        }
    }

    private void PrintRecipeCard_Click(object sender, RoutedEventArgs e)
    {
        if (_uiRequirements.Count == 0)
        {
            SetStatus("CHEESE_BREWHOUSE_ERR_RECIPE_CARD_EMPTY", Brushes.Red);
            return;
        }

        var recipeName = (BatchRecipeComboBox.SelectedItem as LookupItem)?.Name ?? Get("CHEESE_BREWHOUSE_LABEL_RECIPE_DEFAULT");
        var printDialog = new PrintDialog();

        if (printDialog.ShowDialog() == true)
        {
            var flowDocument = new FlowDocument
            {
                PagePadding = new Thickness(50),
                ColumnWidth = printDialog.PrintableAreaWidth
            };

            flowDocument.Blocks.Add(new Paragraph(
                new Run($"{Get("CHEESE_BREWHOUSE_TITLE_RECIPE_CARD")}: {recipeName.ToUpper()}"))
            {
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center
            });

            flowDocument.Blocks.Add(new Paragraph(
                new Run($"{Get("CHEESE_BREWHOUSE_LABEL_PRINT_DATE")}: {DateTime.Now:dd.MM.yyyy HH:mm} | {Get("CHEESE_BREWHOUSE_COL_BATCH_NAME")}: {BatchNameTextBox.Text} | {Get("CHEESE_BREWHOUSE_LABEL_VOLUME")}: {BatchQuantityTextBox.Text}"))
            {
                FontSize = 12,
                FontStyle = FontStyles.Italic,
                TextAlignment = TextAlignment.Center
            });

            var list = new List();
            foreach (var req in _uiRequirements)
            {
                list.ListItems.Add(new ListItem(
                    new Paragraph(
                        new Run($"{req.MaterialName}: {req.RequiredQty:0.####} ({Get("CHEESE_BREWHOUSE_LABEL_REQ_AVAIL")} {req.AvailableQty:0.####})"))
                    { FontSize = 14 }));
            }

            flowDocument.Blocks.Add(list);

            var idp = ((IDocumentPaginatorSource)flowDocument).DocumentPaginator;
            printDialog.PrintDocument(idp, recipeName);
        }
    }

    private async void StartBatch_Click(object sender, RoutedEventArgs e)
    {
        if (BatchRecipeComboBox.SelectedValue is not Guid recipeId ||
            RawWarehouseComboBox.SelectedValue is not Guid rawWarehouseId ||
            DestinationWarehouseComboBox.SelectedValue is not Guid destWarehouseId ||
            EquipmentLocationComboBox.SelectedValue is not Guid equipmentLocationId ||
            !TryParseDecimal(BatchQuantityTextBox.Text, out var plannedQuantity) || plannedQuantity <= 0)
        {
            SetStatus("UI_ERR_INVALID_INPUT_FIELDS", Brushes.Red);
            return;
        }

        StartBatchButton.IsEnabled = false;
        try
        {
            var customName = BatchNameTextBox.Text?.Trim();
            Guid? responsibleUserId = ResponsibleUserComboBox.SelectedValue is Guid selectedUserId && selectedUserId != Guid.Empty
                ? selectedUserId
                : null;

            var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ProductionConstants.BATCHES_START, new
            {
                RecipeId = recipeId,
                WarehouseId = rawWarehouseId,
                DestinationWarehouseId = destWarehouseId,
                EquipmentLocationId = equipmentLocationId,
                PlannedOutputQuantity = plannedQuantity,
                Name = string.IsNullOrWhiteSpace(customName) ? null : customName,
                ResponsibleUserId = responsibleUserId
            });

            if (isSuccess)
            {
                DialogResult = true;
            }
            else
            {
                StatusTextBlock.Foreground = Brushes.Red;
                StatusTextBlock.Text = contentOrError.Trim('"');
            }
        }
        finally
        {
            StartBatchButton.IsEnabled = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void SetStatus(string resourceKey, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = Get(resourceKey);
    }

    private void SetStatusFormatted(string resourceKey, Brush color, params object[] args)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = string.Format(Get(resourceKey), args);
    }
}