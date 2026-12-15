using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.Wpf.Services;
using System.Windows;
using System.Windows.Controls;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class CreateWarehouseWindow : Window
{
    private const string ENDPOINT_SANITATION_RULES = "api/sanitation/rules";
    private const string KEY_ALL_MODULES = "SETTINGS_STORAGE_MODULE_ALL";
    private const string KEY_MODULE_CHEESE = "UI_MODULE_CHEESE_MAKING";
    private const string KEY_MODULE_FERMENTATION = "UI_MODULE_FERMENTATION";
    private const string KEY_MODULE_BREWERY = "UI_MODULE_BREWERY";
    private const string KEY_MODULE_MEAT = "UI_MODULE_MEAT_PROCESSING";
    private const string KEY_ERR_INVALID_INPUT = "SETTINGS_ERR_INVALID_INPUT_FIELDS";
    private const string KEY_ERR_ZONES_REQUIRED = "SETTINGS_SANITATION_FACILITY_ERR_ZONES_REQUIRED";
    private const string KEY_ERR_RULE_MSG = "SETTINGS_SANITATION_RULE_MSG_ERROR";

    private sealed record ModuleOption(AppModule? Module, string Name);

    private readonly List<ModuleOption> _availableModuleOptions = [];
    private AppModule? _singleActiveModule;

    public CreateWarehouseWindow()
    {
        InitializeComponent();
        InitializeModuleOptions();
    }

    private void InitializeModuleOptions()
    {
        var activeModules = ApiService.Instance.ActiveModules;
        var isSuperAdmin = PermissionService.Instance.IsSuperAdmin;
        var tenantModules = new List<ModuleOption>();

        if (isSuperAdmin || activeModules.HasFlag(AppModule.CHEESE_MAKING))
            tenantModules.Add(new ModuleOption(AppModule.CHEESE_MAKING, Get(KEY_MODULE_CHEESE)));

        if (isSuperAdmin || activeModules.HasFlag(AppModule.FERMENTATION))
            tenantModules.Add(new ModuleOption(AppModule.FERMENTATION, Get(KEY_MODULE_FERMENTATION)));

        if (isSuperAdmin || activeModules.HasFlag(AppModule.BREWERY))
            tenantModules.Add(new ModuleOption(AppModule.BREWERY, Get(KEY_MODULE_BREWERY)));

        if (isSuperAdmin || activeModules.HasFlag(AppModule.MEAT_PROCESSING))
            tenantModules.Add(new ModuleOption(AppModule.MEAT_PROCESSING, Get(KEY_MODULE_MEAT)));

        if (!isSuperAdmin && tenantModules.Count == 1)
        {
            _singleActiveModule = tenantModules[0].Module;
            return;
        }

        _availableModuleOptions.Add(new ModuleOption(null, Get(KEY_ALL_MODULES)));
        _availableModuleOptions.AddRange(tenantModules);

        TargetModuleComboBox.ItemsSource = _availableModuleOptions;
        TargetModuleComboBox.SelectedIndex = 0;
    }

    private WarehouseType GetSelectedWarehouseType()
    {
        var selectedItem = WarehouseTypeComboBox.SelectedItem as ComboBoxItem;
        var rawTypeStr = selectedItem?.Tag?.ToString();

        return Enum.TryParse<WarehouseType>(rawTypeStr, out var parsedType)
            ? parsedType
            : WarehouseType.WAREHOUSE;
    }

    private void WarehouseTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TargetModulePanel == null) return;

        var isWorkshop = GetSelectedWarehouseType() == WarehouseType.PRODUCTION_WORKSHOP;
        TargetModulePanel.Visibility = isWorkshop && _availableModuleOptions.Count > 1
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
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

    private FacilitySanitationZone GetSelectedZones()
    {
        var zones = FacilitySanitationZone.NONE;
        if (ZoneFloorCheckBox.IsChecked == true) zones |= FacilitySanitationZone.FLOOR;
        if (ZoneWallsCheckBox.IsChecked == true) zones |= FacilitySanitationZone.WALLS;
        if (ZoneDrainsCheckBox.IsChecked == true) zones |= FacilitySanitationZone.DRAINS;
        if (ZoneRacksCheckBox.IsChecked == true) zones |= FacilitySanitationZone.RACKS;
        return zones;
    }

    private async void CreateWarehouse_Click(object sender, RoutedEventArgs e)
    {
        var name = WarehouseNameTextBox.Text?.Trim();
        var address = WarehouseAddressTextBox.Text?.Trim();
        var type = GetSelectedWarehouseType();

        AppModule? targetModule = null;
        if (type == WarehouseType.PRODUCTION_WORKSHOP)
        {
            targetModule = _singleActiveModule
                ?? (TargetModuleComboBox.SelectedItem as ModuleOption)?.Module;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            ErrorTextBlock.Text = Get(KEY_ERR_INVALID_INPUT);
            ErrorTextBlock.Visibility = Visibility.Visible;
            return;
        }

        bool configureRule = ConfigureSanitationCheckBox.IsChecked == true;
        int daysInterval = 0;
        var zones = FacilitySanitationZone.NONE;
        var chemicals = ChemicalsTextBox.Text?.Trim() ?? string.Empty;

        if (configureRule)
        {
            zones = GetSelectedZones();
            if (zones == FacilitySanitationZone.NONE)
            {
                ErrorTextBlock.Text = Get(KEY_ERR_ZONES_REQUIRED);
                ErrorTextBlock.Visibility = Visibility.Visible;
                return;
            }

            if (!int.TryParse(DaysIntervalTextBox.Text.Trim(), out daysInterval) || daysInterval <= 0 || string.IsNullOrWhiteSpace(chemicals))
            {
                ErrorTextBlock.Text = Get(KEY_ERR_INVALID_INPUT);
                ErrorTextBlock.Visibility = Visibility.Visible;
                return;
            }
        }

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Inventory.WAREHOUSES, new
        {
            Name = name,
            Type = type,
            Address = address,
            TargetModule = targetModule
        });

        if (!isSuccess)
        {
            ErrorTextBlock.Text = contentOrError;
            ErrorTextBlock.Visibility = Visibility.Visible;
            return;
        }

        if (configureRule && Guid.TryParse(contentOrError.Replace("\"", "").Trim(), out var warehouseId))
        {
            var rulePayload = new
            {
                TargetType = SanitationTargetType.WAREHOUSE,
                TargetId = warehouseId,
                TriggerType = SanitationTriggerType.INTERVAL_DAYS,
                RequiredChemicals = chemicals,
                IntervalDays = (int?)daysInterval,
                MaxBatchCount = (int?)null,
                NextScheduledAt = (DateTime?)null,
                FacilityZones = zones
            };

            var ruleResult = await ApiService.Instance.PostAndReadAsync(ENDPOINT_SANITATION_RULES, rulePayload);
            if (!ruleResult.IsSuccess)
            {
                ErrorTextBlock.Text = $"{Get(KEY_ERR_RULE_MSG)}: {ruleResult.ContentOrError}";
                ErrorTextBlock.Visibility = Visibility.Visible;
                return;
            }
        }

        DialogResult = true;
    }
}