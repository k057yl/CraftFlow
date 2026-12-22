using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Brewery.Controls;

public sealed class BrewAgingLotUiModel
{
    private const string VOLUME_UNIT = "L";
    private const string DATE_FMT = "dd.MM.yyyy";

    public Guid Id { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public int UnitsCount { get; init; }
    public decimal InitialQuantity { get; init; }
    public decimal CurrentQuantity { get; init; }
    public DateTime TargetReleaseDate { get; init; }
    public IReadOnlyList<BrewAgingReadingDto> Readings { get; init; } = [];

    public string InitialVolumeDisplay => $"{InitialQuantity:0.##} {VOLUME_UNIT}";
    public string CurrentVolumeDisplay => $"{CurrentQuantity:0.##} {VOLUME_UNIT}";
    public string TargetReleaseDisplay => TargetReleaseDate.ToLocalTime().ToString(DATE_FMT);
}

public sealed class BrewAgingReadingUiModel
{
    public string Summary { get; init; } = string.Empty;
}

public partial class BreweryAgingControl : UserControl
{
    private const string KEY_DATA_LOADED = "UI_MSG_DATA_LOADED_SUCCESS";
    private const string KEY_DATA_LOAD_ERR = "UI_ERR_DATA_LOAD_FMT";
    private const string KEY_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";
    private const string KEY_READING_ADDED = "BREW_MSG_READING_ADDED";
    private const string KEY_LOT_RELEASED = "BREW_AGING_MSG_RELEASED";
    private const string KEY_LOT_DISCARDED = "BREW_AGING_MSG_DISCARDED";
    private const string DEFAULT_DISCARD_REASON = "Manual discard";

    private const string READING_DATE_FMT = "dd.MM HH:mm";
    private const string READING_SEP = " | ";

    public TextBlock? StatusTextBlock { get; set; }
    public Func<Task>? OnDataChangedAsync { get; set; }

    public ObservableCollection<LookupItem> Chambers { get; } = [];
    public ObservableCollection<BrewAgingLotUiModel> AgingLots { get; } = [];
    public ObservableCollection<BrewAgingReadingUiModel> SelectedLotReadings { get; } = [];
    private List<BrewAgingLotDto> _allAgingLots = [];

    public BreweryAgingControl()
    {
        InitializeComponent();

        ChamberFilterComboBox.ItemsSource = Chambers;
        AgingLotsDataGrid.ItemsSource = AgingLots;
        AgingReadingsListBox.ItemsSource = SelectedLotReadings;

        Loaded += async (_, _) => await LoadAgingDataAsync();
    }

    public async Task LoadAgingDataAsync()
    {
        try
        {
            var chambers = await ApiService.Instance.GetAsync<List<BrewAgingChamberDto>>(ApiEndpoints.Brewery.AGING_CHAMBERS) ?? [];
            Chambers.Clear();
            foreach (var c in chambers)
                Chambers.Add(new LookupItem(c.Id, c.Name));

            if (Chambers.Count > 0 && ChamberFilterComboBox.SelectedIndex < 0)
                ChamberFilterComboBox.SelectedIndex = 0;

            _allAgingLots = await ApiService.Instance.GetAsync<List<BrewAgingLotDto>>(ApiEndpoints.Brewery.AGING_LOTS_ACTIVE) ?? [];
            ApplyChamberFilter();

            SetStatus(KEY_DATA_LOADED, Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusFormatted(KEY_DATA_LOAD_ERR, Brushes.Red, ex.Message);
        }
    }

    private void ChamberFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyChamberFilter();
    }

    private void ApplyChamberFilter()
    {
        var selectedId = (AgingLotsDataGrid.SelectedItem as BrewAgingLotUiModel)?.Id;
        var selectedChamberId = ChamberFilterComboBox.SelectedValue is Guid id && id != Guid.Empty ? id : (Guid?)null;

        var filtered = selectedChamberId.HasValue
            ? _allAgingLots.Where(l => l.AgingChamberId == selectedChamberId.Value)
            : _allAgingLots;

        AgingLots.Clear();
        foreach (var l in filtered)
        {
            AgingLots.Add(new BrewAgingLotUiModel
            {
                Id = l.Id,
                BatchNumber = l.BatchNumber,
                UnitsCount = l.UnitsCount,
                InitialQuantity = l.InitialQuantity,
                CurrentQuantity = l.CurrentQuantity,
                TargetReleaseDate = l.TargetReleaseDate,
                Readings = l.Readings
            });
        }

        if (selectedId.HasValue)
            AgingLotsDataGrid.SelectedItem = AgingLots.FirstOrDefault(x => x.Id == selectedId.Value);
        else if (AgingLots.Count > 0)
            AgingLotsDataGrid.SelectedIndex = 0;
        else
            SelectedLotReadings.Clear();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await LoadAgingDataAsync();
    }

    private void AgingLotsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectedLotReadings.Clear();
        if (AgingLotsDataGrid.SelectedItem is not BrewAgingLotUiModel selected) return;

        foreach (var r in selected.Readings)
        {
            var dateStr = r.RecordedAt.ToLocalTime().ToString(READING_DATE_FMT);
            var tempStr = r.Temperature.HasValue ? $"{r.Temperature.Value:0.#}°C" : string.Empty;
            var gravityStr = r.GravityPlato.HasValue ? $"{r.GravityPlato.Value:0.0}°P" : string.Empty;
            var phStr = r.Ph.HasValue ? $"pH {r.Ph.Value:0.00}" : string.Empty;
            var pressureStr = r.PressureBar.HasValue ? $"{r.PressureBar.Value:0.00} bar" : string.Empty;

            var parts = new[] { dateStr, tempStr, gravityStr, phStr, pressureStr, r.SensoryNotes }
                .Where(p => !string.IsNullOrWhiteSpace(p));

            SelectedLotReadings.Add(new BrewAgingReadingUiModel
            {
                Summary = string.Join(READING_SEP, parts)
            });
        }
    }

    private async void AddAgingReading_Click(object sender, RoutedEventArgs e)
    {
        if (AgingLotsDataGrid.SelectedItem is not BrewAgingLotUiModel selected)
        {
            SetStatus(KEY_INVALID_INPUT, Brushes.Red);
            return;
        }

        decimal? temp = null;
        if (!string.IsNullOrWhiteSpace(AgingTempTextBox.Text))
        {
            if (!TryParseDecimal(AgingTempTextBox.Text, out var parsedTemp))
            {
                SetStatus(KEY_INVALID_INPUT, Brushes.Red);
                return;
            }
            temp = parsedTemp;
        }

        decimal? gravity = null;
        if (!string.IsNullOrWhiteSpace(AgingGravityTextBox.Text))
        {
            if (!TryParseDecimal(AgingGravityTextBox.Text, out var parsedGravity) || parsedGravity < 0)
            {
                SetStatus(KEY_INVALID_INPUT, Brushes.Red);
                return;
            }
            gravity = parsedGravity;
        }

        decimal? ph = null;
        if (!string.IsNullOrWhiteSpace(AgingPhTextBox.Text))
        {
            if (!TryParseDecimal(AgingPhTextBox.Text, out var parsedPh) || parsedPh <= 0 || parsedPh > 14)
            {
                SetStatus(KEY_INVALID_INPUT, Brushes.Red);
                return;
            }
            ph = parsedPh;
        }

        decimal? pressure = null;
        if (!string.IsNullOrWhiteSpace(AgingPressureTextBox.Text))
        {
            if (!TryParseDecimal(AgingPressureTextBox.Text, out var parsedPressure) || parsedPressure < 0)
            {
                SetStatus(KEY_INVALID_INPUT, Brushes.Red);
                return;
            }
            pressure = parsedPressure;
        }

        var url = ApiEndpoints.Brewery.AddAgingReading(selected.Id);
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new AddBrewAgingReadingRequest(
            temp,
            gravity,
            ph,
            pressure,
            string.IsNullOrWhiteSpace(AgingNotesTextBox.Text) ? null : AgingNotesTextBox.Text.Trim()));

        if (isSuccess)
        {
            AgingTempTextBox.Clear();
            AgingGravityTextBox.Clear();
            AgingPhTextBox.Clear();
            AgingPressureTextBox.Clear();
            AgingNotesTextBox.Clear();

            await LoadAgingDataAsync();
            SetStatus(KEY_READING_ADDED, Brushes.Green);
        }
        else
        {
            SetStatusRaw(error, Brushes.Red);
        }
    }

    private async void ReleaseLot_Click(object sender, RoutedEventArgs e)
    {
        if (AgingLotsDataGrid.SelectedItem is not BrewAgingLotUiModel selected)
        {
            SetStatus(KEY_INVALID_INPUT, Brushes.Red);
            return;
        }

        var url = ApiEndpoints.Brewery.ReleaseAgingLot(selected.Id);
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new ReleaseBrewAgingLotRequest(null));

        if (isSuccess)
        {
            await LoadAgingDataAsync();
            if (OnDataChangedAsync != null) await OnDataChangedAsync();
            SetStatus(KEY_LOT_RELEASED, Brushes.Green);
        }
        else
        {
            SetStatusRaw(error, Brushes.Red);
        }
    }

    private async void DiscardLot_Click(object sender, RoutedEventArgs e)
    {
        if (AgingLotsDataGrid.SelectedItem is not BrewAgingLotUiModel selected)
        {
            SetStatus(KEY_INVALID_INPUT, Brushes.Red);
            return;
        }

        var reason = string.IsNullOrWhiteSpace(AgingNotesTextBox.Text)
            ? DEFAULT_DISCARD_REASON
            : AgingNotesTextBox.Text.Trim();

        var url = ApiEndpoints.Brewery.DiscardAgingLot(selected.Id);
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new DiscardBrewAgingLotRequest(reason, null));

        if (isSuccess)
        {
            AgingNotesTextBox.Clear();
            await LoadAgingDataAsync();
            if (OnDataChangedAsync != null) await OnDataChangedAsync();
            SetStatus(KEY_LOT_DISCARDED, Brushes.Green);
        }
        else
        {
            SetStatusRaw(error, Brushes.Red);
        }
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

    private void SetStatus(string resourceKey, Brush color)
    {
        if (StatusTextBlock == null) return;
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = Get(resourceKey);
    }

    private void SetStatusFormatted(string resourceKey, Brush color, params object[] args)
    {
        if (StatusTextBlock == null) return;
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = string.Format(Get(resourceKey), args);
    }

    private void SetStatusRaw(string rawText, Brush color)
    {
        if (StatusTextBlock == null) return;
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = rawText;
    }
}