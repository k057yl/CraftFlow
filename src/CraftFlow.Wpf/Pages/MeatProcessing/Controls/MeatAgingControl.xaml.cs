using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.MeatProcessing.Controls;

public sealed class MeatAgingLotUiModel
{
    private const string WEIGHT_UNIT = "kg";
    private const string DATE_FMT = "dd.MM.yyyy";

    public Guid Id { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public int UnitsCount { get; init; }
    public decimal InitialQuantityKg { get; init; }
    public decimal CurrentQuantityKg { get; init; }
    public decimal ShrinkagePercentage { get; init; }
    public DateTime TargetReleaseDate { get; init; }
    public IReadOnlyList<MeatAgingReadingDto> Readings { get; init; } = [];

    public string InitialWeightDisplay => $"{InitialQuantityKg:0.##} {WEIGHT_UNIT}";
    public string CurrentWeightDisplay => $"{CurrentQuantityKg:0.##} {WEIGHT_UNIT}";
    public string ShrinkageDisplay => $"{ShrinkagePercentage:0.##}%";
    public string TargetReleaseDisplay => TargetReleaseDate.ToLocalTime().ToString(DATE_FMT);
}

public sealed class MeatAgingReadingUiModel
{
    public string Summary { get; init; } = string.Empty;
}

public partial class MeatAgingControl : UserControl
{
    private const string KEY_DATA_LOADED = "UI_MSG_DATA_LOADED_SUCCESS";
    private const string KEY_DATA_LOAD_ERR = "UI_ERR_DATA_LOAD_FMT";
    private const string KEY_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";
    private const string KEY_READING_ADDED = "MEAT_MSG_READING_ADDED";
    private const string KEY_LOT_RELEASED = "MEAT_AGING_MSG_RELEASED";
    private const string KEY_LOT_DISCARDED = "MEAT_AGING_MSG_DISCARDED";
    private const string DEFAULT_DISCARD_REASON = "Manual discard";

    private const string READING_DATE_FMT = "dd.MM HH:mm";
    private const string READING_SEP = " | ";
    private const string TAG_TURNED = "Turned";
    private const string TAG_SMOKED = "Smoked";
    private const string UNIT_KG = "kg";

    public TextBlock? StatusTextBlock { get; set; }
    public Func<Task>? OnDataChangedAsync { get; set; }

    public ObservableCollection<LookupItem> Chambers { get; } = [];
    public ObservableCollection<MeatAgingLotUiModel> AgingLots { get; } = [];
    public ObservableCollection<MeatAgingReadingUiModel> SelectedLotReadings { get; } = [];
    private List<MeatAgingLotDto> _allAgingLots = [];

    public MeatAgingControl()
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
            var chambers = await ApiService.Instance.GetAsync<List<MeatAgingChamberDto>>(ApiEndpoints.MeatProcessing.AGING_CHAMBERS) ?? [];
            Chambers.Clear();
            foreach (var c in chambers)
                Chambers.Add(new LookupItem(c.Id, c.Name));

            if (Chambers.Count > 0 && ChamberFilterComboBox.SelectedIndex < 0)
                ChamberFilterComboBox.SelectedIndex = 0;

            _allAgingLots = await ApiService.Instance.GetAsync<List<MeatAgingLotDto>>(ApiEndpoints.MeatProcessing.AGING_LOTS_ACTIVE) ?? [];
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
        var selectedId = (AgingLotsDataGrid.SelectedItem as MeatAgingLotUiModel)?.Id;
        var selectedChamberId = ChamberFilterComboBox.SelectedValue is Guid id && id != Guid.Empty ? id : (Guid?)null;

        var filtered = selectedChamberId.HasValue
            ? _allAgingLots.Where(l => l.MeatAgingChamberId == selectedChamberId.Value)
            : _allAgingLots;

        AgingLots.Clear();
        foreach (var l in filtered)
        {
            AgingLots.Add(new MeatAgingLotUiModel
            {
                Id = l.Id,
                BatchNumber = l.BatchNumber,
                UnitsCount = l.UnitsCount,
                InitialQuantityKg = l.InitialQuantityKg,
                CurrentQuantityKg = l.CurrentQuantityKg,
                ShrinkagePercentage = l.ShrinkagePercentage,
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
        if (AgingLotsDataGrid.SelectedItem is not MeatAgingLotUiModel selected) return;

        foreach (var r in selected.Readings)
        {
            var dateStr = r.RecordedAt.ToLocalTime().ToString(READING_DATE_FMT);
            var tempStr = r.Temperature.HasValue ? $"{r.Temperature.Value:0.#}°C" : string.Empty;
            var humStr = r.HumidityPercentage.HasValue ? $"{r.HumidityPercentage.Value:0.#}%" : string.Empty;
            var weightStr = r.SampleWeightKg.HasValue ? $"{r.SampleWeightKg.Value:0.##} {UNIT_KG}" : string.Empty;
            var turnedStr = r.Turned ? TAG_TURNED : string.Empty;
            var smokedStr = r.Smoked ? TAG_SMOKED : string.Empty;

            var parts = new[] { dateStr, tempStr, humStr, weightStr, turnedStr, smokedStr, r.SensoryNotes }
                .Where(p => !string.IsNullOrWhiteSpace(p));

            SelectedLotReadings.Add(new MeatAgingReadingUiModel
            {
                Summary = string.Join(READING_SEP, parts)
            });
        }
    }

    private async void AddAgingReading_Click(object sender, RoutedEventArgs e)
    {
        if (AgingLotsDataGrid.SelectedItem is not MeatAgingLotUiModel selected)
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

        decimal? humidity = null;
        if (!string.IsNullOrWhiteSpace(AgingHumidityTextBox.Text))
        {
            if (!TryParseDecimal(AgingHumidityTextBox.Text, out var parsedHum) || parsedHum < 0 || parsedHum > 100)
            {
                SetStatus(KEY_INVALID_INPUT, Brushes.Red);
                return;
            }
            humidity = parsedHum;
        }

        decimal? sampleWeight = null;
        if (!string.IsNullOrWhiteSpace(AgingSampleWeightTextBox.Text))
        {
            if (!TryParseDecimal(AgingSampleWeightTextBox.Text, out var parsedWeight) || parsedWeight <= 0)
            {
                SetStatus(KEY_INVALID_INPUT, Brushes.Red);
                return;
            }
            sampleWeight = parsedWeight;
        }

        var url = ApiEndpoints.MeatProcessing.AddAgingReading(selected.Id);
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new AddMeatAgingReadingRequest(
            temp,
            humidity,
            sampleWeight,
            TurnedCheckBox.IsChecked == true,
            SmokedCheckBox.IsChecked == true,
            string.IsNullOrWhiteSpace(AgingNotesTextBox.Text) ? null : AgingNotesTextBox.Text.Trim()));

        if (isSuccess)
        {
            AgingTempTextBox.Clear();
            AgingHumidityTextBox.Clear();
            AgingSampleWeightTextBox.Clear();
            TurnedCheckBox.IsChecked = false;
            SmokedCheckBox.IsChecked = false;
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
        if (AgingLotsDataGrid.SelectedItem is not MeatAgingLotUiModel selected)
        {
            SetStatus(KEY_INVALID_INPUT, Brushes.Red);
            return;
        }

        var url = ApiEndpoints.MeatProcessing.ReleaseAgingLot(selected.Id);
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new ReleaseMeatAgingLotRequest(null));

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
        if (AgingLotsDataGrid.SelectedItem is not MeatAgingLotUiModel selected)
        {
            SetStatus(KEY_INVALID_INPUT, Brushes.Red);
            return;
        }

        var reason = string.IsNullOrWhiteSpace(AgingNotesTextBox.Text)
            ? DEFAULT_DISCARD_REASON
            : AgingNotesTextBox.Text.Trim();

        var url = ApiEndpoints.MeatProcessing.DiscardAgingLot(selected.Id);
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new DiscardMeatAgingLotRequest(null, reason));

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