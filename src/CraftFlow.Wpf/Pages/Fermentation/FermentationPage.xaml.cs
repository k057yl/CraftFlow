using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Fermentation;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Models.Fermentations;
using CraftFlow.Wpf.Pages.Fermentation.Windows;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Fermentation;

public sealed class PackagingUnitRow : INotifyPropertyChanged
{
    private const string DEFAULT_WEIGHT_TEXT = "0";
    private const string KEY_UNIT_ROW_LABEL_FMT = "FERM_UNIT_ROW_LABEL_FMT";

    private string _weightText = DEFAULT_WEIGHT_TEXT;
    public int Index { get; init; }
    public string Label => string.Format(Get(KEY_UNIT_ROW_LABEL_FMT), Index);

    public string WeightText
    {
        get => _weightText;
        set
        {
            if (_weightText != value)
            {
                _weightText = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WeightText)));
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public partial class FermentationPage : Page
{
    private const string KEY_DATA_LOADED = "UI_MSG_DATA_LOADED_SUCCESS";
    private const string KEY_DATA_LOAD_ERR = "UI_ERR_DATA_LOAD_FMT";
    private const string KEY_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";
    private const string KEY_MSG_CREATED = "FERM_MSG_PASSPORT_CREATED";
    private const string KEY_MSG_COMPLETED = "FERM_MSG_COMPLETED";
    private const string KEY_MSG_READING_ADDED = "FERM_MSG_READING_ADDED";
    private const string KEY_MSG_MOVED_COLD = "FERM_MSG_MOVED_COLD";
    private const string DATE_FMT = "dd.MM HH:mm";
    private const string READING_SEP = " | ";
    private const string ACTION_SEP = ", ";
    private const string TAG_DEGASSED = "CO2";
    private const string TAG_BRINE = "+Brine";

    public ObservableCollection<LookupItem> RawMaterialWarehouses { get; } = [];
    public ObservableCollection<LookupItem> WorkshopWarehouses { get; } = [];
    public ObservableCollection<LookupItem> DestinationWarehouses { get; } = [];
    public ObservableCollection<LookupItem> Recipes { get; } = [];

    public ObservableCollection<FermentationBatchUiModel> FermentationBatches { get; } = [];
    public ObservableCollection<FermentationReadingUiModel> SelectedBatchReadings { get; } = [];
    public ObservableCollection<LookupItem> ActiveProductionBatches { get; } = [];

    public FermentationPage()
    {
        InitializeComponent();

        ActiveFermentationComboBox.ItemsSource = ActiveProductionBatches;
        FermentationBatchesDataGrid.ItemsSource = FermentationBatches;
        ReadingsHistoryListBox.ItemsSource = SelectedBatchReadings;

        FermentationDiscardView.StatusTextBlock = StatusTextBlock;
        FermentationDiscardView.ActiveBatches = ActiveProductionBatches;
        FermentationDiscardView.OnDataChangedAsync = LoadDataAsync;
        FermentationDiscardView.DiscardBatchAsync = (batchId, reason) =>
            ApiService.Instance.PostAndReadAsync(
                $"{ApiEndpoints.Fermentation.BATCHES}/{batchId}/{ApiEndpoints.Fermentation.DISCARD}",
                new { FermentationBatchId = batchId, Reason = reason });

        Loaded += async (s, e) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var warehouses = await ApiService.Instance.GetAsync<List<WarehouseDto>>(ApiEndpoints.Inventory.WAREHOUSES) ?? [];

            RawMaterialWarehouses.Clear();
            WorkshopWarehouses.Clear();
            DestinationWarehouses.Clear();

            foreach (var w in warehouses)
            {
                var item = new LookupItem(w.Id, w.Name);
                if (w.Type == WarehouseType.PRODUCTION_WORKSHOP)
                {
                    if (w.TargetModule is null or AppModule.FERMENTATION)
                    {
                        WorkshopWarehouses.Add(item);
                    }
                }
                else
                {
                    RawMaterialWarehouses.Add(item);
                    DestinationWarehouses.Add(item);
                }
            }

            if (RawMaterialWarehouses.Count == 0)
                warehouses.ForEach(w => RawMaterialWarehouses.Add(new LookupItem(w.Id, w.Name)));

            var recipes = await ApiService.Instance.GetAsync<List<LookupDto>>(
                $"{ApiEndpoints.Catalog.RECIPES}?includeArchived=false&module={AppModule.FERMENTATION}&isSemiFinished=false");

            Recipes.Clear();
            recipes?.ForEach(r => Recipes.Add(new LookupItem(r.Id, r.Name)));

            var selectedId = (FermentationBatchesDataGrid.SelectedItem as FermentationBatchUiModel)?.Id;
            var batches = await ApiService.Instance.GetAsync<List<FermentationBatchDto>>($"{ApiEndpoints.Fermentation.BATCHES}?includeCompleted=false");

            FermentationBatches.Clear();
            ActiveProductionBatches.Clear();

            if (batches != null)
            {
                foreach (var b in batches)
                {
                    FermentationBatches.Add(new FermentationBatchUiModel
                    {
                        Id = b.Id,
                        BatchNumber = b.BatchNumber,
                        RecipeName = b.RecipeName,
                        SubstrateWeightKg = b.SubstrateWeightKg,
                        CurrentPh = b.CurrentPh,
                        VesselInfo = b.VesselInfo,
                        Stage = b.Stage,
                        DaysElapsed = b.DaysElapsed,
                        Readings = b.Readings
                    });

                    ActiveProductionBatches.Add(new LookupItem(b.Id, $"{b.BatchNumber} — {b.RecipeName}"));
                }
            }

            if (selectedId.HasValue)
            {
                FermentationBatchesDataGrid.SelectedItem = FermentationBatches.FirstOrDefault(x => x.Id == selectedId.Value);
            }
            else if (FermentationBatches.Count > 0)
            {
                FermentationBatchesDataGrid.SelectedIndex = 0;
            }
            else
            {
                SelectedBatchReadings.Clear();
            }

            SetStatus(KEY_DATA_LOADED, Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusFormatted(KEY_DATA_LOAD_ERR, Brushes.Red, ex.Message);
        }
    }

    private async void OpenStartFermentationWindow_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new StartFermentationWindow(
            Recipes,
            RawMaterialWarehouses,
            WorkshopWarehouses,
            DestinationWarehouses)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
            SetStatus(KEY_MSG_CREATED, Brushes.Green);
        }
    }

    private async void OpenCompleteFermentationWindow_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveFermentationComboBox.SelectedValue is not Guid batchId || batchId == Guid.Empty)
        {
            SetStatus(KEY_INVALID_INPUT, Brushes.Red);
            return;
        }

        var selected = FermentationBatches.FirstOrDefault(b => b.Id == batchId);
        if (selected == null) return;

        decimal rawCost = 0m;
        try
        {
            var costData = await ApiService.Instance.GetAsync<BatchCostDto>($"{ApiEndpoints.Finance.PRODUCTION_COSTING}/{selected.Id}");
            rawCost = costData?.TotalRawMaterialCost ?? 0m;
        }
        catch { }

        var dialog = new CompleteFermentationWindow(
            selected.Id,
            selected.BatchNumber,
            selected.RecipeName,
            selected.SubstrateWeightKg,
            rawCost)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
            SetStatus(KEY_MSG_COMPLETED, Brushes.Green);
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

    private void FermentationBatchesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectedBatchReadings.Clear();
        if (FermentationBatchesDataGrid.SelectedItem is not FermentationBatchUiModel selected)
        {
            return;
        }

        ActiveFermentationComboBox.SelectedValue = selected.Id;

        foreach (var r in selected.Readings)
        {
            var dateStr = r.RecordedAt.ToLocalTime().ToString(DATE_FMT);
            var phStr = r.Ph.HasValue ? $"pH {r.Ph.Value:0.00}" : string.Empty;
            var tempStr = r.Temperature.HasValue ? $"{r.Temperature.Value:0.#}°C" : string.Empty;
            var actions = string.Join(ACTION_SEP, new[]
            {
                r.DegassedOrBurped ? TAG_DEGASSED : null,
                r.BrineToppedUp ? TAG_BRINE : null
            }.Where(x => x != null));

            var parts = new[] { dateStr, phStr, tempStr, actions, r.SensoryNotes }
                .Where(p => !string.IsNullOrWhiteSpace(p));

            SelectedBatchReadings.Add(new FermentationReadingUiModel
            {
                Summary = string.Join(READING_SEP, parts)
            });
        }
    }

    private async void AddReading_Click(object sender, RoutedEventArgs e)
    {
        if (FermentationBatchesDataGrid.SelectedItem is not FermentationBatchUiModel selected)
        {
            SetStatus(KEY_INVALID_INPUT, Brushes.Red);
            return;
        }

        decimal? ph = null;
        if (!string.IsNullOrWhiteSpace(ReadingPhTextBox.Text))
        {
            if (!TryParseDecimal(ReadingPhTextBox.Text, out var parsedPh) || parsedPh <= 0 || parsedPh > 14)
            {
                SetStatus(KEY_INVALID_INPUT, Brushes.Red);
                return;
            }
            ph = parsedPh;
        }

        decimal? temp = null;
        if (!string.IsNullOrWhiteSpace(ReadingTempTextBox.Text))
        {
            if (!TryParseDecimal(ReadingTempTextBox.Text, out var parsedTemp))
            {
                SetStatus(KEY_INVALID_INPUT, Brushes.Red);
                return;
            }
            temp = parsedTemp;
        }

        var url = $"{ApiEndpoints.Fermentation.BATCHES}/{selected.Id}/{ApiEndpoints.Fermentation.READINGS}";
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new
        {
            Ph = ph,
            Temperature = temp,
            DegassedOrBurped = DegassedCheckBox.IsChecked == true,
            BrineToppedUp = BrineToppedUpCheckBox.IsChecked == true,
            SensoryNotes = string.IsNullOrWhiteSpace(SensoryNotesTextBox.Text) ? null : SensoryNotesTextBox.Text.Trim()
        });

        if (isSuccess)
        {
            ReadingPhTextBox.Clear();
            ReadingTempTextBox.Clear();
            DegassedCheckBox.IsChecked = false;
            BrineToppedUpCheckBox.IsChecked = false;
            SensoryNotesTextBox.Clear();

            await LoadDataAsync();
            SetStatus(KEY_MSG_READING_ADDED, Brushes.Green);
        }
        else
        {
            SetStatusRaw(error, Brushes.Red);
        }
    }

    private async void MoveToCold_Click(object sender, RoutedEventArgs e)
    {
        if (FermentationBatchesDataGrid.SelectedItem is not FermentationBatchUiModel selected) return;

        var url = $"{ApiEndpoints.Fermentation.BATCHES}/{selected.Id}/{ApiEndpoints.Fermentation.MOVE_TO_COLD}";
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new { });

        if (isSuccess)
        {
            await LoadDataAsync();
            SetStatus(KEY_MSG_MOVED_COLD, Brushes.Green);
        }
        else
        {
            SetStatusRaw(error, Brushes.Red);
        }
    }

    private void SetStatus(string resourceKey, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = Get(resourceKey);
    }

    private void SetStatusFormatted(string resourceKey, Brush color, params object[] args)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = string.Format(Get(resourceKey), args);
    }

    private void SetStatusRaw(string rawText, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = rawText;
    }
}