using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Text.Json;
using System.Windows;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class EquipmentSanitationExecutionWindow : Window
{
    private readonly Guid _targetId;
    private Guid? _activeTaskId;

    public EquipmentSanitationExecutionWindow(
        Guid targetId,
        string targetName,
        Guid? activeTaskId = null,
        string defaultChemicals = "")
    {
        InitializeComponent();
        _targetId = targetId;
        _activeTaskId = activeTaskId;

        TargetTitleTextBlock.Text = string.Format(Get("SETTINGS_SANITATION_TITLE_FMT"), targetName);

        ChemicalsTextBox.Text = string.IsNullOrWhiteSpace(defaultChemicals)
            ? Get("SETTINGS_SANITATION_DEFAULT_CHEMICAL")
            : defaultChemicals;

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

    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        var selectedPerformerId = PerformerComboBox.SelectedValue is Guid userId
            ? userId
            : ApiService.Instance.CurrentUser?.Id;

        var payload = new
        {
            TargetType = SanitationTargetType.STORAGE_LOCATION,
            TargetId = _targetId,
            PerformerUserId = selectedPerformerId,
            Notes = StartNotesTextBox.Text.Trim()
        };

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync($"{ApiEndpoints.Sanitation.TASKS}/start-new", payload);

        if (isSuccess && !string.IsNullOrWhiteSpace(contentOrError) && Guid.TryParse(contentOrError.Trim('"'), out var taskId))
        {
            _activeTaskId = taskId;
            AlertWindow.ShowSuccess(this, Get("SETTINGS_SANITATION_MSG_STARTED"));
            DialogResult = true;
        }
        else
        {
            string rawError = contentOrError ?? string.Empty;
            string errorCode = ExtractErrorCode(rawError);

            if (errorCode.Equals("INV_LOCATION_HAS_VOLUME", StringComparison.OrdinalIgnoreCase) ||
                errorCode.Equals(ErrorCodes.Inventory.LOCATION_HAS_VOLUME, StringComparison.OrdinalIgnoreCase) ||
                rawError.Contains("LOCATION_HAS_VOLUME", StringComparison.OrdinalIgnoreCase))
            {
                AlertWindow.ShowError(this, Get("SETTINGS_SANITATION_ERR_LOCATION_HAS_VOLUME"));
            }
            else
            {
                var localized = Get($"ERR_{errorCode}");
                AlertWindow.ShowError(this, !string.IsNullOrEmpty(localized) && !localized.StartsWith("ERR_")
                    ? localized
                    : errorCode);
            }
        }
    }

    private static string ExtractErrorCode(string rawResponse)
    {
        if (string.IsNullOrWhiteSpace(rawResponse))
            return "UNKNOWN_ERROR";

        try
        {
            using var doc = JsonDocument.Parse(rawResponse);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("code", out var codeProp) || root.TryGetProperty("Code", out codeProp))
                {
                    var val = codeProp.GetString();
                    if (!string.IsNullOrWhiteSpace(val)) return val;
                }

                if (root.TryGetProperty("error", out var errProp) || root.TryGetProperty("Error", out errProp))
                {
                    if (errProp.ValueKind == JsonValueKind.Object)
                    {
                        if (errProp.TryGetProperty("code", out var innerCode) || errProp.TryGetProperty("Code", out innerCode))
                        {
                            var val = innerCode.GetString();
                            if (!string.IsNullOrWhiteSpace(val)) return val;
                        }
                    }
                    else if (errProp.ValueKind == JsonValueKind.String)
                    {
                        var val = errProp.GetString();
                        if (!string.IsNullOrWhiteSpace(val)) return val;
                    }
                }
            }
        }
        catch { }

        return rawResponse;
    }

    private async void CompleteAndVerify_Click(object sender, RoutedEventArgs e)
    {
        if (!_activeTaskId.HasValue) return;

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
            Notes = Get("SETTINGS_SANITATION_NOTE_COMPLETED_BY_OPERATOR")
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