using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Pages.ProductionSettings;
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
    private const string BATCH_NAME_PREFIX = "BATCH-";
    private const string STATUS_AVAILABLE = "AVAILABLE";
    private const string ZERO_COST_DISPLAY = " 0.00";
    private const string SEGMENT_LOOKUP = "lookup";
    private const string DATE_FORMAT_FULL = "dd.MM.yyyy HH:mm";

    private const string KEY_ERR_DATA_LOAD_FMT = "UI_ERR_DATA_LOAD_FMT";
    private const string KEY_ERR_INVALID_INPUT = "UI_MSG_INVALID_INPUT_FIELDS";
    private const string KEY_ERR_EQUIPMENT_LOAD_FMT = "CHEESE_BREWHOUSE_ERR_EQUIPMENT_LOAD_FMT";
    private const string KEY_MSG_MAX_CALC_FMT = "CHEESE_BREWHOUSE_MSG_MAX_CALCULATED_FMT";
    private const string KEY_ERR_INSUFFICIENT_RAW = "CHEESE_BREWHOUSE_ERR_INSUFFICIENT_RAW_MATERIAL";
    private const string KEY_ERR_CALC_FMT = "CHEESE_BREWHOUSE_ERR_CALC_FMT";
    private const string KEY_ERR_CARD_EMPTY = "CHEESE_BREWHOUSE_ERR_RECIPE_CARD_EMPTY";
    private const string KEY_CURRENT_USER = "CHEESE_BREWHOUSE_RESPONSIBLE_CURRENT_USER";
    private const string KEY_UNIT_LITERS = "UOM_L";
    private const string KEY_RECIPE_DEFAULT = "CHEESE_BREWHOUSE_LABEL_RECIPE_DEFAULT";
    private const string KEY_TITLE_RECIPE_CARD = "CHEESE_BREWHOUSE_TITLE_RECIPE_CARD";
    private const string KEY_PRINT_DATE = "CHEESE_BREWHOUSE_LABEL_PRINT_DATE";
    private const string KEY_COL_BATCH_NAME = "CHEESE_BREWHOUSE_COL_BATCH_NAME";
    private const string KEY_LABEL_VOLUME = "CHEESE_BREWHOUSE_LABEL_VOLUME";
    private const string KEY_REQ_AVAIL = "CHEESE_BREWHOUSE_LABEL_REQ_AVAIL";

    public ObservableCollection<LookupItem> RawMaterialWarehouses { get; } = [];
    public ObservableCollection<LookupItem> BreweryWarehouses { get; } = [];
    public ObservableCollection<LookupItem> DestinationWarehouses { get; } = [];
    public ObservableCollection<LookupItem> EquipmentLocations { get; } = [];
    public ObservableCollection<LookupItem> ResponsibleUsers { get; } = [];
    public ObservableCollection<LookupItem> Recipes { get; } = [];

    public class RequirementItemUiModel
    {
        private const string KEY_REQ_NEED = "CHEESE_BREWHOUSE_LABEL_REQ_NEED";
        private const string KEY_REQ_AVAIL_INNER = "CHEESE_BREWHOUSE_LABEL_REQ_AVAIL";

        public string MaterialName { get; set; } = string.Empty;
        public decimal RequiredQty { get; set; }
        public decimal AvailableQty { get; set; }
        public bool IsSufficient { get; set; }

        public string FormattedInfo =>
            $"{MaterialName}: {Get(KEY_REQ_NEED)} {RequiredQty:0.####} | {Get(KEY_REQ_AVAIL_INNER)} {AvailableQty:0.####} {(IsSufficient ? "✔" : "❌")}";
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
            var warehouses = await ApiService.Instance.GetAsync<List<WarehouseDto>>(ApiEndpoints.Inventory.WAREHOUSES) ?? [];

            RawMaterialWarehouses.Clear();
            BreweryWarehouses.Clear();
            DestinationWarehouses.Clear();

            foreach (var w in warehouses)
            {
                var item = new LookupItem(w.Id, w.Name);

                if (w.Type == WarehouseType.PRODUCTION_WORKSHOP)
                {
                    if (w.TargetModule == null || w.TargetModule == _targetModule)
                    {
                        BreweryWarehouses.Add(item);
                    }
                }
                else
                {
                    RawMaterialWarehouses.Add(item);
                    DestinationWarehouses.Add(item);
                }
            }

            if (BreweryWarehouses.Count == 0)
            {
                warehouses
                    .Where(w => w.TargetModule == null || w.TargetModule == _targetModule)
                    .ToList()
                    .ForEach(w => BreweryWarehouses.Add(new LookupItem(w.Id, w.Name)));
            }

            if (RawMaterialWarehouses.Count == 0)
                warehouses.ForEach(w => RawMaterialWarehouses.Add(new LookupItem(w.Id, w.Name)));

            var recipes = await ApiService.Instance.GetAsync<List<LookupDto>>(
                $"{ApiEndpoints.Catalog.RECIPES}?includeArchived=false&module={_targetModule}&isSemiFinished=false");

            Recipes.Clear();
            recipes?.ForEach(r => Recipes.Add(new LookupItem(r.Id, r.Name)));

            var usersLookup = await ApiService.Instance.GetAsync<List<LookupDto>>($"{ApiEndpoints.Accounts.USERS}/{SEGMENT_LOOKUP}");
            ResponsibleUsers.Clear();
            ResponsibleUsers.Add(new LookupItem(Guid.Empty, Get(KEY_CURRENT_USER)));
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
            SetStatusFormatted(KEY_ERR_DATA_LOAD_FMT, Brushes.Red, ex.Message);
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
            var url = $"{ApiEndpoints.Inventory.WAREHOUSES_LOCATIONS}?warehouseId={warehouseId}";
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
                    .Where(l => l.Status == StorageLocationStatus.AVAILABLE || string.Equals(l.Status.ToString(), STATUS_AVAILABLE, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                var defaultUnit = Get(KEY_UNIT_LITERS);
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
            SetStatusFormatted(KEY_ERR_EQUIPMENT_LOAD_FMT, Brushes.Red, ex.Message);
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
        BatchNameTextBox.Text = string.Concat(BATCH_NAME_PREFIX, shortCode);
    }

    private async void BatchInputs_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || EstimatedCostTextBlock == null || RequirementsListBox == null) return;

        if (BatchRecipeComboBox?.SelectedValue is not Guid recipeId || recipeId == Guid.Empty ||
            RawWarehouseComboBox?.SelectedValue is not Guid warehouseId || warehouseId == Guid.Empty ||
            !TryParseDecimal(BatchQuantityTextBox?.Text ?? string.Empty, out var plannedQty) || plannedQty <= 0)
        {
            _uiRequirements.Clear();
            EstimatedCostTextBlock.Text = ZERO_COST_DISPLAY;
            return;
        }

        try
        {
            var qtyStr = plannedQty.ToString(CultureInfo.InvariantCulture);

            var calc = await ApiService.Instance.GetAsync<List<RequirementCalculationDto>>(
                $"{ApiEndpoints.Mrp.CALCULATE_BATCH_REQUIREMENTS}?recipeId={recipeId}&warehouseId={warehouseId}&plannedQty={qtyStr}");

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
                $"{ApiEndpoints.Finance.ESTIMATE_COST}?recipeId={recipeId}&plannedQty={qtyStr}");

            EstimatedCostTextBlock.Text = $"$ {estimatedCost:F2}";
        }
        catch { }
    }

    private async void CalculateMaxQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (BatchRecipeComboBox.SelectedValue is not Guid recipeId ||
            RawWarehouseComboBox.SelectedValue is not Guid warehouseId)
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        try
        {
            var maxQty = await ApiService.Instance.GetAsync<decimal>(
                $"{ApiEndpoints.Mrp.CALCULATE_MAX_OUTPUT}?recipeId={recipeId}&warehouseId={warehouseId}");

            if (maxQty > 0)
            {
                var roundedQty = Math.Round(maxQty, 2);
                BatchQuantityTextBox.Text = roundedQty.ToString("0.##", CultureInfo.InvariantCulture);
                BatchInputs_Changed(this, null!);
                SetStatusFormatted(KEY_MSG_MAX_CALC_FMT, Brushes.Green, roundedQty);
            }
            else
            {
                SetStatus(KEY_ERR_INSUFFICIENT_RAW, Brushes.OrangeRed);
            }
        }
        catch (Exception ex)
        {
            SetStatusFormatted(KEY_ERR_CALC_FMT, Brushes.Red, ex.Message);
        }
    }

    private void GoToEquipment_Click(object sender, RoutedEventArgs e)
    {
        var mainWindow = Owner as MainWindow ?? Application.Current.MainWindow as MainWindow;
        DialogResult = false;
        if (mainWindow != null)
        {
            var settingsPage = new ProductionSettingsPage();
            settingsPage.InfrastructureTabItem.IsSelected = true;
            mainWindow.MainFrame.Navigate(settingsPage);
        }
    }

    private void PrintRecipeCard_Click(object sender, RoutedEventArgs e)
    {
        if (_uiRequirements.Count == 0)
        {
            SetStatus(KEY_ERR_CARD_EMPTY, Brushes.Red);
            return;
        }

        var recipeName = (BatchRecipeComboBox.SelectedItem as LookupItem)?.Name ?? Get(KEY_RECIPE_DEFAULT);
        var printDialog = new PrintDialog();

        if (printDialog.ShowDialog() == true)
        {
            var flowDocument = new FlowDocument
            {
                PagePadding = new Thickness(50),
                ColumnWidth = printDialog.PrintableAreaWidth
            };

            flowDocument.Blocks.Add(new Paragraph(
                new Run($"{Get(KEY_TITLE_RECIPE_CARD)}: {recipeName.ToUpper()}"))
            {
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center
            });

            flowDocument.Blocks.Add(new Paragraph(
                new Run($"{Get(KEY_PRINT_DATE)}: {DateTime.Now.ToString(DATE_FORMAT_FULL)} | {Get(KEY_COL_BATCH_NAME)}: {BatchNameTextBox.Text} | {Get(KEY_LABEL_VOLUME)}: {BatchQuantityTextBox.Text}"))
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
                        new Run($"{req.MaterialName}: {req.RequiredQty:0.####} ({Get(KEY_REQ_AVAIL)} {req.AvailableQty:0.####})"))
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
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        StartBatchButton.IsEnabled = false;
        try
        {
            var customName = BatchNameTextBox.Text?.Trim();
            Guid? responsibleUserId = ResponsibleUserComboBox.SelectedValue is Guid selectedUserId && selectedUserId != Guid.Empty
                ? selectedUserId
                : null;

            var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.CheeseMaking.BATCHES_START, new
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