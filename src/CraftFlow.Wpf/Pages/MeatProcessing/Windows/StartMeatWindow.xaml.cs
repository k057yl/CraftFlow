using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Models.Fermentations;
using CraftFlow.Wpf.Pages.ProductionSettings;
using CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.MeatProcessing.Windows;

public partial class StartMeatWindow : Window
{
    private const string BATCH_PREFIX = "MEAT";
    private const string DATE_FORMAT = "ddMMyy";
    private const string QTY_FORMAT = "0.##";
    private const string KEY_UNIT_KG = "UI_UNIT_KG";
    private const string KEY_ERR_DATA_LOAD = "UI_ERR_DATA_LOAD_FMT";
    private const string KEY_ERR_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";
    private const string KEY_RAW_COST_FMT = "MEAT_LABEL_RAW_COST_FMT";
    private const string KEY_MAX_CALC_FMT = "MEAT_MSG_MAX_CALCULATED_FMT";
    private const string KEY_ERR_INSUFFICIENT_RAW = "MEAT_ERR_INSUFFICIENT_RAW_MATERIAL";
    private const string KEY_ERR_CALC_FMT = "MEAT_ERR_CALC_FMT";

    public ObservableCollection<LookupItem> EquipmentLocations { get; } = [];
    public ObservableCollection<LookupItem> Recipes { get; } = [];
    private readonly ObservableCollection<RequirementItemUiModel> _uiRequirements = [];
    private bool _isInitializing = true;

    public StartMeatWindow(
        IEnumerable<LookupItem> recipes,
        IEnumerable<LookupItem> rawWarehouses,
        IEnumerable<LookupItem> workshopWarehouses,
        IEnumerable<LookupItem> destinationWarehouses)
    {
        InitializeComponent();

        foreach (var r in recipes) Recipes.Add(r);

        var rawList = rawWarehouses.ToList();
        var workshopList = workshopWarehouses.ToList();
        var destList = destinationWarehouses.ToList();

        RecipeComboBox.ItemsSource = Recipes;
        RawWarehouseComboBox.ItemsSource = rawList;
        WorkshopWarehouseComboBox.ItemsSource = workshopList;
        DestinationWarehouseComboBox.ItemsSource = destList;
        EquipmentLocationComboBox.ItemsSource = EquipmentLocations;
        RequirementsListBox.ItemsSource = _uiRequirements;

        GenerateDefaultBatchName();

        if (Recipes.Count > 0) RecipeComboBox.SelectedIndex = 0;
        if (rawList.Count > 0) RawWarehouseComboBox.SelectedIndex = 0;
        if (workshopList.Count > 0) WorkshopWarehouseComboBox.SelectedIndex = 0;
        if (destList.Count > 0) DestinationWarehouseComboBox.SelectedIndex = destList.Count > 1 ? 1 : 0;

        Loaded += async (_, _) =>
        {
            await LoadMeatRecipesAsync();

            if (WorkshopWarehouseComboBox.SelectedValue is Guid workshopId && workshopId != Guid.Empty)
                await LoadEquipmentLocationsAsync(workshopId);

            _isInitializing = false;
            await RecalculateRequirementsAsync();
        };
    }

    private async Task LoadMeatRecipesAsync()
    {
        try
        {
            var recipes = await ApiService.Instance.GetAsync<List<LookupDto>>(
                $"{ApiEndpoints.Catalog.RECIPES}?includeArchived=false&module={AppModule.MEAT_PROCESSING}&isSemiFinished=false");

            if (recipes != null)
            {
                Recipes.Clear();
                recipes.ForEach(r => Recipes.Add(new LookupItem(r.Id, r.Name)));
                if (Recipes.Count > 0) RecipeComboBox.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            SetStatus(string.Format(Get(KEY_ERR_DATA_LOAD), ex.Message), Brushes.Red);
        }
    }

    private void GenerateDefaultBatchName()
    {
        var datePart = DateTime.Now.ToString(DATE_FORMAT);
        var shortCode = Guid.NewGuid().ToString()[..4].ToUpperInvariant();
        BatchNameTextBox.Text = $"{BATCH_PREFIX}-{datePart}-{shortCode}";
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

    private async void WorkshopWarehouseComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (WorkshopWarehouseComboBox.SelectedValue is Guid warehouseId && warehouseId != Guid.Empty)
            await LoadEquipmentLocationsAsync(warehouseId);
        else
            EquipmentLocations.Clear();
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
                var availableLocations = locations
                    .Where(l => l.Status == StorageLocationStatus.AVAILABLE ||
                                string.Equals(l.Status.ToString(), nameof(StorageLocationStatus.AVAILABLE), StringComparison.OrdinalIgnoreCase))
                    .ToList();

                var defaultUnit = Get(KEY_UNIT_KG);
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
            SetStatus(string.Format(Get(KEY_ERR_DATA_LOAD), ex.Message), Brushes.Red);
        }
    }

    private async void QuickCreateEquipment_Click(object sender, RoutedEventArgs e)
    {
        var currentWarehouseId = WorkshopWarehouseComboBox.SelectedValue as Guid?;
        var dialog = new CreateStorageLocationWindow(currentWarehouseId) { Owner = this };

        if (dialog.ShowDialog() == true && currentWarehouseId.HasValue && currentWarehouseId != Guid.Empty)
            await LoadEquipmentLocationsAsync(currentWarehouseId.Value);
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

    private async void Inputs_Changed(object sender, RoutedEventArgs e)
    {
        await RecalculateRequirementsAsync();
    }

    private async Task RecalculateRequirementsAsync()
    {
        if (_isInitializing || EstimatedCostTextBlock == null || RequirementsListBox == null) return;

        if (RecipeComboBox?.SelectedValue is not Guid recipeId || recipeId == Guid.Empty ||
            RawWarehouseComboBox?.SelectedValue is not Guid warehouseId || warehouseId == Guid.Empty ||
            !TryParseDecimal(RawWeightTextBox?.Text ?? string.Empty, out var plannedQty) || plannedQty <= 0)
        {
            _uiRequirements.Clear();
            EstimatedCostTextBlock.Text = string.Format(Get(KEY_RAW_COST_FMT), 0m);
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

            EstimatedCostTextBlock.Text = string.Format(Get(KEY_RAW_COST_FMT), estimatedCost);
        }
        catch { }
    }

    private async void CalculateMaxQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (RecipeComboBox.SelectedValue is not Guid recipeId ||
            RawWarehouseComboBox.SelectedValue is not Guid warehouseId)
        {
            SetStatus(Get(KEY_ERR_INVALID_INPUT), Brushes.Red);
            return;
        }

        try
        {
            var maxQty = await ApiService.Instance.GetAsync<decimal>(
                $"{ApiEndpoints.Mrp.CALCULATE_MAX_OUTPUT}?recipeId={recipeId}&warehouseId={warehouseId}");

            if (maxQty > 0)
            {
                var roundedQty = Math.Round(maxQty, 2);
                RawWeightTextBox.Text = roundedQty.ToString(QTY_FORMAT, CultureInfo.InvariantCulture);
                SetStatus(string.Format(Get(KEY_MAX_CALC_FMT), roundedQty), Brushes.Green);
            }
            else
            {
                SetStatus(Get(KEY_ERR_INSUFFICIENT_RAW), Brushes.OrangeRed);
            }
        }
        catch (Exception ex)
        {
            SetStatus(string.Format(Get(KEY_ERR_CALC_FMT), ex.Message), Brushes.Red);
        }
    }

    private async void CreateMeatBatch_Click(object sender, RoutedEventArgs e)
    {
        if (RecipeComboBox.SelectedValue is not Guid recipeId || recipeId == Guid.Empty ||
            RawWarehouseComboBox.SelectedValue is not Guid rawWarehouseId || rawWarehouseId == Guid.Empty ||
            DestinationWarehouseComboBox.SelectedValue is not Guid destWarehouseId || destWarehouseId == Guid.Empty ||
            EquipmentLocationComboBox.SelectedValue is not Guid equipmentLocationId || equipmentLocationId == Guid.Empty ||
            !TryParseDecimal(RawWeightTextBox.Text, out var rawWeightKg) || rawWeightKg <= 0)
        {
            SetStatus(Get(KEY_ERR_INVALID_INPUT), Brushes.Red);
            return;
        }

        var chamberInfo = (EquipmentLocationComboBox.SelectedItem as LookupItem)?.Name ?? string.Empty;

        CreateButton.IsEnabled = false;
        try
        {
            var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.MeatProcessing.BATCHES, new
            {
                RecipeId = recipeId,
                WarehouseId = rawWarehouseId,
                DestinationWarehouseId = destWarehouseId,
                EquipmentLocationId = equipmentLocationId,
                BatchNumber = BatchNameTextBox.Text.Trim(),
                RawMeatWeightKg = rawWeightKg,
                ChamberOrHookInfo = chamberInfo
            });

            if (isSuccess)
                DialogResult = true;
            else
                SetStatus(error, Brushes.Red);
        }
        finally
        {
            CreateButton.IsEnabled = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void SetStatus(string text, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = text;
    }
}