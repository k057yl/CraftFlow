using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Windows;
using System.Windows.Controls;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class FacilitySanitationRuleWindow : Window
{
    private readonly Guid _targetId;
    private readonly SanitationTargetType _targetType;

    public FacilitySanitationRuleWindow(Guid targetId, string facilityName, SanitationTargetType targetType)
    {
        InitializeComponent();
        _targetId = targetId;
        _targetType = targetType;

        var typeTitle = targetType == SanitationTargetType.AGING_CHAMBER
            ? Get("SETTINGS_SANITATION_TARGET_CHAMBER")
            : Get("SETTINGS_SANITATION_TARGET_WAREHOUSE");

        FacilityTitleTextBlock.Text = $"{typeTitle}: {facilityName}";
        ScheduledDatePicker.SelectedDate = DateTime.Today.AddDays(7);
        TriggerTypeComboBox.SelectedIndex = 0;
    }

    private void TriggerType_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DaysPanel == null || DatePanel == null) return;

        bool isInterval = TriggerTypeComboBox.SelectedIndex == 0;
        DaysPanel.Visibility = isInterval ? Visibility.Visible : Visibility.Collapsed;
        DatePanel.Visibility = isInterval ? Visibility.Collapsed : Visibility.Visible;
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

    private async void SaveRule_Click(object sender, RoutedEventArgs e)
    {
        var zones = GetSelectedZones();
        if (zones == FacilitySanitationZone.NONE)
        {
            AlertWindow.ShowError(this, Get("SETTINGS_SANITATION_FACILITY_ERR_ZONES_REQUIRED"));
            return;
        }

        var triggerType = TriggerTypeComboBox.SelectedIndex == 1
            ? SanitationTriggerType.SCHEDULED_DATE
            : SanitationTriggerType.INTERVAL_DAYS;

        int.TryParse(DaysIntervalTextBox.Text, out var daysInterval);

        var payload = new
        {
            TargetType = _targetType,
            TargetId = _targetId,
            TriggerType = triggerType,
            RequiredChemicals = ChemicalsTextBox.Text.Trim(),
            IntervalDays = triggerType == SanitationTriggerType.INTERVAL_DAYS && daysInterval > 0 ? daysInterval : (int?)null,
            MaxBatchCount = (int?)null,
            NextScheduledAt = triggerType == SanitationTriggerType.SCHEDULED_DATE ? ScheduledDatePicker.SelectedDate : (DateTime?)null,
            FacilityZones = zones
        };

        var result = await ApiService.Instance.PostAndReadAsync("api/sanitation/rules", payload);

        if (result.IsSuccess)
        {
            AlertWindow.ShowSuccess(this, Get("SETTINGS_SANITATION_RULE_MSG_SUCCESS"));
            DialogResult = true;
        }
        else
        {
            AlertWindow.ShowError(this, $"{Get("SETTINGS_SANITATION_RULE_MSG_ERROR")}: {result.ContentOrError}");
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}