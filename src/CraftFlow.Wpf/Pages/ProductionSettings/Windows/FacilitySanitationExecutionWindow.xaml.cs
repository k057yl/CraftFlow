using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Windows;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class FacilitySanitationExecutionWindow : Window
{
    private readonly Guid _targetId;
    private readonly SanitationTargetType _targetType;
    private Guid? _activeTaskId;

    public FacilitySanitationExecutionWindow(
        Guid targetId,
        string targetName,
        SanitationTargetType targetType,
        Guid? activeTaskId = null,
        string defaultChemicals = "",
        FacilitySanitationZone configuredZones = FacilitySanitationZone.ALL)
    {
        InitializeComponent();
        _targetId = targetId;
        _targetType = targetType;
        _activeTaskId = activeTaskId;

        TargetTitleTextBlock.Text = string.Format(Get("SETTINGS_SANITATION_FACILITY_TITLE_FMT"), targetName);
        ChemicalsTextBox.Text = string.IsNullOrWhiteSpace(defaultChemicals)
            ? Get("SETTINGS_SANITATION_FACILITY_DEFAULT_CHEMICAL")
            : defaultChemicals;

        var zonesToShow = configuredZones == FacilitySanitationZone.NONE
            ? FacilitySanitationZone.ALL
            : configuredZones;

        ZoneFloorCheckBox.IsChecked = zonesToShow.HasFlag(FacilitySanitationZone.FLOOR);
        ZoneWallsCheckBox.IsChecked = zonesToShow.HasFlag(FacilitySanitationZone.WALLS);
        ZoneDrainsCheckBox.IsChecked = zonesToShow.HasFlag(FacilitySanitationZone.DRAINS);
        ZoneRacksCheckBox.IsChecked = zonesToShow.HasFlag(FacilitySanitationZone.RACKS);

        StartPanel.Visibility = _activeTaskId.HasValue ? Visibility.Collapsed : Visibility.Visible;
        CompletePanel.Visibility = _activeTaskId.HasValue ? Visibility.Visible : Visibility.Collapsed;

        Loaded += async (s, e) => await LoadUsersAsync();
    }

    private async Task LoadUsersAsync()
    {
        try
        {
            var users = await ApiService.Instance.GetAsync<List<LookupDto>>($"{ApiEndpoints.Accounts.USERS}/lookup");
            if (users is { Count: > 0 })
            {
                PerformerComboBox.ItemsSource = users;
                var currentUserId = ApiService.Instance.CurrentUser?.Id;
                PerformerComboBox.SelectedValue = currentUserId.HasValue && users.Any(u => u.Id == currentUserId.Value)
                    ? currentUserId.Value
                    : users[0].Id;
                return;
            }
        }
        catch { }

        var currentUser = ApiService.Instance.CurrentUser;
        if (currentUser != null)
        {
            PerformerComboBox.ItemsSource = new List<LookupDto> { new(currentUser.Id, currentUser.FullName) };
            PerformerComboBox.SelectedIndex = 0;
        }
    }

    private FacilitySanitationZone GetCheckedZones()
    {
        var zones = FacilitySanitationZone.NONE;
        if (ZoneFloorCheckBox.IsChecked == true) zones |= FacilitySanitationZone.FLOOR;
        if (ZoneWallsCheckBox.IsChecked == true) zones |= FacilitySanitationZone.WALLS;
        if (ZoneDrainsCheckBox.IsChecked == true) zones |= FacilitySanitationZone.DRAINS;
        if (ZoneRacksCheckBox.IsChecked == true) zones |= FacilitySanitationZone.RACKS;
        return zones;
    }

    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        var selectedPerformerId = PerformerComboBox.SelectedValue is Guid userId
            ? userId
            : ApiService.Instance.CurrentUser?.Id;

        var payload = new
        {
            TargetType = _targetType,
            TargetId = _targetId,
            PerformerUserId = selectedPerformerId,
            Notes = StartNotesTextBox.Text.Trim()
        };

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync($"{ApiEndpoints.Sanitation.TASKS}/start-new", payload);

        if (isSuccess && !string.IsNullOrWhiteSpace(contentOrError) && Guid.TryParse(contentOrError.Trim('"'), out var taskId))
        {
            _activeTaskId = taskId;
            AlertWindow.ShowSuccess(this, Get("SETTINGS_SANITATION_FACILITY_MSG_STARTED"));
            DialogResult = true;
        }
        else
        {
            AlertWindow.ShowError(this, contentOrError);
        }
    }

    private async void CompleteAndVerify_Click(object sender, RoutedEventArgs e)
    {
        if (!_activeTaskId.HasValue) return;

        var completedZones = GetCheckedZones();
        if (completedZones == FacilitySanitationZone.NONE)
        {
            AlertWindow.ShowError(this, Get("SETTINGS_SANITATION_FACILITY_ERR_ZONES_REQUIRED"));
            return;
        }

        var chemicals = ChemicalsTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(chemicals))
        {
            AlertWindow.ShowError(this, Get("SETTINGS_SANITATION_ERR_CHEMICALS_REQUIRED"));
            return;
        }

        var (completeSuccess, completeErr) = await ApiService.Instance.PostAndReadAsync($"{ApiEndpoints.Sanitation.TASKS}/complete", new
        {
            TaskId = _activeTaskId.Value,
            ChemicalsUsed = chemicals,
            Notes = Get("SETTINGS_SANITATION_NOTE_COMPLETED_BY_OPERATOR"),
            CompletedZones = completedZones
        });

        if (!completeSuccess)
        {
            AlertWindow.ShowError(this, completeErr);
            return;
        }

        var currentUserId = ApiService.Instance.CurrentUser?.Id ?? Guid.Empty;
        var (verifySuccess, verifyErr) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Sanitation.TASKS_VERIFY, new
        {
            TaskId = _activeTaskId.Value,
            VerifierUserId = currentUserId,
            IsPassed = PassedCheckBox.IsChecked ?? true,
            VerificationNotes = VerificationNotesTextBox.Text.Trim()
        });

        if (verifySuccess)
        {
            AlertWindow.ShowSuccess(this, Get("SETTINGS_SANITATION_MSG_ACCEPTED"));
            DialogResult = true;
        }
        else
        {
            AlertWindow.ShowError(this, verifyErr);
        }
    }

    private async void ReWash_Click(object sender, RoutedEventArgs e)
    {
        if (!_activeTaskId.HasValue) return;

        var userId = ApiService.Instance.CurrentUser?.Id ?? Guid.Empty;
        await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Sanitation.TASKS_VERIFY, new
        {
            TaskId = _activeTaskId.Value,
            VerifierUserId = userId,
            IsPassed = false,
            VerificationNotes = Get("SETTINGS_SANITATION_NOTE_REWASH_REJECTED")
        });

        AlertWindow.ShowWarning(this, Get("SETTINGS_SANITATION_MSG_REJECTED"));
        DialogResult = true;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}