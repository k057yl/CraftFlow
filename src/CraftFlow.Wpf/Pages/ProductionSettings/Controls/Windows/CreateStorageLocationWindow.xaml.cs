using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class CreateStorageLocationWindow : Window
{
    private readonly Guid? _defaultWarehouseId;

    public CreateStorageLocationWindow(Guid? defaultWarehouseId = null)
    {
        InitializeComponent();
        _defaultWarehouseId = defaultWarehouseId;

        if (ScheduledDatePicker != null)
            ScheduledDatePicker.SelectedDate = DateTime.Today.AddDays(7);

        Loaded += async (s, e) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var warehouses = await ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.Inventory.WAREHOUSES) ?? [];
            WarehouseComboBox.ItemsSource = warehouses;

            if (_defaultWarehouseId.HasValue && _defaultWarehouseId.Value != Guid.Empty)
            {
                WarehouseComboBox.SelectedValue = _defaultWarehouseId.Value;
            }

            var chambers = await ApiService.Instance.GetAsync<List<AgingChamberDto>>(ApiEndpoints.CheeseMaking.AGING_CHAMBERS) ?? [];
            ChamberComboBox.ItemsSource = chambers;
        }
        catch (Exception ex)
        {
            AlertWindow.ShowError(this, ex.Message);
        }
    }

    private void Warehouse_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (WarehouseComboBox.SelectedValue != null)
        {
            ChamberComboBox.SelectedValue = null;
        }
    }

    private void Chamber_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ChamberComboBox.SelectedValue != null)
        {
            WarehouseComboBox.SelectedValue = null;
        }
    }

    private void ConfigureSanitation_Changed(object sender, RoutedEventArgs e)
    {
        if (SanitationConfigPanel != null)
        {
            SanitationConfigPanel.Visibility = ConfigureSanitationCheckBox.IsChecked == true
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    private void TriggerType_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BatchPanel == null || DaysPanel == null || DatePanel == null)
            return;

        int selectedIndex = TriggerTypeComboBox.SelectedIndex;

        BatchPanel.Visibility = (selectedIndex == 0 || selectedIndex == 3) ? Visibility.Visible : Visibility.Collapsed;
        DaysPanel.Visibility = (selectedIndex == 1 || selectedIndex == 3) ? Visibility.Visible : Visibility.Collapsed;
        DatePanel.Visibility = (selectedIndex == 2) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameTextBox.Text.Trim();
        var selectedTypeItem = LocationTypeComboBox.SelectedItem as ComboBoxItem;
        var rawTypeStr = selectedTypeItem?.Tag?.ToString();

        var locationType = Enum.TryParse<StorageLocationType>(rawTypeStr, out var parsedType)
            ? parsedType
            : StorageLocationType.CONTAINER;

        Guid? warehouseId = WarehouseComboBox.SelectedValue as Guid?;
        Guid? chamberId = ChamberComboBox.SelectedValue as Guid?;

        if (string.IsNullOrWhiteSpace(name) || (!warehouseId.HasValue && !chamberId.HasValue))
        {
            AlertWindow.ShowError(this, Get("SETTINGS_STORAGE_ERR_NAME_AND_PARENT_REQUIRED"));
            return;
        }

        bool configureRule = ConfigureSanitationCheckBox.IsChecked == true;
        var triggerType = TriggerTypeComboBox.SelectedIndex switch
        {
            1 => SanitationTriggerType.INTERVAL_DAYS,
            2 => SanitationTriggerType.SCHEDULED_DATE,
            3 => SanitationTriggerType.BOTH,
            4 => SanitationTriggerType.UPON_EMPTY,
            _ => SanitationTriggerType.BATCH_COUNT
        };

        int.TryParse(BatchIntervalTextBox.Text.Trim(), out var batchInterval);
        int.TryParse(DaysIntervalTextBox.Text.Trim(), out var daysInterval);
        var chemicals = ChemicalsTextBox.Text?.Trim() ?? string.Empty;

        if (configureRule)
        {
            bool invalidBatch = (triggerType is SanitationTriggerType.BATCH_COUNT or SanitationTriggerType.BOTH) && batchInterval <= 0;
            bool invalidDays = (triggerType is SanitationTriggerType.INTERVAL_DAYS or SanitationTriggerType.BOTH) && daysInterval <= 0;
            bool invalidDate = triggerType == SanitationTriggerType.SCHEDULED_DATE && !ScheduledDatePicker.SelectedDate.HasValue;

            if (string.IsNullOrWhiteSpace(chemicals) || invalidBatch || invalidDays || invalidDate)
            {
                AlertWindow.ShowError(this, Get("SETTINGS_ERR_INVALID_INPUT_FIELDS"));
                return;
            }
        }

        decimal? capacity = null;
        var rawCap = CapacityTextBox.Text.Replace(',', '.');
        if (decimal.TryParse(rawCap, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedCap) && parsedCap > 0)
        {
            capacity = parsedCap;
        }

        var selectedUnitItem = UnitOfMeasureComboBox.SelectedItem as ComboBoxItem;
        var unitOfMeasure = selectedUnitItem?.Tag?.ToString() ?? "l";

        var payload = new
        {
            Name = name,
            LocationType = locationType,
            WarehouseId = warehouseId,
            ChamberId = chamberId,
            Capacity = capacity,
            UnitOfMeasure = unitOfMeasure
        };

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync($"{ApiEndpoints.Inventory.WAREHOUSES}/locations", payload);

        if (!isSuccess)
        {
            AlertWindow.ShowError(this, contentOrError);
            return;
        }

        if (configureRule && Guid.TryParse(contentOrError.Replace("\"", "").Trim(), out var locationId))
        {
            var rulePayload = new
            {
                TargetType = SanitationTargetType.STORAGE_LOCATION,
                TargetId = locationId,
                TriggerType = triggerType,
                RequiredChemicals = chemicals,
                IntervalDays = (triggerType is SanitationTriggerType.INTERVAL_DAYS or SanitationTriggerType.BOTH) && daysInterval > 0 ? daysInterval : (int?)null,
                MaxBatchCount = (triggerType is SanitationTriggerType.BATCH_COUNT or SanitationTriggerType.BOTH) && batchInterval > 0 ? batchInterval : (int?)null,
                NextScheduledAt = triggerType == SanitationTriggerType.SCHEDULED_DATE ? ScheduledDatePicker.SelectedDate : (DateTime?)null,
                FacilityZones = FacilitySanitationZone.NONE
            };

            var ruleResult = await ApiService.Instance.PostAndReadAsync("api/sanitation/rules", rulePayload);
            if (!ruleResult.IsSuccess)
            {
                AlertWindow.ShowError(this, $"{Get("SETTINGS_SANITATION_RULE_MSG_ERROR")}: {ruleResult.ContentOrError}");
                return;
            }
        }

        DialogResult = true;
    }
}