using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.Wpf.Services;
using System.Windows;
using System.Windows.Controls;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class CreateWarehouseWindow : Window
{
    public CreateWarehouseWindow()
    {
        InitializeComponent();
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

        var selectedItem = WarehouseTypeComboBox.SelectedItem as ComboBoxItem;
        var rawTypeStr = selectedItem?.Tag?.ToString();

        var type = Enum.TryParse<WarehouseType>(rawTypeStr, out var parsedType)
            ? parsedType
            : WarehouseType.WAREHOUSE;

        if (string.IsNullOrWhiteSpace(name))
        {
            ErrorTextBlock.Text = Get("SETTINGS_ERR_INVALID_INPUT_FIELDS");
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
                ErrorTextBlock.Text = Get("SETTINGS_SANITATION_FACILITY_ERR_ZONES_REQUIRED");
                ErrorTextBlock.Visibility = Visibility.Visible;
                return;
            }

            if (!int.TryParse(DaysIntervalTextBox.Text.Trim(), out daysInterval) || daysInterval <= 0 || string.IsNullOrWhiteSpace(chemicals))
            {
                ErrorTextBlock.Text = Get("SETTINGS_ERR_INVALID_INPUT_FIELDS");
                ErrorTextBlock.Visibility = Visibility.Visible;
                return;
            }
        }

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(InventoryConstants.WAREHOUSES, new
        {
            Name = name,
            Type = type,
            Address = address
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

            var ruleResult = await ApiService.Instance.PostAndReadAsync("api/sanitation/rules", rulePayload);
            if (!ruleResult.IsSuccess)
            {
                ErrorTextBlock.Text = $"{Get("SETTINGS_SANITATION_RULE_MSG_ERROR")}: {ruleResult.ContentOrError}";
                ErrorTextBlock.Visibility = Visibility.Visible;
                return;
            }
        }

        DialogResult = true;
    }
}