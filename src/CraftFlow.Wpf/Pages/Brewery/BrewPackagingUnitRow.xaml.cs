using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Brewery;
using CraftFlow.SharedKernel.Dtos.Brewery.Aging;
using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Brewery;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Models.Brewery;
using CraftFlow.Wpf.Pages.Brewery.Windows;
using CraftFlow.Wpf.Pages.Windows;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Brewery;

public sealed class BrewPackagingUnitRow : INotifyPropertyChanged
{
    private const string DEFAULT_WEIGHT_TEXT = "0";
    private const string KEY_UNIT_ROW_LABEL_FMT = "BREW_UNIT_ROW_LABEL_FMT";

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

public partial class BreweryPage : Page
{
    private const string KEY_DATA_LOADED = "UI_MSG_DATA_LOADED_SUCCESS";
    private const string KEY_ERR_DATA_LOAD_FMT = "UI_ERR_DATA_LOAD_FMT";
    private const string KEY_ERR_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";
    private const string KEY_MSG_CREATED = "BREW_MSG_BATCH_CREATED";
    private const string KEY_MSG_COMPLETED = "BREW_MSG_COMPLETED";
    private const string KEY_MSG_READING_ADDED = "BREW_MSG_READING_ADDED";
    private const string KEY_MSG_MOVED_CONDITIONING = "BREW_MSG_MOVED_CONDITIONING";
    private const string KEY_DRY_HOP_TAG = "BREW_TAG_DRY_HOP";
    private const string VOLUME_UNIT = "L";
    private const string DATE_FORMAT = "dd.MM HH:mm";
    private const string READING_SEPARATOR = " | ";

    public ObservableCollection<LookupItem> RawMaterialWarehouses { get; } = [];
    public ObservableCollection<LookupItem> WorkshopWarehouses { get; } = [];
    public ObservableCollection<LookupItem> DestinationWarehouses { get; } = [];
    public ObservableCollection<LookupItem> Recipes { get; } = [];

    public ObservableCollection<BrewBatchUiModel> BrewBatches { get; } = [];
    public ObservableCollection<BrewReadingUiModel> SelectedBatchReadings { get; } = [];
    public ObservableCollection<LookupItem> ActiveProductionBatches { get; } = [];

    public BreweryPage()
    {
        InitializeComponent();

        ActiveBrewComboBox.ItemsSource = ActiveProductionBatches;
        BrewBatchesDataGrid.ItemsSource = BrewBatches;
        ReadingsHistoryListBox.ItemsSource = SelectedBatchReadings;

        BreweryAgingView.StatusTextBlock = StatusTextBlock;
        BreweryAgingView.OnDataChangedAsync = LoadDataAsync;

        BreweryDiscardView.StatusTextBlock = StatusTextBlock;
        BreweryDiscardView.ActiveBatches = ActiveProductionBatches;
        BreweryDiscardView.OnDataChangedAsync = LoadDataAsync;
        BreweryDiscardView.DiscardBatchAsync = (batchId, reason) =>
            ApiService.Instance.PostAndReadAsync(
                $"{ApiEndpoints.Brewery.BATCHES}/{batchId}/{ApiEndpoints.Brewery.DISCARD}",
                new { BrewBatchId = batchId, Reason = reason });
        BreweryDiscardView.LoadAgingLotsAsync = LoadBrewAgingLotsForDiscardAsync;
        BreweryDiscardView.DiscardAgingLotAsync = (lotId, reason) =>
            ApiService.Instance.PostAndReadAsync(
                ApiEndpoints.Brewery.DiscardAgingLot(lotId),
                new DiscardBrewAgingLotRequest(reason, null));
        BreweryDiscardView.DiscardAgingItemsAsync = (lotId, itemIds, reason) =>
            ApiService.Instance.PostAndReadAsync(
                ApiEndpoints.Brewery.DiscardAgingLotItems(lotId),
                new DiscardBrewAgingItemsRequest(itemIds, reason));

        Loaded += async (s, e) => await LoadDataAsync();
    }

    private static async Task<List<DiscardAgingLotUiModel>> LoadBrewAgingLotsForDiscardAsync()
    {
        var lots = await ApiService.Instance.GetAsync<List<BrewAgingLotDto>>(ApiEndpoints.Brewery.AGING_LOTS_ACTIVE) ?? [];

        return lots.Select(l => new DiscardAgingLotUiModel
        {
            LotId = l.Id,
            BatchNumber = l.BatchNumber,
            UnitsCount = l.UnitsCount,
            CurrentQuantity = l.CurrentQuantity,
            UnitLabel = VOLUME_UNIT,
            TargetReleaseDate = l.TargetReleaseDate,
            Items = l.Items
                .Where(i => i.State == BrewAgingItemState.IN_CHAMBER)
                .Select(i => new DiscardAgingItemUiModel
                {
                    ItemId = i.Id,
                    ItemNumber = i.ItemNumber,
                    CurrentQuantity = i.CurrentVolume,
                    UnitLabel = VOLUME_UNIT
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
                    if (w.TargetModule is null or AppModule.BREWERY)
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
                $"{ApiEndpoints.Catalog.RECIPES}?includeArchived=false&module={AppModule.BREWERY}&isSemiFinished=false");
            Recipes.Clear();
            recipes?.ForEach(r => Recipes.Add(new LookupItem(r.Id, r.Name)));

            var selectedId = (BrewBatchesDataGrid.SelectedItem as BrewBatchUiModel)?.Id;
            var batches = await ApiService.Instance.GetAsync<List<BrewBatchDto>>(
                $"{ApiEndpoints.Brewery.BATCHES}?includeCompleted=false");

            BrewBatches.Clear();
            ActiveProductionBatches.Clear();

            if (batches != null)
            {
                foreach (var b in batches)
                {
                    BrewBatches.Add(new BrewBatchUiModel
                    {
                        Id = b.Id,
                        BatchNumber = b.BatchNumber,
                        RecipeName = b.RecipeName,
                        PlannedVolumeLiters = b.PlannedVolumeLiters,
                        OriginalGravityPlato = b.OriginalGravityPlato,
                        CurrentGravityPlato = b.CurrentGravityPlato,
                        CalculatedAbv = b.CalculatedAbv,
                        CurrentPh = b.CurrentPh,
                        FermenterInfo = b.FermenterInfo,
                        Stage = b.Stage,
                        DaysElapsed = b.DaysElapsed,
                        Readings = b.Readings
                    });

                    ActiveProductionBatches.Add(new LookupItem(b.Id, $"{b.BatchNumber} — {b.RecipeName}"));
                }
            }

            if (selectedId.HasValue)
            {
                BrewBatchesDataGrid.SelectedItem = BrewBatches.FirstOrDefault(x => x.Id == selectedId.Value);
            }
            else if (BrewBatches.Count > 0)
            {
                BrewBatchesDataGrid.SelectedIndex = 0;
            }
            else
            {
                SelectedBatchReadings.Clear();
            }

            SetStatus(KEY_DATA_LOADED, Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusFormatted(KEY_ERR_DATA_LOAD_FMT, Brushes.Red, ex.Message);
        }
    }

    private async void OpenStartBrewWindow_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new StartBrewWindow(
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

    private async void OpenTransferToAgingWindow_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveProductionBatches.Count == 0)
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        if (BreweryAgingView.Chambers.Count == 0)
            await BreweryAgingView.LoadAgingDataAsync();

        var preselectedBatchId = ActiveBrewComboBox.SelectedValue is Guid batchId && batchId != Guid.Empty
            ? batchId
            : (Guid?)null;

        var dialog = new TransferToBrewAgingWindow(
            ActiveProductionBatches,
            BreweryAgingView.Chambers,
            preselectedBatchId)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
            await BreweryAgingView.LoadAgingDataAsync();
            await BreweryDiscardView.RefreshAgingLotsAsync();
            BreweryTabControl.SelectedItem = BrewAgingTabItem;
            SetStatus(KEY_MSG_MOVED_CONDITIONING, Brushes.Green);
        }
    }

    private async void OpenCompleteBrewWindow_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveBrewComboBox.SelectedValue is not Guid batchId || batchId == Guid.Empty)
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        var selected = BrewBatches.FirstOrDefault(b => b.Id == batchId);
        if (selected == null) return;

        if (BreweryAgingView.Chambers.Count == 0)
            await BreweryAgingView.LoadAgingDataAsync();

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

        var dialog = new CompleteBrewWindow(
            selected.Id,
            selected.BatchNumber,
            selected.RecipeName,
            selected.PlannedVolumeLiters,
            rawCost,
            BreweryAgingView.Chambers,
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
            await BreweryDiscardView.RefreshAgingLotsAsync();

            if (dialog.WasSentToAging)
            {
                await BreweryAgingView.LoadAgingDataAsync();
                BreweryTabControl.SelectedItem = BrewAgingTabItem;
                SetStatus(KEY_MSG_MOVED_CONDITIONING, Brushes.Green);
            }
            else
            {
                SetStatus(KEY_MSG_COMPLETED, Brushes.Green);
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

    private void BrewBatchesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectedBatchReadings.Clear();
        if (BrewBatchesDataGrid.SelectedItem is not BrewBatchUiModel selected)
            return;

        ActiveBrewComboBox.SelectedValue = selected.Id;

        var dryHopLabel = Get(KEY_DRY_HOP_TAG);
        foreach (var r in selected.Readings)
        {
            var dateStr = r.RecordedAt.ToLocalTime().ToString(DATE_FORMAT);
            var gravityStr = r.GravityPlato.HasValue ? $"{r.GravityPlato.Value:0.0}°P" : string.Empty;
            var phStr = r.Ph.HasValue ? $"pH {r.Ph.Value:0.00}" : string.Empty;
            var tempStr = r.Temperature.HasValue ? $"{r.Temperature.Value:0.#}°C" : string.Empty;
            var pressureStr = r.PressureBar.HasValue ? $"{r.PressureBar.Value:0.00} bar" : string.Empty;
            var hopStr = r.DryHoppedOrTransferred ? dryHopLabel : string.Empty;

            var parts = new[] { dateStr, gravityStr, phStr, tempStr, pressureStr, hopStr, r.SensoryNotes }
                .Where(p => !string.IsNullOrWhiteSpace(p));

            SelectedBatchReadings.Add(new BrewReadingUiModel
            {
                Summary = string.Join(READING_SEPARATOR, parts)
            });
        }
    }

    private async void AddReading_Click(object sender, RoutedEventArgs e)
    {
        if (BrewBatchesDataGrid.SelectedItem is not BrewBatchUiModel selected)
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        decimal? gravity = null;
        if (!string.IsNullOrWhiteSpace(ReadingGravityTextBox.Text))
        {
            if (!TryParseDecimal(ReadingGravityTextBox.Text, out var parsedGravity) || parsedGravity < 0)
            {
                SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
                return;
            }
            gravity = parsedGravity;
        }

        decimal? ph = null;
        if (!string.IsNullOrWhiteSpace(ReadingPhTextBox.Text))
        {
            if (!TryParseDecimal(ReadingPhTextBox.Text, out var parsedPh) || parsedPh <= 0 || parsedPh > 14)
            {
                SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
                return;
            }
            ph = parsedPh;
        }

        decimal? temp = null;
        if (!string.IsNullOrWhiteSpace(ReadingTempTextBox.Text))
        {
            if (!TryParseDecimal(ReadingTempTextBox.Text, out var parsedTemp))
            {
                SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
                return;
            }
            temp = parsedTemp;
        }

        decimal? pressure = null;
        if (!string.IsNullOrWhiteSpace(ReadingPressureTextBox.Text))
        {
            if (!TryParseDecimal(ReadingPressureTextBox.Text, out var parsedPressure) || parsedPressure < 0)
            {
                SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
                return;
            }
            pressure = parsedPressure;
        }

        var url = $"{ApiEndpoints.Brewery.BATCHES}/{selected.Id}/{ApiEndpoints.Brewery.READINGS}";
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new
        {
            BrewBatchId = selected.Id,
            GravityPlato = gravity,
            Ph = ph,
            Temperature = temp,
            PressureBar = pressure,
            DryHoppedOrTransferred = DryHopCheckBox.IsChecked == true,
            SensoryNotes = string.IsNullOrWhiteSpace(SensoryNotesTextBox.Text) ? null : SensoryNotesTextBox.Text.Trim()
        });

        if (isSuccess)
        {
            ReadingGravityTextBox.Clear();
            ReadingPhTextBox.Clear();
            ReadingTempTextBox.Clear();
            ReadingPressureTextBox.Clear();
            DryHopCheckBox.IsChecked = false;
            SensoryNotesTextBox.Clear();

            await LoadDataAsync();
            SetStatus(KEY_MSG_READING_ADDED, Brushes.Green);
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