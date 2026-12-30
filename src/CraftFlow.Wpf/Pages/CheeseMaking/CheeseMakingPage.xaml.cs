using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Pages.Windows;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.CheeseMaking;

public partial class CheeseMakingPage : Page
{
    private const string KEY_DATA_LOADED_SUCCESS = "UI_MSG_DATA_LOADED_SUCCESS";
    private const string KEY_ERR_DATA_LOAD_FMT = "UI_ERR_DATA_LOAD_FMT";
    private const string KEY_UOM_KG = "UOM_KG";
    private const string SEGMENT_ITEMS = "items";
    private const string SEGMENT_DISCARD = "discard";
    private const int TIMER_INTERVAL_SECONDS = 1;

    public ObservableCollection<LookupItem> DestinationWarehouses { get; } = [];
    public ObservableCollection<LookupItem> ActiveBatches => BrewhouseView.ActiveBatches;
    public ObservableCollection<ActiveBatchWpfModel> ActiveBatchesSummary => BrewhouseView.ActiveBatchesSummary;

    public ObservableCollection<BatchReadyForAgingDto> CompletedBatches { get; } = [];
    public ObservableCollection<LookupItem> AgingChambers { get; } = [];
    public ObservableCollection<LookupItem> ActiveAgingLots { get; } = [];
    public ObservableCollection<AgingLotSummaryDto> AgingLotsSummary { get; } = [];

    private readonly DispatcherTimer _uiTimer = new();

    public CheeseMakingPage() : this(null)
    {
    }

    public CheeseMakingPage(object? dummy = null)
    {
        InitializeComponent();

        BrewhouseView.StatusTextBlock = StatusTextBlock;
        AgingView.StatusTextBlock = StatusTextBlock;
        DiscardView.StatusTextBlock = StatusTextBlock;

        BrewhouseView.ParentPage = this;
        AgingView.ParentPage = this;

        AgingView.Warehouses = DestinationWarehouses;
        AgingView.CompletedBatches = CompletedBatches;
        AgingView.AgingChambers = AgingChambers;
        AgingView.ActiveAgingLots = ActiveAgingLots;
        AgingView.AgingLotsSummary = AgingLotsSummary;

        DiscardView.ActiveBatches = ActiveBatches;
        DiscardView.OnDataChangedAsync = LoadDataAsync;
        DiscardView.DiscardBatchAsync = (batchId, reason) =>
            ApiService.Instance.PostAndReadAsync(ApiEndpoints.CheeseMaking.BATCHES_DISCARD, new
            {
                BatchId = batchId,
                Reason = reason
            });
        DiscardView.LoadAgingLotsAsync = LoadCheeseAgingLotsForDiscardAsync;
        DiscardView.DiscardAgingLotAsync = (lotId, reason) =>
        {
            var lot = AgingLotsSummary.FirstOrDefault(l => (l.LotId != Guid.Empty ? l.LotId : l.Id) == lotId);
            return ApiService.Instance.PostAndReadAsync($"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{SEGMENT_DISCARD}", new
            {
                AgingLotId = lotId,
                Quantity = lot?.InitialQuantity ?? 0m,
                UnitsToRemove = lot?.UnitsCount ?? 0,
                Reason = reason
            });
        };
        DiscardView.DiscardAgingItemsAsync = (lotId, itemIds, reason) =>
            ApiService.Instance.PostAndReadAsync(ApiEndpoints.CheeseMaking.AGING_LOTS_DISCARD_ITEMS, new
            {
                AgingLotId = lotId,
                ItemIds = itemIds,
                Reason = reason
            });

        _uiTimer.Interval = TimeSpan.FromSeconds(TIMER_INTERVAL_SECONDS);
        _uiTimer.Tick += UiTimer_Tick;

        Loaded += CheeseMakingPage_Loaded;
        Unloaded += CheeseMakingPage_Unloaded;
    }

    private static async Task<List<DiscardAgingLotUiModel>> LoadCheeseAgingLotsForDiscardAsync()
    {
        var lots = await ApiService.Instance.GetAsync<List<AgingLotSummaryDto>>(ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE) ?? [];
        var unitKg = Get(KEY_UOM_KG);
        var result = new List<DiscardAgingLotUiModel>(lots.Count);

        foreach (var l in lots)
        {
            var resolvedLotId = l.LotId != Guid.Empty ? l.LotId : l.Id;
            var items = await ApiService.Instance.GetAsync<List<GetAgingLotItemDto>>(
                $"{ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE}/{resolvedLotId}/{SEGMENT_ITEMS}") ?? [];

            result.Add(new DiscardAgingLotUiModel
            {
                LotId = resolvedLotId,
                BatchNumber = l.BatchNumber,
                UnitsCount = l.UnitsCount,
                CurrentQuantity = l.InitialQuantity,
                UnitLabel = unitKg,
                TargetReleaseDate = DateTime.UtcNow.AddDays(l.TargetDays - l.DaysInChamber),
                Items = items
                    .Where(i => string.IsNullOrEmpty(i.DiscardReason) && i.CurrentWeight > 0)
                    .Select(i => new DiscardAgingItemUiModel
                    {
                        ItemId = i.Id,
                        ItemNumber = i.ItemNumber,
                        CurrentQuantity = i.CurrentWeight,
                        UnitLabel = unitKg
                    }).ToList()
            });
        }

        return result;
    }

    private void StartCheeseBatch_Click(object sender, RoutedEventArgs e)
    => BrewhouseView.OpenStartBatchWindow_Click(sender, e);

    private async void CheeseMakingPage_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        _uiTimer.Start();
        await LoadDataAsync();
    }

    private void CheeseMakingPage_Unloaded(object sender, System.Windows.RoutedEventArgs e)
    {
        _uiTimer.Stop();
    }

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        foreach (var batch in ActiveBatchesSummary)
        {
            batch.CurrentElapsed = batch.CurrentElapsed.Add(TimeSpan.FromSeconds(TIMER_INTERVAL_SECONDS));
        }
    }

    public async Task LoadDataExternalAsync()
    {
        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            await BrewhouseView.LoadDataAsync();

            var warehouses = await ApiService.Instance.GetAsync<List<WarehouseDto>>(ApiEndpoints.Inventory.WAREHOUSES) ?? [];
            DestinationWarehouses.Clear();
            foreach (var w in warehouses.Where(w => w.Type != WarehouseType.PRODUCTION_WORKSHOP))
            {
                DestinationWarehouses.Add(new LookupItem(w.Id, w.Name));
            }
            if (DestinationWarehouses.Count == 0)
            {
                warehouses.ForEach(w => DestinationWarehouses.Add(new LookupItem(w.Id, w.Name)));
            }

            var readyBatches = await ApiService.Instance.GetAsync<List<BatchReadyForAgingDto>>(ApiEndpoints.CheeseMaking.BATCHES_READY_AGING);
            CompletedBatches.Clear();
            readyBatches?.ForEach(CompletedBatches.Add);

            var chambers = await ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.CheeseMaking.AGING_CHAMBERS);
            AgingChambers.Clear();
            chambers?.ForEach(c => AgingChambers.Add(new LookupItem(c.Id, c.Name)));

            ActiveAgingLots.Clear();
            AgingLotsSummary.Clear();

            try
            {
                var activeSummary = await ApiService.Instance.GetAsync<List<AgingLotSummaryDto>>(ApiEndpoints.CheeseMaking.AGING_LOTS_ACTIVE);
                if (activeSummary != null && activeSummary.Count > 0)
                {
                    foreach (var lot in activeSummary)
                    {
                        AgingLotsSummary.Add(lot);
                        ActiveAgingLots.Add(new LookupItem(lot.LotId, lot.BatchNumber));
                    }
                }
            }
            catch { }

            await DiscardView.RefreshAgingLotsAsync();

            SetStatus(KEY_DATA_LOADED_SUCCESS, Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusFormatted(KEY_ERR_DATA_LOAD_FMT, Brushes.Red, ex.Message);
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
        var format = Get(resourceKey);
        StatusTextBlock.Text = string.Format(format, args);
    }
}