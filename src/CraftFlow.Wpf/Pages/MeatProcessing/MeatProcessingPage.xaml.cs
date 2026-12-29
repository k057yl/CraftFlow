using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.MeatProcessing;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Models.MeatProcessing;
using CraftFlow.Wpf.Pages.MeatProcessing.Windows;
using CraftFlow.Wpf.Pages.Windows;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.MeatProcessing;

public sealed class MeatPackagingUnitRow : INotifyPropertyChanged
{
    private const string DEFAULT_WEIGHT_TEXT = "0";
    private const string KEY_UNIT_ROW_LABEL_FMT = "MEAT_UNIT_ROW_LABEL_FMT";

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

public partial class MeatProcessingPage : Page
{
    private const string KEY_DATA_LOADED = "UI_MSG_DATA_LOADED_SUCCESS";
    private const string KEY_DATA_LOAD_ERR = "UI_ERR_DATA_LOAD_FMT";
    private const string KEY_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";
    private const string KEY_BATCH_CREATED = "MEAT_MSG_BATCH_CREATED";
    private const string KEY_READING_ADDED = "MEAT_MSG_READING_ADDED";
    private const string KEY_COMPLETED = "MEAT_MSG_COMPLETED";
    private const string KEY_STAGE_CHANGED = "MEAT_MSG_STAGE_CHANGED";
    private const string KEY_UOM_KG = "UOM_KG";
    private const string READING_TURN_TAG = "Turn/Smoke";
    private const string READING_DATE_FMT = "dd.MM HH:mm";
    private const string READING_SEP = " | ";

    public ObservableCollection<LookupItem> RawMaterialWarehouses { get; } = [];
    public ObservableCollection<LookupItem> WorkshopWarehouses { get; } = [];
    public ObservableCollection<LookupItem> DestinationWarehouses { get; } = [];
    public ObservableCollection<LookupItem> Recipes { get; } = [];

    public ObservableCollection<MeatBatchUiModel> MeatBatches { get; } = [];
    public ObservableCollection<MeatReadingUiModel> SelectedBatchReadings { get; } = [];
    public ObservableCollection<LookupItem> ActiveProductionBatches { get; } = [];

    public MeatProcessingPage()
    {
        InitializeComponent();

        ActiveMeatComboBox.ItemsSource = ActiveProductionBatches;
        MeatBatchesDataGrid.ItemsSource = MeatBatches;
        ReadingsHistoryListBox.ItemsSource = SelectedBatchReadings;

        MeatAgingView.StatusTextBlock = StatusTextBlock;
        MeatAgingView.OnDataChangedAsync = LoadDataAsync;

        MeatDiscardView.StatusTextBlock = StatusTextBlock;
        MeatDiscardView.ActiveBatches = ActiveProductionBatches;
        MeatDiscardView.OnDataChangedAsync = LoadDataAsync;
        MeatDiscardView.DiscardBatchAsync = (batchId, reason) =>
            ApiService.Instance.PostAndReadAsync(
                $"{ApiEndpoints.MeatProcessing.BATCHES}/{batchId}/{ApiEndpoints.MeatProcessing.DISCARD}",
                new { Reason = reason });
        MeatDiscardView.LoadAgingLotsAsync = LoadMeatAgingLotsForDiscardAsync;
        MeatDiscardView.DiscardAgingLotAsync = (lotId, reason) =>
            ApiService.Instance.PostAndReadAsync(
                ApiEndpoints.MeatProcessing.DiscardAgingLot(lotId),
                new DiscardMeatAgingLotRequest(null, reason));
        MeatDiscardView.DiscardAgingItemsAsync = (lotId, itemIds, reason) =>
            ApiService.Instance.PostAndReadAsync(
                ApiEndpoints.MeatProcessing.DiscardAgingLotItems(lotId),
                new DiscardMeatAgingItemsRequest(itemIds, reason));

        Loaded += async (_, _) => await LoadDataAsync();
    }

    private static async Task<List<DiscardAgingLotUiModel>> LoadMeatAgingLotsForDiscardAsync()
    {
        var lots = await ApiService.Instance.GetAsync<List<MeatAgingLotDto>>(ApiEndpoints.MeatProcessing.AGING_LOTS_ACTIVE) ?? [];
        var unitKg = Get(KEY_UOM_KG);

        return lots.Select(l => new DiscardAgingLotUiModel
        {
            LotId = l.Id,
            BatchNumber = l.BatchNumber,
            UnitsCount = l.UnitsCount,
            CurrentQuantity = l.CurrentQuantityKg,
            UnitLabel = unitKg,
            TargetReleaseDate = l.TargetReleaseDate,
            Items = l.Items
                .Where(i => i.State == MeatAgingItemState.IN_CHAMBER)
                .Select(i => new DiscardAgingItemUiModel
                {
                    ItemId = i.Id,
                    ItemNumber = i.ItemNumber,
                    CurrentQuantity = i.CurrentWeightKg,
                    UnitLabel = unitKg
                }).ToList()
        }).ToList();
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
                    if (w.TargetModule is null or AppModule.MEAT_PROCESSING)
                        WorkshopWarehouses.Add(item);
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
                $"{ApiEndpoints.Catalog.RECIPES}?includeArchived=false&module={AppModule.MEAT_PROCESSING}&isSemiFinished=false");

            Recipes.Clear();
            recipes?.ForEach(r => Recipes.Add(new LookupItem(r.Id, r.Name)));

            var selectedId = (MeatBatchesDataGrid.SelectedItem as MeatBatchUiModel)?.Id;
            var batches = await ApiService.Instance.GetAsync<List<MeatBatchDto>>(
                $"{ApiEndpoints.MeatProcessing.BATCHES}?includeClosed=false");

            MeatBatches.Clear();
            ActiveProductionBatches.Clear();

            if (batches != null)
            {
                foreach (var b in batches)
                {
                    MeatBatches.Add(new MeatBatchUiModel
                    {
                        Id = b.Id,
                        BatchNumber = b.BatchNumber,
                        RecipeName = b.RecipeName,
                        RawMeatWeightKg = b.RawMeatWeightKg,
                        CurrentWeightKg = b.CurrentWeightKg,
                        ShrinkagePercentage = b.ShrinkagePercentage,
                        ChamberOrHookInfo = b.ChamberOrHookInfo,
                        Stage = b.Stage,
                        StartedAt = b.StartedAt,
                        Readings = b.Readings
                    });

                    ActiveProductionBatches.Add(new LookupItem(b.Id, $"{b.BatchNumber} — {b.RecipeName}"));
                }
            }

            if (selectedId.HasValue)
                MeatBatchesDataGrid.SelectedItem = MeatBatches.FirstOrDefault(x => x.Id == selectedId.Value);
            else if (MeatBatches.Count > 0)
                MeatBatchesDataGrid.SelectedIndex = 0;
            else
                SelectedBatchReadings.Clear();

            SetStatus(KEY_DATA_LOADED, Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusFormatted(KEY_DATA_LOAD_ERR, Brushes.Red, ex.Message);
        }
    }

    private async void OpenStartMeatWindow_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new StartMeatWindow(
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
            SetStatus(KEY_BATCH_CREATED, Brushes.Green);
        }
    }

    private async void OpenTransferToAgingWindow_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveProductionBatches.Count == 0)
        {
            SetStatus(KEY_INVALID_INPUT, Brushes.Red);
            return;
        }

        if (MeatAgingView.Chambers.Count == 0)
            await MeatAgingView.LoadAgingDataAsync();

        var preselectedBatchId = ActiveMeatComboBox.SelectedValue is Guid batchId && batchId != Guid.Empty
            ? batchId
            : (Guid?)null;

        var dialog = new TransferToMeatAgingWindow(
            ActiveProductionBatches,
            MeatAgingView.Chambers,
            preselectedBatchId)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
            await MeatAgingView.LoadAgingDataAsync();
            await MeatDiscardView.RefreshAgingLotsAsync();
            MeatProcessingTabControl.SelectedItem = MeatAgingTabItem;
            SetStatus(KEY_STAGE_CHANGED, Brushes.Green);
        }
    }

    private async void OpenCompleteMeatWindow_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveMeatComboBox.SelectedValue is not Guid batchId || batchId == Guid.Empty)
        {
            SetStatus(KEY_INVALID_INPUT, Brushes.Red);
            return;
        }

        var selected = MeatBatches.FirstOrDefault(b => b.Id == batchId);
        if (selected == null) return;

        if (MeatAgingView.Chambers.Count == 0)
            await MeatAgingView.LoadAgingDataAsync();

        decimal rawCost = 0m;
        RecipeDto? recipe = null;
        try
        {
            var costData = await ApiService.Instance.GetAsync<BatchCostDto>($"{ApiEndpoints.Finance.PRODUCTION_COSTING}/{selected.Id}");
            rawCost = costData?.TotalRawMaterialCost ?? 0m;

            if (selected.RecipeId != Guid.Empty)
                recipe = await ApiService.Instance.GetAsync<RecipeDto>($"{ApiEndpoints.Catalog.RECIPES}/{selected.RecipeId}");
        }
        catch { }

        var initialWeight = selected.CurrentWeightKg ?? selected.RawMeatWeightKg;
        var dialog = new CompleteMeatWindow(
            selected.Id,
            selected.BatchNumber,
            selected.RecipeName,
            initialWeight,
            rawCost,
            MeatAgingView.Chambers,
            recipe?.IsAgingRequired ?? false,
            recipe?.DefaultMinAgingDays,
            recipe?.DefaultShelfLifeDays,
            recipe?.DefaultOverheadPercentage)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
            await MeatDiscardView.RefreshAgingLotsAsync();

            if (dialog.WasSentToAging)
            {
                await MeatAgingView.LoadAgingDataAsync();
                MeatProcessingTabControl.SelectedItem = MeatAgingTabItem;
                SetStatus(KEY_STAGE_CHANGED, Brushes.Green);
            }
            else
            {
                SetStatus(KEY_COMPLETED, Brushes.Green);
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

    private void MeatBatchesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectedBatchReadings.Clear();
        if (MeatBatchesDataGrid.SelectedItem is not MeatBatchUiModel selected) return;

        ActiveMeatComboBox.SelectedValue = selected.Id;

        foreach (var r in selected.Readings)
        {
            var dateStr = r.RecordedAt.ToLocalTime().ToString(READING_DATE_FMT);
            var weightStr = r.CurrentWeightKg.HasValue ? $"{r.CurrentWeightKg.Value:0.##} kg" : string.Empty;
            var tempStr = r.Temperature.HasValue ? $"{r.Temperature.Value:0.#}°C" : string.Empty;
            var humStr = r.HumidityPercentage.HasValue ? $"{r.HumidityPercentage.Value:0.#}%" : string.Empty;
            var actionStr = r.TurnedOrSmoked ? READING_TURN_TAG : string.Empty;

            var parts = new[] { dateStr, weightStr, tempStr, humStr, actionStr, r.SensoryNotes }
                .Where(p => !string.IsNullOrWhiteSpace(p));

            SelectedBatchReadings.Add(new MeatReadingUiModel
            {
                Summary = string.Join(READING_SEP, parts)
            });
        }
    }

    private async void AddReading_Click(object sender, RoutedEventArgs e)
    {
        if (MeatBatchesDataGrid.SelectedItem is not MeatBatchUiModel selected)
        {
            SetStatus(KEY_INVALID_INPUT, Brushes.Red);
            return;
        }

        decimal? weight = null;
        if (!string.IsNullOrWhiteSpace(ReadingWeightTextBox.Text))
        {
            if (!TryParseDecimal(ReadingWeightTextBox.Text, out var parsedWeight) || parsedWeight <= 0)
            {
                SetStatus(KEY_INVALID_INPUT, Brushes.Red);
                return;
            }
            weight = parsedWeight;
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

        decimal? humidity = null;
        if (!string.IsNullOrWhiteSpace(ReadingHumidityTextBox.Text))
        {
            if (!TryParseDecimal(ReadingHumidityTextBox.Text, out var parsedHum) || parsedHum < 0 || parsedHum > 100)
            {
                SetStatus(KEY_INVALID_INPUT, Brushes.Red);
                return;
            }
            humidity = parsedHum;
        }

        var url = $"{ApiEndpoints.MeatProcessing.BATCHES}/{selected.Id}/{ApiEndpoints.MeatProcessing.READINGS}";
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new
        {
            CurrentWeightKg = weight,
            Temperature = temp,
            HumidityPercentage = humidity,
            TurnedOrSmoked = TurnedOrSmokedCheckBox.IsChecked == true,
            SensoryNotes = string.IsNullOrWhiteSpace(SensoryNotesTextBox.Text) ? null : SensoryNotesTextBox.Text.Trim()
        });

        if (isSuccess)
        {
            ReadingWeightTextBox.Clear();
            ReadingTempTextBox.Clear();
            ReadingHumidityTextBox.Clear();
            TurnedOrSmokedCheckBox.IsChecked = false;
            SensoryNotesTextBox.Clear();

            await LoadDataAsync();
            SetStatus(KEY_READING_ADDED, Brushes.Green);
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