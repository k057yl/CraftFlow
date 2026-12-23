using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Pages.CheeseMaking.Controls.Windows;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.CheeseMaking.Controls;

public sealed class AgingReadingUiModel
{
    public string Summary { get; init; } = string.Empty;
}

public partial class AgingControl : UserControl
{
    private const string SEGMENT_ITEMS = "items";
    private const string SEGMENT_READINGS = "readings";
    private const string READING_DATE_FORMAT = "dd.MM HH:mm";
    private const string TEMP_DISPLAY_FORMAT = "{0:0.#}°C";
    private const string HUMIDITY_DISPLAY_FORMAT = "{0:0.#}%";
    private const string WEIGHT_DISPLAY_FORMAT = "{0:0.###} {1}";
    private const string READING_PARTS_SEPARATOR = " | ";
    private const string ACTIONS_SEPARATOR = ", ";
    private const string KEY_WEIGHT_SHRINKAGE_FMT = "AGING_READING_WEIGHT_SHRINKAGE_FMT";

    private const decimal MIN_HUMIDITY = 0m;
    private const decimal MAX_HUMIDITY = 100m;

    private const string KEY_MSG_TRANSFER_SUCCESS = "CHEESE_AGING_MSG_TRANSFER_SUCCESS";
    private const string KEY_ERR_SELECT_LOT = "CHEESE_AGING_ERR_SELECT_LOT";
    private const string KEY_MSG_RELEASE_SUCCESS = "CHEESE_AGING_MSG_RELEASE_SUCCESS";
    private const string KEY_MSG_READING_ADDED = "CHEESE_AGING_MSG_READING_ADDED";
    private const string KEY_ERR_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";
    private const string KEY_ERR_DATA_LOAD_FMT = "UI_ERR_DATA_LOAD_FMT";
    private const string KEY_UNIT_KG = "UI_UNIT_KG";
    private const string KEY_BADGE_FLIPPED = "CHEESE_AGING_BADGE_FLIPPED";
    private const string KEY_BADGE_WASHED = "CHEESE_AGING_BADGE_WASHED";

    public ObservableCollection<LookupItem> Warehouses { get; set; } = [];
    public ObservableCollection<BatchReadyForAgingDto> CompletedBatches { get; set; } = [];
    public ObservableCollection<LookupItem> AgingChambers { get; set; } = [];
    public ObservableCollection<AgingReadingUiModel> SelectedLotReadings { get; } = [];

    private ObservableCollection<LookupItem> _activeAgingLots = [];
    public ObservableCollection<LookupItem> ActiveAgingLots
    {
        get => _activeAgingLots;
        set { _activeAgingLots = value; ActiveAgingLotsComboBox.ItemsSource = _activeAgingLots; }
    }

    private ObservableCollection<AgingLotSummaryDto> _agingLotsSummary = [];
    public ObservableCollection<AgingLotSummaryDto> AgingLotsSummary
    {
        get => _agingLotsSummary;
        set
        {
            _agingLotsSummary = value;
            AgingLotsDataGrid.ItemsSource = _agingLotsSummary;

            if (_agingLotsSummary.Count > 0 && AgingLotsDataGrid.SelectedItem is null)
            {
                AgingLotsDataGrid.SelectedIndex = 0;
            }
            else if (_agingLotsSummary.Count == 0)
            {
                SelectedLotReadings.Clear();
            }
        }
    }

    public TextBlock? StatusTextBlock { get; set; }
    public CheeseMakingPage? ParentPage { get; set; }

    private List<AgingReadingDto> _currentLotReadings = [];

    public AgingControl()
    {
        InitializeComponent();

        AgingLotsDataGrid.ItemsSource = AgingLotsSummary;
        ActiveAgingLotsComboBox.ItemsSource = ActiveAgingLots;
        ReadingsHistoryListBox.ItemsSource = SelectedLotReadings;
    }

    private async void OpenTransferWindow_Click(object sender, RoutedEventArgs e)
    {
        await OpenTransferWindowAsync();
    }

    public async Task OpenTransferWindowAsync(Guid? preselectedBatchId = null)
    {
        var window = new TransferToAgingWindow(CompletedBatches, AgingChambers, preselectedBatchId)
        {
            Owner = Window.GetWindow(this)
        };

        if (window.ShowDialog() == true)
        {
            SetStatus(KEY_MSG_TRANSFER_SUCCESS, Brushes.Green);

            if (ParentPage != null)
            {
                await ParentPage.LoadDataExternalAsync();
            }
        }
    }

    private async void AgingLotsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectedLotReadings.Clear();

        if (AgingLotsDataGrid.SelectedItem is AgingLotSummaryDto selectedLot)
        {
            ActiveAgingLotsComboBox.SelectedValue = selectedLot.LotId;
            await LoadReadingsForLotAsync(selectedLot.LotId);
        }
    }

    private void OpenWeightChart_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (AgingLotsDataGrid.SelectedItem is not AgingLotSummaryDto selectedLot)
            return;

        var samples = _currentLotReadings
            .Where(r => r.SampleWeightKg.HasValue)
            .Select(r => new WeightChartSample(r.RecordedAt, r.SampleWeightKg!.Value))
            .ToList();

        var chartWindow = new AgingWeightChartWindow(
            selectedLot.BatchNumber,
            selectedLot.ChamberName,
            selectedLot.InitialQuantity,
            selectedLot.DaysInChamber,
            samples)
        {
            Owner = Window.GetWindow(this)
        };

        chartWindow.ShowDialog();
    }

    private async Task LoadReadingsForLotAsync(Guid lotId)
    {
        try
        {
            var url = $"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{lotId}/{SEGMENT_READINGS}";
            var readings = await ApiService.Instance.GetAsync<List<AgingReadingDto>>(url) ?? [];
            _currentLotReadings = readings;

            SelectedLotReadings.Clear();
            var kgUnit = Get(KEY_UNIT_KG);
            var flippedLabel = Get(KEY_BADGE_FLIPPED);
            var washedLabel = Get(KEY_BADGE_WASHED);
            var initialWeight = AgingLotsSummary.FirstOrDefault(l => l.LotId == lotId)?.InitialQuantity ?? 0m;

            foreach (var r in readings)
            {
                var dateStr = r.RecordedAt.ToLocalTime().ToString(READING_DATE_FORMAT, CultureInfo.CurrentCulture);
                var tempStr = r.Temperature.HasValue ? string.Format(CultureInfo.CurrentCulture, TEMP_DISPLAY_FORMAT, r.Temperature.Value) : string.Empty;
                var humStr = r.HumidityPercentage.HasValue ? string.Format(CultureInfo.CurrentCulture, HUMIDITY_DISPLAY_FORMAT, r.HumidityPercentage.Value) : string.Empty;

                string weightStr = string.Empty;
                if (r.SampleWeightKg.HasValue)
                {
                    if (initialWeight > 0 && r.SampleWeightKg.Value < initialWeight)
                    {
                        decimal shrinkagePct = ((initialWeight - r.SampleWeightKg.Value) / initialWeight) * 100m;
                        weightStr = string.Format(CultureInfo.CurrentCulture, Get(KEY_WEIGHT_SHRINKAGE_FMT), r.SampleWeightKg.Value, kgUnit, shrinkagePct);
                    }
                    else
                    {
                        weightStr = string.Format(CultureInfo.CurrentCulture, WEIGHT_DISPLAY_FORMAT, r.SampleWeightKg.Value, kgUnit);
                    }
                }

                var actions = string.Join(ACTIONS_SEPARATOR, new[]
                {
                    r.Flipped ? flippedLabel : null,
                    r.WashedOrBrushed ? washedLabel : null
                }.Where(x => !string.IsNullOrWhiteSpace(x)));

                var parts = new[] { dateStr, tempStr, humStr, weightStr, actions, r.SensoryNotes }
                    .Where(p => !string.IsNullOrWhiteSpace(p));

                SelectedLotReadings.Add(new AgingReadingUiModel
                {
                    Summary = string.Join(READING_PARTS_SEPARATOR, parts)
                });
            }
        }
        catch (Exception ex)
        {
            SetStatusFormatted(KEY_ERR_DATA_LOAD_FMT, Brushes.Red, ex.Message);
        }
    }

    private async void AddReading_Click(object sender, RoutedEventArgs e)
    {
        if (AgingLotsDataGrid.SelectedItem is not AgingLotSummaryDto selectedLot)
        {
            SetStatus(KEY_ERR_SELECT_LOT, Brushes.Red);
            return;
        }

        decimal? temperature = null;
        if (!string.IsNullOrWhiteSpace(ReadingTempTextBox.Text))
        {
            if (!TryParseDecimal(ReadingTempTextBox.Text, out var parsedTemp))
            {
                SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
                return;
            }
            temperature = parsedTemp;
        }

        decimal? humidity = null;
        if (!string.IsNullOrWhiteSpace(ReadingHumidityTextBox.Text))
        {
            if (!TryParseDecimal(ReadingHumidityTextBox.Text, out var parsedHumidity) ||
                parsedHumidity < MIN_HUMIDITY ||
                parsedHumidity > MAX_HUMIDITY)
            {
                SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
                return;
            }
            humidity = parsedHumidity;
        }

        decimal? sampleWeight = null;
        if (!string.IsNullOrWhiteSpace(ReadingSampleWeightTextBox.Text))
        {
            if (!TryParseDecimal(ReadingSampleWeightTextBox.Text, out var parsedWeight) || parsedWeight <= 0)
            {
                SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
                return;
            }
            sampleWeight = parsedWeight;
        }

        var url = $"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{selectedLot.LotId}/{SEGMENT_READINGS}";
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new
        {
            Temperature = temperature,
            HumidityPercentage = humidity,
            SampleWeightKg = sampleWeight,
            Flipped = FlippedCheckBox.IsChecked == true,
            WashedOrBrushed = WashedOrBrushedCheckBox.IsChecked == true,
            SensoryNotes = string.IsNullOrWhiteSpace(SensoryNotesTextBox.Text) ? null : SensoryNotesTextBox.Text.Trim()
        });

        if (isSuccess)
        {
            ReadingTempTextBox.Clear();
            ReadingHumidityTextBox.Clear();
            ReadingSampleWeightTextBox.Clear();
            FlippedCheckBox.IsChecked = false;
            WashedOrBrushedCheckBox.IsChecked = false;
            SensoryNotesTextBox.Clear();

            await LoadReadingsForLotAsync(selectedLot.LotId);
            SetStatus(KEY_MSG_READING_ADDED, Brushes.Green);
        }
        else
        {
            SetStatusRaw(error, Brushes.Red);
        }
    }

    private async void ReleaseFromAging_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveAgingLotsComboBox.SelectedValue is not Guid lotId)
        {
            SetStatus(KEY_ERR_SELECT_LOT, Brushes.Red);
            return;
        }

        var details = await ApiService.Instance.GetAsync<GetAgingLotDetailsDto>($"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{lotId}");
        if (details == null) return;

        var items = await ApiService.Instance.GetAsync<List<GetAgingLotItemDto>>($"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{lotId}/{SEGMENT_ITEMS}");

        var selectedLotName = (ActiveAgingLotsComboBox.SelectedItem as LookupItem)?.Name ?? string.Empty;
        var selectedChamberName = AgingLotsSummary.FirstOrDefault(l => l.LotId == lotId)?.ChamberName ?? string.Empty;

        var weighWindow = new LotReleaseWeighingWindow(
            selectedLotName,
            selectedChamberName,
            details.TotalBatchCost,
            details.UnitsCount,
            Warehouses,
            items
        )
        {
            Owner = Window.GetWindow(this)
        };

        if (weighWindow.ShowDialog() == true)
        {
            var response = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.CheeseMaking.AGING_LOTS_RELEASE, new
            {
                AgingLotId = lotId,
                TargetWarehouseId = weighWindow.TargetWarehouseId,
                ActualFinalQuantity = weighWindow.TotalWeight,
                UnitsCount = weighWindow.ValidUnitsCount,
                UnitPrice = weighWindow.UnitPrice,
                CustomBatchNumber = weighWindow.CustomBatchNumber,
                StorageLocationIds = weighWindow.SelectedStorageLocationIds.Count > 0 ? weighWindow.SelectedStorageLocationIds : null,
                HeadWeights = weighWindow.ValidHeadWeights,
                DiscardedItemIds = weighWindow.DiscardedItemIds.Count > 0 ? weighWindow.DiscardedItemIds : null,
                ExpirationDate = weighWindow.ExpirationDate
            });

            if (response.IsSuccess)
            {
                SetStatus(KEY_MSG_RELEASE_SUCCESS, Brushes.Green);

                if (ParentPage != null)
                {
                    await ParentPage.LoadDataExternalAsync();
                }
            }
            else
            {
                SetStatusFormatted(KEY_ERR_DATA_LOAD_FMT, Brushes.Red, response.ContentOrError);
            }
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
        var format = Get(resourceKey);
        StatusTextBlock.Text = string.Format(format, args);
    }

    private void SetStatusRaw(string rawText, Brush color)
    {
        if (StatusTextBlock == null) return;
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = rawText;
    }
}