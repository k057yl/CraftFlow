using CraftFlow.SharedKernel.Dtos.Sanitation;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Windows;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class SanitationDetailsWindow : Window
{
    private readonly Guid _targetId;
    private readonly SanitationTargetType _targetType;
    private readonly string _targetName;
    private string _defaultChemicals = string.Empty;
    private Guid? _activeTaskId;
    private FacilitySanitationZone _facilityZones = FacilitySanitationZone.ALL;

    public SanitationDetailsWindow(Guid targetId, string targetName, SanitationTargetType targetType)
    {
        InitializeComponent();
        _targetId = targetId;
        _targetName = targetName;
        _targetType = targetType;

        Loaded += async (s, e) => await LoadDetailsAsync();
    }

    private async Task LoadDetailsAsync()
    {
        try
        {
            var data = await ApiService.Instance.GetAsync<SanitationDetailsDto>($"api/sanitation/details/{_targetType}/{_targetId}");
            if (data != null)
            {
                TargetTitleTextBlock.Text = $"{GetTypeName(_targetType)}: {data.TargetName}";
                StatusTextBlock.Text = $"{Get("SETTINGS_SANITATION_LABEL_STATUS")} {data.StatusText}";

                _activeTaskId = data.ActiveTaskId;
                _facilityZones = data.FacilityZones;

                if (data.IsUnderSanitation)
                {
                    StartSanitationButton.Visibility = Visibility.Collapsed;
                    CurrentSanitationButton.Visibility = Visibility.Visible;
                }
                else
                {
                    StartSanitationButton.Visibility = Visibility.Visible;
                    CurrentSanitationButton.Visibility = Visibility.Collapsed;
                }

                var lastWashDate = data.LastWashedAt.HasValue
                    ? data.LastWashedAt.Value.ToString("dd.MM.yyyy HH:mm")
                    : "—";
                LastWashDateTextBlock.Text = string.Format(Get("SETTINGS_SANITATION_DETAILS_DATE_FMT"), lastWashDate);

                var performerName = string.IsNullOrWhiteSpace(data.LastWashedByUserName)
                    ? "—"
                    : data.LastWashedByUserName;
                LastWashedByTextBlock.Text = string.Format(Get("SETTINGS_SANITATION_DETAILS_PERFORMER_FMT"), performerName);

                var nextWashDate = data.NextWashDueDate.HasValue
                    ? data.NextWashDueDate.Value.ToString("dd.MM.yyyy")
                    : "—";
                NextWashDateTextBlock.Text = string.Format(Get("SETTINGS_SANITATION_DETAILS_DUE_DATE_FMT"), nextWashDate);

                bool isFacility = _targetType is SanitationTargetType.WAREHOUSE or SanitationTargetType.AGING_CHAMBER;
                _defaultChemicals = data.RequiredChemicals
                    ?? Get(isFacility ? "SETTINGS_SANITATION_FACILITY_DEFAULT_CHEMICAL" : "SETTINGS_SANITATION_DEFAULT_CHEMICAL");
                ChemicalsTextBlock.Text = string.Format(Get("SETTINGS_SANITATION_DETAILS_CHEMICALS_FMT"), _defaultChemicals);

                LogsDataGrid.ItemsSource = data.Logs;
            }
        }
        catch (Exception ex)
        {
            AlertWindow.ShowError(this, string.Format(Get("SETTINGS_SANITATION_DETAILS_ERR_LOAD_FMT"), ex.Message));
        }
    }

    private static string GetTypeName(SanitationTargetType type) => type switch
    {
        SanitationTargetType.WAREHOUSE => Get("SETTINGS_SANITATION_TARGET_WAREHOUSE"),
        SanitationTargetType.AGING_CHAMBER => Get("SETTINGS_SANITATION_TARGET_CHAMBER"),
        _ => Get("SETTINGS_SANITATION_TARGET_LOCATION")
    };

    private async void PerformSanitation_Click(object sender, RoutedEventArgs e)
    {
        bool isFacility = _targetType is SanitationTargetType.WAREHOUSE or SanitationTargetType.AGING_CHAMBER;

        Window dialog = isFacility
            ? new FacilitySanitationExecutionWindow(_targetId, _targetName, _targetType, _activeTaskId, _defaultChemicals, _facilityZones)
            : new EquipmentSanitationExecutionWindow(_targetId, _targetName, _activeTaskId, _defaultChemicals);

        dialog.Owner = Window.GetWindow(this);

        if (dialog.ShowDialog() == true)
        {
            await LoadDetailsAsync();
        }
    }

    private async void EditRules_Click(object sender, RoutedEventArgs e)
    {
        bool isFacility = _targetType is SanitationTargetType.WAREHOUSE or SanitationTargetType.AGING_CHAMBER;

        Window ruleWindow = isFacility
            ? new FacilitySanitationRuleWindow(_targetId, _targetName, _targetType)
            : new EquipmentSanitationRuleWindow(_targetId, _targetName);

        ruleWindow.Owner = Window.GetWindow(this);

        if (ruleWindow.ShowDialog() == true)
        {
            await LoadDetailsAsync();
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}