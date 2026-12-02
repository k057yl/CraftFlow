using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Analytics;
using CraftFlow.Wpf.Services;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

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
        FromDatePicker.SelectedDate = DateTime.Now.AddDays(-7);
        ToDatePicker.SelectedDate = DateTime.Now;
    }

    private void BindActionFilter()
    {
        ActionComboBox.ItemsSource = new List<ActionFilterOption>
        {
            new(null, LocalizationService.Get("AUDIT_ACTION_ALL")),
            new("Added", LocalizationService.Get("AUDIT_ACTION_ADDED")),
            new("Modified", LocalizationService.Get("AUDIT_ACTION_MODIFIED")),
            new("Deleted", LocalizationService.Get("AUDIT_ACTION_DELETED"))
        };
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var queryParams = new List<string>();

            if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
                queryParams.Add($"searchTerm={Uri.EscapeDataString(SearchTextBox.Text.Trim())}");

            if (ActionComboBox.SelectedItem is ActionFilterOption selectedAction && !string.IsNullOrEmpty(selectedAction.Value))
                queryParams.Add($"action={selectedAction.Value}");

            if (FromDatePicker.SelectedDate.HasValue)
                queryParams.Add($"fromDate={FromDatePicker.SelectedDate.Value:yyyy-MM-dd}");

            if (ToDatePicker.SelectedDate.HasValue)
                queryParams.Add($"toDate={ToDatePicker.SelectedDate.Value:yyyy-MM-dd}");

            var url = $"{AnalyticConstants.AUDIT_LOGS}?{string.Join("&", queryParams)}";

            var logs = await ApiService.Instance.GetAsync<List<AuditLogDto>>(url);
            _rawLogs = logs ?? [];
            _currentLogs = _rawLogs.Select(MapToViewItem).ToList();
            AuditDataGrid.ItemsSource = _currentLogs;

            SetStatus(string.Format(LocalizationService.Get("AUDIT_STATUS_LOADED"), _currentLogs.Count), Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatus(string.Format(LocalizationService.Get("AUDIT_STATUS_ERROR"), ex.Message), Brushes.Red);
        }
    }

    private static AuditLogViewItem MapToViewItem(AuditLogDto dto)
    {
        var employee = string.IsNullOrWhiteSpace(dto.UserEmail)
            ? LocalizationService.Get("AUDIT_SYSTEM_USER")
            : dto.UserEmail;

        var actionDisplay = dto.Action switch
        {
            "Added" => LocalizationService.Get("AUDIT_ACTION_ADDED"),
            "Modified" => LocalizationService.Get("AUDIT_ACTION_MODIFIED"),
            "Deleted" => LocalizationService.Get("AUDIT_ACTION_DELETED"),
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
        var localized = LocalizationService.Get(key);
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
        FromDatePicker.SelectedDate = DateTime.Now.AddDays(-7);
        ToDatePicker.SelectedDate = DateTime.Now;
        await LoadDataAsync();
    }

    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        if (_currentLogs.Count == 0) return;

        var sb = new StringBuilder();
        sb.AppendLine($"{LocalizationService.Get("AUDIT_COL_DATETIME")};{LocalizationService.Get("AUDIT_COL_EMPLOYEE")};{LocalizationService.Get("AUDIT_COL_ACTION")};{LocalizationService.Get("AUDIT_COL_DETAILS")}");

        foreach (var log in _currentLogs)
        {
            var detailsEscaped = log.DetailsDisplay.Replace("\"", "\"\"");
            sb.AppendLine($"{log.LocalTime:yyyy-MM-dd HH:mm:ss};{log.EmployeeDisplay};{log.ActionDisplay};\"{detailsEscaped}\"");
        }

        var filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "audit_export.csv");
        File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);

        SetStatus(string.Format(LocalizationService.Get("AUDIT_STATUS_EXPORTED"), filePath), Brushes.Green);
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