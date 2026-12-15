using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Analytics;
using CraftFlow.Wpf.Constants;
using CraftFlow.Wpf.Services;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Audit;

public partial class AuditPage : Page
{
    private List<AuditLogDto> _rawLogs = [];
    private List<AuditLogViewItem> _currentLogs = [];

    public AuditPage()
    {
        InitializeComponent();
        InitFilters();
        Loaded += async (s, e) => await LoadDataAsync();
        Unloaded += OnPageUnloaded;
        LocalizationService.LanguageChanged += OnLanguageChanged;
    }

    private void OnPageUnloaded(object sender, RoutedEventArgs e)
    {
        LocalizationService.LanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged()
    {
        var selectedIndex = ActionComboBox.SelectedIndex;
        BindActionFilter();
        ActionComboBox.SelectedIndex = selectedIndex >= 0 ? selectedIndex : 0;

        _currentLogs = _rawLogs.Select(MapToViewItem).ToList();
        AuditDataGrid.ItemsSource = _currentLogs;
    }

    private void InitFilters()
    {
        BindActionFilter();
        ActionComboBox.SelectedIndex = 0;
        FromDatePicker.SelectedDate = DateTime.Now.AddDays(AuditConstants.DEFAULT_LOOKBACK_DAYS);
        ToDatePicker.SelectedDate = DateTime.Now;
    }

    private void BindActionFilter()
    {
        ActionComboBox.ItemsSource = new List<ActionFilterOption>
        {
            new(null, Get("AUDIT_ACTION_ALL")),
            new(AuditConstants.ACTION_ADDED, Get("AUDIT_ACTION_ADDED")),
            new(AuditConstants.ACTION_MODIFIED, Get("AUDIT_ACTION_MODIFIED")),
            new(AuditConstants.ACTION_DELETED, Get("AUDIT_ACTION_DELETED"))
        };
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var queryParams = new List<string>();

            if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
                queryParams.Add($"{AuditConstants.QUERY_PARAM_SEARCH}={Uri.EscapeDataString(SearchTextBox.Text.Trim())}");

            if (ActionComboBox.SelectedItem is ActionFilterOption selectedAction && !string.IsNullOrEmpty(selectedAction.Value))
                queryParams.Add($"{AuditConstants.QUERY_PARAM_ACTION}={selectedAction.Value}");

            if (FromDatePicker.SelectedDate.HasValue)
                queryParams.Add($"{AuditConstants.QUERY_PARAM_FROM_DATE}={FromDatePicker.SelectedDate.Value.ToString(AuditConstants.QUERY_DATE_FORMAT)}");

            if (ToDatePicker.SelectedDate.HasValue)
                queryParams.Add($"{AuditConstants.QUERY_PARAM_TO_DATE}={ToDatePicker.SelectedDate.Value.ToString(AuditConstants.QUERY_DATE_FORMAT)}");

            var url = queryParams.Count > 0
                ? $"{ApiEndpoints.Analytics.AUDIT_LOGS}?{string.Join("&", queryParams)}"
                : ApiEndpoints.Analytics.AUDIT_LOGS;

            var logs = await ApiService.Instance.GetAsync<List<AuditLogDto>>(url);
            _rawLogs = logs ?? [];
            _currentLogs = _rawLogs.Select(MapToViewItem).ToList();
            AuditDataGrid.ItemsSource = _currentLogs;

            SetStatus(string.Format(Get("AUDIT_STATUS_LOADED"), _currentLogs.Count), Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatus(string.Format(Get("AUDIT_STATUS_ERROR"), ex.Message), Brushes.Red);
        }
    }

    private static AuditLogViewItem MapToViewItem(AuditLogDto dto)
    {
        var employee = string.IsNullOrWhiteSpace(dto.UserEmail)
            ? Get("AUDIT_SYSTEM_USER")
            : dto.UserEmail;

        var actionDisplay = dto.Action switch
        {
            AuditConstants.ACTION_ADDED => Get("AUDIT_ACTION_ADDED"),
            AuditConstants.ACTION_MODIFIED => Get("AUDIT_ACTION_MODIFIED"),
            AuditConstants.ACTION_DELETED => Get("AUDIT_ACTION_DELETED"),
            _ => dto.Action
        };

        var detailsDisplay = FormatDetails(dto.Details);

        return new AuditLogViewItem(
            dto.CreatedAtUtc.ToLocalTime(),
            employee,
            actionDisplay,
            detailsDisplay
        );
    }

    private static string FormatDetails(string rawDetails)
    {
        if (string.IsNullOrWhiteSpace(rawDetails))
            return string.Empty;

        var colonIndex = rawDetails.IndexOf(':');
        if (colonIndex > 0)
        {
            var entityKey = rawDetails[..colonIndex].Trim();
            var identifier = rawDetails[(colonIndex + 1)..].Trim();
            return $"{TranslateEntityName(entityKey)}: {identifier}";
        }

        var parts = rawDetails.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var lastToken = parts.Length == 2 ? parts[1] : parts[0];
        return TranslateEntityName(lastToken);
    }

    private static string TranslateEntityName(string entityName)
    {
        var key = $"AUDIT_ENTITY_{entityName.ToUpperInvariant()}";
        var localized = Get(key);
        return localized == key ? entityName : localized;
    }

    private async void ApplyFilter_Click(object sender, RoutedEventArgs e)
    {
        await LoadDataAsync();
    }

    private async void ResetFilter_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Text = string.Empty;
        ActionComboBox.SelectedIndex = 0;
        FromDatePicker.SelectedDate = DateTime.Now.AddDays(AuditConstants.DEFAULT_LOOKBACK_DAYS);
        ToDatePicker.SelectedDate = DateTime.Now;
        await LoadDataAsync();
    }

    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        if (_currentLogs.Count == 0) return;

        var sb = new StringBuilder();
        sb.AppendLine($"{Get("AUDIT_COL_DATETIME")};{Get("AUDIT_COL_EMPLOYEE")};{Get("AUDIT_COL_ACTION")};{Get("AUDIT_COL_DETAILS")}");

        foreach (var log in _currentLogs)
        {
            var detailsEscaped = log.DetailsDisplay.Replace("\"", "\"\"");
            sb.AppendLine($"{log.LocalTime.ToString(AuditConstants.CSV_DATETIME_FORMAT)};{log.EmployeeDisplay};{log.ActionDisplay};\"{detailsEscaped}\"");
        }

        var filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AuditConstants.EXPORT_FILE_NAME);
        File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);

        SetStatus(string.Format(Get("AUDIT_STATUS_EXPORTED"), filePath), Brushes.Green);
    }

    private void SetStatus(string msg, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = msg;
    }

    private sealed record ActionFilterOption(string? Value, string DisplayName);

    private sealed record AuditLogViewItem(
        DateTime LocalTime,
        string EmployeeDisplay,
        string ActionDisplay,
        string DetailsDisplay
    );
}