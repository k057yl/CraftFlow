using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.MRP;
using CraftFlow.SharedKernel.Dtos.Production;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace CraftFlow.Wpf.Pages.Mrp;

public sealed record MrpPurchaseItemRequestDto(
    Guid RawMaterialId,
    decimal Quantity
);

public sealed record CreateProcurementFromMrpCommand(
    Guid SupplierId,
    Guid WarehouseId,
    List<MrpPurchaseItemRequestDto> Items
);

public partial class MrpPage : Page
{
    private const string DRAFT_PLAN_ENDPOINT = "api/production/batches/plan";
    private const string BATCH_START_ENDPOINT_FMT = $"{ProductionConstants.BATCHES_START_DRAFT}/{{0}}/start";
    private const string BATCH_DELETE_ENDPOINT_FMT = $"{ProductionConstants.BATCHES_DELETE_DRAFT}/{{0}}";
    private const string ACTIVE_RECIPES_QUERY = $"{CatalogConstants.RECIPES}?includeArchived=false";

    private const string RES_SUCCESS_BRUSH = "SuccessBrush";
    private const string RES_WARNING_BRUSH = "WarningBrush";
    private const string RES_DANGER_BRUSH = "DangerBrush";

    private const string TIME_FORMAT = "HH:mm";
    private const string DEFAULT_TIME_TEXT = "12:00";
    private const int DEFAULT_HORIZON_DAYS = 14;
    private const int DEFAULT_SCHEDULE_HOURS_OFFSET = 1;
    private const int DEFAULT_SCHEDULE_HOUR = 12;

    public ObservableCollection<BatchMrpGroupDto> BatchGroups { get; } = [];
    public ObservableCollection<SummaryRequirementDto> SummaryRequirements { get; } = [];
    public ObservableCollection<LookupItem> Suppliers { get; } = [];
    public ObservableCollection<LookupItem> Warehouses { get; } = [];
    public ObservableCollection<LookupItem> Recipes { get; } = [];
    public ObservableCollection<ActiveBatchWpfModel> PlannedBatchesSummary { get; } = [];

    private readonly DispatcherTimer _uiTimer = new();
    private readonly HashSet<Guid> _mrpSelectedBatchIds = [];
    private bool _isInitialLoading = true;

    public MrpPage()
    {
        InitializeComponent();

        MrpTreeViewer.ItemsSource = BatchGroups;
        MrpSummaryDataGrid.ItemsSource = SummaryRequirements;

        SupplierComboBox.ItemsSource = Suppliers;
        WarehouseComboBox.ItemsSource = Warehouses;

        PlanBatchRecipeComboBox.ItemsSource = Recipes;
        PlanRawWarehouseComboBox.ItemsSource = Warehouses;
        PlanDestWarehouseComboBox.ItemsSource = Warehouses;

        _uiTimer.Interval = TimeSpan.FromSeconds(1);
        _uiTimer.Tick += UiTimer_Tick;

        Loaded += MrpPage_Loaded;
        Unloaded += MrpPage_Unloaded;
    }

    private static Brush GetThemeBrush(string key, Brush fallback)
    {
        return Application.Current.TryFindResource(key) as Brush ?? fallback;
    }

    private async void MrpPage_Loaded(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.PROCUREMENT_VIEW) &&
            !PermissionService.Instance.HasPermission(AppPermission.PRODUCTION_VIEW))
        {
            SetStatus("MRP_ERR_ACCESS_DENIED", GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            return;
        }

        FilterFromDatePicker.SelectedDate = DateTime.Today.AddDays(-1);
        FilterToDatePicker.SelectedDate = DateTime.Today.AddDays(DEFAULT_HORIZON_DAYS);

        CollectionViewSource.GetDefaultView(PlannedBatchesSummary).Filter = FilterPlannedBatch;

        _uiTimer.Start();
        await LoadLookupsAsync();
        await LoadPlannedBatchesAsync();
        _isInitialLoading = false;
    }

    private bool FilterPlannedBatch(object item)
    {
        if (item is not ActiveBatchWpfModel batch) return true;

        if (_mrpSelectedBatchIds.Contains(batch.Id))
            return false;

        var batchDateLocal = (batch.ScheduledAt ?? batch.StartedAt ?? DateTime.UtcNow).ToLocalTime().Date;

        if (FilterFromDatePicker.SelectedDate.HasValue && batchDateLocal < FilterFromDatePicker.SelectedDate.Value.Date)
            return false;

        if (FilterToDatePicker.SelectedDate.HasValue && batchDateLocal > FilterToDatePicker.SelectedDate.Value.Date)
            return false;

        return true;
    }

    private void MrpPage_Unloaded(object sender, RoutedEventArgs e)
    {
        _uiTimer.Stop();
    }

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        foreach (var planned in PlannedBatchesSummary)
        {
            planned.NotifyCountdownChanged();
        }
    }

    private async Task LoadLookupsAsync()
    {
        try
        {
            if (PermissionService.Instance.HasPermission(AppPermission.SUPPLIERS_MANAGE) ||
                PermissionService.Instance.HasPermission(AppPermission.PROCUREMENT_VIEW))
            {
                var suppliers = await ApiService.Instance.GetAsync<List<LookupDto>>(ProcurementConstants.SUPPLIERS);
                Suppliers.Clear();
                suppliers?.ForEach(s => Suppliers.Add(new LookupItem(s.Id, s.Name)));
            }

            var warehouses = await ApiService.Instance.GetAsync<List<LookupDto>>(InventoryConstants.WAREHOUSES);
            Warehouses.Clear();
            warehouses?.ForEach(w => Warehouses.Add(new LookupItem(w.Id, w.Name)));

            var recipes = await ApiService.Instance.GetAsync<List<LookupDto>>(ACTIVE_RECIPES_QUERY);
            Recipes.Clear();
            recipes?.ForEach(r => Recipes.Add(new LookupItem(r.Id, r.Name)));

            if (SupplierComboBox.SelectedIndex < 0 && Suppliers.Count > 0) SupplierComboBox.SelectedIndex = 0;
            if (WarehouseComboBox.SelectedIndex < 0 && Warehouses.Count > 0) WarehouseComboBox.SelectedIndex = 0;
            if (PlanBatchRecipeComboBox.SelectedIndex < 0 && Recipes.Count > 0) PlanBatchRecipeComboBox.SelectedIndex = 0;
            if (PlanRawWarehouseComboBox.SelectedIndex < 0 && Warehouses.Count > 0) PlanRawWarehouseComboBox.SelectedIndex = 0;
            if (PlanDestWarehouseComboBox.SelectedIndex < 0 && Warehouses.Count > 0) PlanDestWarehouseComboBox.SelectedIndex = Warehouses.Count > 1 ? 1 : 0;

            GenerateDefaultPlanBatchName();
        }
        catch
        {
        }
    }

    private void GenerateDefaultPlanBatchName()
    {
        var shortCode = Guid.NewGuid().ToString()[..8].ToUpperInvariant();
        PlanBatchNameTextBox.Text = string.Concat(DomainConstants.Numbering.BATCH_PREFIX, shortCode);

        var defaultScheduled = DateTime.Now.AddHours(DEFAULT_SCHEDULE_HOURS_OFFSET);
        PlanScheduledDatePicker.SelectedDate = defaultScheduled.Date;
        PlanScheduledTimeTextBox.Text = defaultScheduled.ToString(TIME_FORMAT);
    }

    private async Task LoadPlannedBatchesAsync()
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.PRODUCTION_VIEW)) return;

        try
        {
            var summaryList = await ApiService.Instance.GetAsync<List<ActiveBatchSummaryDto>>(ProductionConstants.BATCHES_ACTIVE_SUMMARY);

            PlannedBatchesSummary.Clear();

            if (summaryList != null)
            {
                var draftIntStr = ((int)BatchState.DRAFT).ToString();

                foreach (var b in summaryList)
                {
                    var isDraft = string.Equals(b.State, BatchState.DRAFT.ToString(), StringComparison.OrdinalIgnoreCase) ||
                                  b.State == draftIntStr;

                    if (isDraft)
                    {
                        PlannedBatchesSummary.Add(new ActiveBatchWpfModel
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
                            IsDraft = true
                        });
                    }
                }
            }

            _mrpSelectedBatchIds.IntersectWith(PlannedBatchesSummary.Select(x => x.Id));
            CollectionViewSource.GetDefaultView(PlannedBatchesSummary).Refresh();

            await CalculateMrpOnFlyAsync();
        }
        catch
        {
        }
    }

    private async Task CalculateMrpOnFlyAsync()
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.PROCUREMENT_VIEW)) return;

        try
        {
            var selectedIds = _mrpSelectedBatchIds.ToList();
            var result = await ApiService.Instance.GetMrpRequirementsAsync(selectedIds);

            Dispatcher.Invoke(() =>
            {
                BatchGroups.Clear();
                SummaryRequirements.Clear();

                if (result.IsSuccess && result.Value != null)
                {
                    if (result.Value.Batches != null)
                    {
                        foreach (var b in result.Value.Batches)
                        {
                            BatchGroups.Add(b);
                        }
                    }

                    if (result.Value.SummaryRequirements != null)
                    {
                        foreach (var s in result.Value.SummaryRequirements)
                        {
                            SummaryRequirements.Add(s);
                        }
                    }

                    SetStatus("MRP_MSG_DATA_LOADED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
                }
                else
                {
                    SetStatus(result.Error.Code, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
                }
            });
        }
        catch (Exception ex)
        {
            SetStatusRaw(ex.Message, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
        }
    }

    private void ApplyFilter_Click(object sender, RoutedEventArgs e)
    {
        if (!_isInitialLoading && IsLoaded)
        {
            CollectionViewSource.GetDefaultView(PlannedBatchesSummary).Refresh();
        }
    }

    private async void MoveToMrp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Guid batchId)
        {
            _mrpSelectedBatchIds.Add(batchId);
            CollectionViewSource.GetDefaultView(PlannedBatchesSummary).Refresh();
            await CalculateMrpOnFlyAsync();
        }
    }

    private async void MoveAllToMrp_Click(object sender, RoutedEventArgs e)
    {
        var visibleIds = CollectionViewSource.GetDefaultView(PlannedBatchesSummary)
            .Cast<ActiveBatchWpfModel>()
            .Select(b => b.Id)
            .ToList();

        if (visibleIds.Count == 0) return;

        foreach (var id in visibleIds)
        {
            _mrpSelectedBatchIds.Add(id);
        }

        CollectionViewSource.GetDefaultView(PlannedBatchesSummary).Refresh();
        await CalculateMrpOnFlyAsync();
    }

    private async void RemoveFromMrp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Guid batchId)
        {
            _mrpSelectedBatchIds.Remove(batchId);
            CollectionViewSource.GetDefaultView(PlannedBatchesSummary).Refresh();
            await CalculateMrpOnFlyAsync();
        }
    }

    private async void CreatePurchaseOrder_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.PROCUREMENT_RECEIVE))
        {
            SetStatus("MRP_ERR_ACCESS_DENIED_PURCHASE", GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            return;
        }

        if (SupplierComboBox.SelectedValue is not Guid supplierId || supplierId == Guid.Empty ||
            WarehouseComboBox.SelectedValue is not Guid warehouseId || warehouseId == Guid.Empty)
        {
            SetStatus("MRP_ERR_INVALID_INPUT_FIELDS", GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            return;
        }

        var shortageItems = SummaryRequirements
            .Where(r => r.ShortageQuantity > 0)
            .Select(r => new MrpPurchaseItemRequestDto(r.RawMaterialId, r.ShortageQuantity))
            .ToList();

        if (shortageItems.Count == 0)
        {
            SetStatus("MRP_MSG_NO_SHORTAGE", GetThemeBrush(RES_WARNING_BRUSH, Brushes.Orange));
            return;
        }

        var command = new CreateProcurementFromMrpCommand(supplierId, warehouseId, shortageItems);

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(MrpConstants.MRP_CREATE_PURCHARE_ORDER, command);

        if (isSuccess)
        {
            var successTemplate = LocalizationService.Get("MRP_ORDER_CREATED_WITH_ID");
            SetStatusRaw(string.Format(successTemplate, contentOrError), GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
            await CalculateMrpOnFlyAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
        }
    }

    private async void PlanBatch_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.PRODUCTION_EXECUTE))
        {
            SetStatus("MRP_ERR_ACCESS_DENIED_PLAN", GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            return;
        }

        if (PlanBatchRecipeComboBox.SelectedValue is not Guid recipeId ||
            PlanRawWarehouseComboBox.SelectedValue is not Guid rawWarehouseId ||
            PlanDestWarehouseComboBox.SelectedValue is not Guid destWarehouseId ||
            !TryParseDecimal(PlanBatchQuantityTextBox.Text, out var plannedQuantity) || plannedQuantity <= 0)
        {
            SetStatus("MRP_ERR_INVALID_INPUT_FIELDS", GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            return;
        }

        var selectedDate = PlanScheduledDatePicker.SelectedDate ?? DateTime.Today;
        if (!TimeSpan.TryParse(PlanScheduledTimeTextBox.Text.Trim(), out var selectedTime))
        {
            selectedTime = TimeSpan.FromHours(DEFAULT_SCHEDULE_HOUR);
        }

        var scheduledAtUtc = DateTime.SpecifyKind(selectedDate.Add(selectedTime), DateTimeKind.Local).ToUniversalTime();
        var customName = PlanBatchNameTextBox.Text?.Trim();

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ProductionConstants.BATCHES_PLAN, new
        {
            RecipeId = recipeId,
            WarehouseId = rawWarehouseId,
            DestinationWarehouseId = destWarehouseId,
            PlannedOutputQuantity = plannedQuantity,
            Name = string.IsNullOrWhiteSpace(customName) ? null : customName,
            ScheduledAt = scheduledAtUtc
        });

        if (isSuccess)
        {
            SetStatus("MRP_BATCH_PLANNED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
            GenerateDefaultPlanBatchName();
            await LoadPlannedBatchesAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
        }
    }

    private async void StartDraftBatch_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.PRODUCTION_EXECUTE)) return;

        if (sender is Button btn && btn.Tag is Guid batchId)
        {
            var url = string.Format(CultureInfo.InvariantCulture, BATCH_START_ENDPOINT_FMT, batchId);
            var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(url, new { });

            if (isSuccess)
            {
                _mrpSelectedBatchIds.Remove(batchId);
                SetStatus("MRP_BATCH_STARTED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
                await LoadPlannedBatchesAsync();
            }
            else
            {
                SetStatusRaw(contentOrError, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            }
        }
    }

    private async void DeleteDraftBatch_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.PRODUCTION_EXECUTE)) return;

        if (sender is Button btn && btn.Tag is Guid batchId)
        {
            var url = string.Format(CultureInfo.InvariantCulture, BATCH_DELETE_ENDPOINT_FMT, batchId);
            var (isSuccess, contentOrError) = await ApiService.Instance.DeleteAndReadAsync(url);

            if (isSuccess)
            {
                _mrpSelectedBatchIds.Remove(batchId);
                SetStatus("MRP_DRAFT_DELETED_SUCCESS", GetThemeBrush(RES_WARNING_BRUSH, Brushes.Orange));
                await LoadPlannedBatchesAsync();
            }
            else
            {
                SetStatusRaw(contentOrError, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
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
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = LocalizationService.Get(resourceKey);
    }

    private void SetStatusRaw(string rawText, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = rawText;
    }
}