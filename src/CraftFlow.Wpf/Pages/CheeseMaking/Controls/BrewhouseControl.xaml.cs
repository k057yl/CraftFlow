using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Production;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Pages.CheeseMaking.Controls.Windows;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.CheeseMaking.Controls;

public partial class BrewhouseControl : UserControl
{
    public ObservableCollection<LookupItem> ActiveBatches { get; } = [];
    public ObservableCollection<ActiveBatchWpfModel> ActiveBatchesSummary { get; } = [];

    private readonly DispatcherTimer _uiTimer = new();

    public AppModule TargetModule { get; set; } = AppModule.CHEESE_MAKING;
    public TextBlock? StatusTextBlock { get; set; }
    public CheeseMakingPage? ParentPage { get; set; }

    public BrewhouseControl()
    {
        InitializeComponent();

        ActiveBatchComboBox.ItemsSource = ActiveBatches;
        ActiveBatchesDataGrid.ItemsSource = ActiveBatchesSummary;

        _uiTimer.Interval = TimeSpan.FromSeconds(1);
        _uiTimer.Tick += UiTimer_Tick;

        Loaded += BrewhouseControl_Loaded;
        Unloaded += BrewhouseControl_Unloaded;
    }

    private void BrewhouseControl_Loaded(object sender, RoutedEventArgs e)
    {
        _uiTimer.Start();
    }

    private void BrewhouseControl_Unloaded(object sender, RoutedEventArgs e)
    {
        _uiTimer.Stop();
    }

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        foreach (var batch in ActiveBatchesSummary)
        {
            batch.CurrentElapsed = batch.CurrentElapsed.Add(TimeSpan.FromSeconds(1));
        }
    }

    public async Task LoadDataAsync()
    {
        try
        {
            var summaryList = await ApiService.Instance.GetAsync<List<ActiveBatchSummaryDto>>(ProductionConstants.BATCHES_ACTIVE_SUMMARY);

            ActiveBatchesSummary.Clear();
            ActiveBatches.Clear();

            if (summaryList != null)
            {
                var now = DateTime.UtcNow;

                foreach (var b in summaryList)
                {
                    var isDraft = string.Equals(b.State, BatchState.DRAFT.ToString(), StringComparison.OrdinalIgnoreCase)
                               || string.Equals(b.State, "Draft", StringComparison.OrdinalIgnoreCase)
                               || string.Equals(b.State, "1", StringComparison.OrdinalIgnoreCase);

                    if (!isDraft)
                    {
                        var model = new ActiveBatchWpfModel
                        {
                            Id = b.Id,
                            BatchName = b.BatchName,
                            RecipeName = b.RecipeName,
                            StartedAt = b.StartedAt,
                            ScheduledAt = b.ScheduledAt,
                            TargetDurationMinutes = b.TargetDurationMinutes,
                            ElapsedMinutes = b.ElapsedMinutes,
                            IsOverdue = b.IsOverdue,
                            Status = b.State,
                            PlannedOutputQuantity = b.PlannedOutputQuantity,
                            IsDraft = false,
                            CurrentElapsed = b.StartedAt.HasValue ? (now - b.StartedAt.Value) : TimeSpan.Zero
                        };

                        ActiveBatchesSummary.Add(model);
                        ActiveBatches.Add(new LookupItem(b.Id, b.BatchName));
                    }
                }
            }

            if (ActiveBatches.Count > 0 && ActiveBatchComboBox.SelectedIndex < 0)
            {
                ActiveBatchComboBox.SelectedIndex = 0;
            }

            SetStatus("UI_MSG_DATA_LOADED_SUCCESS", Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusFormatted("CHEESE_BREWHOUSE_ERR_API_ACTIVE_BATCHES_FMT", Brushes.Red, ex.Message);
        }
    }

    private async void OpenStartBatchWindow_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new StartBatchWindow(TargetModule)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            SetStatus("CHEESE_BREWHOUSE_MSG_BATCH_STARTED_SUCCESS", Brushes.Green);
            await LoadDataAsync();
            if (ParentPage != null) await ParentPage.LoadDataExternalAsync();
        }
    }

    private void ActiveBatchesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ActiveBatchesDataGrid.SelectedItem is ActiveBatchWpfModel selectedBatch)
        {
            ActiveBatchComboBox.SelectedValue = selectedBatch.Id;
        }
    }

    private async void CompleteBatch_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveBatchComboBox.SelectedValue is not Guid batchId || batchId == Guid.Empty)
        {
            SetStatus("UI_ERR_INVALID_INPUT_FIELDS", Brushes.Red);
            return;
        }

        var selectedSummary = ActiveBatchesSummary.FirstOrDefault(b => b.Id == batchId);
        var batchName = selectedSummary?.BatchName ?? (ActiveBatchComboBox.SelectedItem as LookupItem)?.Name ?? string.Empty;
        var recipeName = selectedSummary?.RecipeName ?? string.Empty;
        var plannedQty = selectedSummary?.PlannedOutputQuantity ?? 0m;

        decimal rawCost = 0m;
        decimal? overheadPct = null;

        try
        {
            var costData = await ApiService.Instance.GetAsync<BatchCostDto>($"{ProductionConstants.PRODUCTION_COSTING}/{batchId}");
            if (costData != null)
            {
                rawCost = costData.TotalRawMaterialCost;
                overheadPct = costData.OverheadPercentage;
                if (costData.ActualOutputQuantity > 0)
                {
                    plannedQty = costData.ActualOutputQuantity;
                }
            }
        }
        catch { }

        var dialog = new CompleteBatchWindow(batchName, recipeName, plannedQty, rawCost, overheadPct)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() != true) return;

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ProductionConstants.BATCHES_COMPLETE, new
        {
            BatchId = batchId,
            ActualOutputQuantity = dialog.TotalWeight,
            UnitsCount = dialog.UnitsCount,
            BatchNumber = string.IsNullOrWhiteSpace(dialog.CustomBatchNumber) ? null : dialog.CustomBatchNumber,
            OverheadPercentage = dialog.OverheadPercentage,
            RequiresAging = false,
            AgingChamberId = (Guid?)null,
            MinAgingDays = (int?)null,
            StorageLocationId = (Guid?)null,
            HeadWeights = dialog.HeadWeights,
            ExpirationDate = dialog.ExpirationDate
        });

        if (isSuccess)
        {
            SetStatus("CHEESE_BREWHOUSE_MSG_BATCH_COMPLETED_SUCCESS", Brushes.Green);

            await LoadDataAsync();

            if (ParentPage != null)
            {
                await ParentPage.LoadDataExternalAsync();

                var isReadyForAging = ParentPage.CompletedBatches.Any(b => b.Id == batchId);
                if (isReadyForAging)
                {
                    ParentPage.CheeseMakingTabControl.SelectedIndex = 1;
                    ParentPage.AgingView.CompletedBatchesComboBox.SelectedValue = batchId;
                }
            }
        }
        else
        {
            SetStatusRaw(contentOrError, Brushes.Red);
        }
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