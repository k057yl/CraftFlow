using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.Wpf.Services;
using System.Globalization;
using System.Windows;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class CreateAgingChamberWindow : Window
{
    public CreateAgingChamberWindow()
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

    private async void CreateChamber_Click(object sender, RoutedEventArgs e)
    {
        var name = ChamberNameTextBox.Text?.Trim();

        if (string.IsNullOrWhiteSpace(name) ||
            !TryParseDecimal(ChamberTempTextBox.Text, out var temp) ||
            !TryParseDecimal(ChamberHumidityTextBox.Text, out var humidity))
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

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.CheeseMaking.AGING_CHAMBERS, new
        {
            Name = name,
            TargetTemperature = temp,
            TargetHumidity = humidity
        });

        if (!isSuccess)
        {
            ErrorTextBlock.Text = contentOrError;
            ErrorTextBlock.Visibility = Visibility.Visible;
            return;
        }

        if (configureRule && Guid.TryParse(contentOrError.Replace("\"", "").Trim(), out var chamberId))
        {
            var rulePayload = new
            {
                TargetType = SanitationTargetType.AGING_CHAMBER,
                TargetId = chamberId,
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