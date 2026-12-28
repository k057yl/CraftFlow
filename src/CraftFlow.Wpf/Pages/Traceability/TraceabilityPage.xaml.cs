using CraftFlow.SharedKernel.Constants;
using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Traceability;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Traceability;
using CraftFlow.Wpf.Constants;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Traceability;

public enum TraceLinkType
{
    None,
    Customer,
    Supplier
}

public enum TraceNodeKind
{
    RawMaterial,
    Batch,
    Aging,
    Product,
    Customer,
    Discard
}

public sealed class TraceTreeNode
{
    private const string RES_SELECTION_OVERLAY = "SelectionOverlayBrush";
    private const string RES_BADGE_INFO_BG = "BadgeInfoBackgroundBrush";
    private const string RES_BADGE_INFO_BORDER = "BadgeInfoBorderBrush";
    private const string RES_BADGE_INFO_FG = "BadgeInfoForegroundBrush";
    private const string RES_BADGE_OCCUPIED_BG = "BadgeOccupiedBackgroundBrush";
    private const string RES_BADGE_OCCUPIED_BORDER = "BadgeOccupiedBorderBrush";
    private const string RES_BADGE_OCCUPIED_FG = "BadgeOccupiedForegroundBrush";
    private const string RES_BADGE_SUCCESS_BG = "BadgeSuccessBackgroundBrush";
    private const string RES_BADGE_SUCCESS_BORDER = "BadgeSuccessBorderBrush";
    private const string RES_BADGE_SUCCESS_FG = "BadgeSuccessForegroundBrush";
    private const string RES_BADGE_WARNING_BG = "BadgeWarningBackgroundBrush";
    private const string RES_BADGE_WARNING_BORDER = "BadgeWarningBorderBrush";
    private const string RES_BADGE_WARNING_FG = "BadgeWarningForegroundBrush";
    private const string RES_BADGE_DANGER_BG = "BadgeDangerBackgroundBrush";
    private const string RES_BADGE_DANGER_BORDER = "BadgeDangerBorderBrush";
    private const string RES_BADGE_DANGER_FG = "BadgeDangerForegroundBrush";
    private const string RES_BADGE_NEUTRAL_BG = "BadgeNeutralBackgroundBrush";
    private const string RES_BADGE_NEUTRAL_BORDER = "BadgeNeutralBorderBrush";
    private const string RES_BADGE_NEUTRAL_FG = "BadgeNeutralForegroundBrush";

    public TraceNodeKind Kind { get; set; } = TraceNodeKind.RawMaterial;
    public string Icon { get; set; } = string.Empty;
    public string StageBadge { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string PrefixDetails { get; set; } = string.Empty;
    public string LinkText { get; set; } = string.Empty;
    public string SuffixDetails { get; set; } = string.Empty;
    public bool IsHighlighted { get; set; }

    public TraceLinkType LinkType { get; set; } = TraceLinkType.None;
    public Guid TargetId { get; set; }

    public bool HasLink => LinkType != TraceLinkType.None && !string.IsNullOrEmpty(LinkText);

    public Brush HighlightBackground => IsHighlighted
        ? (Brush)Application.Current.FindResource(RES_SELECTION_OVERLAY)
        : Brushes.Transparent;

    public Brush BadgeBackground => Kind switch
    {
        TraceNodeKind.Batch => (Brush)Application.Current.FindResource(RES_BADGE_INFO_BG),
        TraceNodeKind.Aging => (Brush)Application.Current.FindResource(RES_BADGE_OCCUPIED_BG),
        TraceNodeKind.Product => (Brush)Application.Current.FindResource(RES_BADGE_SUCCESS_BG),
        TraceNodeKind.Customer => (Brush)Application.Current.FindResource(RES_BADGE_WARNING_BG),
        TraceNodeKind.Discard => (Brush)Application.Current.FindResource(RES_BADGE_DANGER_BG),
        _ => (Brush)Application.Current.FindResource(RES_BADGE_NEUTRAL_BG)
    };

    public Brush BadgeBorder => Kind switch
    {
        TraceNodeKind.Batch => (Brush)Application.Current.FindResource(RES_BADGE_INFO_BORDER),
        TraceNodeKind.Aging => (Brush)Application.Current.FindResource(RES_BADGE_OCCUPIED_BORDER),
        TraceNodeKind.Product => (Brush)Application.Current.FindResource(RES_BADGE_SUCCESS_BORDER),
        TraceNodeKind.Customer => (Brush)Application.Current.FindResource(RES_BADGE_WARNING_BORDER),
        TraceNodeKind.Discard => (Brush)Application.Current.FindResource(RES_BADGE_DANGER_BORDER),
        _ => (Brush)Application.Current.FindResource(RES_BADGE_NEUTRAL_BORDER)
    };

    public Brush BadgeForeground => Kind switch
    {
        TraceNodeKind.Batch => (Brush)Application.Current.FindResource(RES_BADGE_INFO_FG),
        TraceNodeKind.Aging => (Brush)Application.Current.FindResource(RES_BADGE_OCCUPIED_FG),
        TraceNodeKind.Product => (Brush)Application.Current.FindResource(RES_BADGE_SUCCESS_FG),
        TraceNodeKind.Customer => (Brush)Application.Current.FindResource(RES_BADGE_WARNING_FG),
        TraceNodeKind.Discard => (Brush)Application.Current.FindResource(RES_BADGE_DANGER_FG),
        _ => (Brush)Application.Current.FindResource(RES_BADGE_NEUTRAL_FG)
    };

    public ObservableCollection<TraceTreeNode> Children { get; } = [];
}

public sealed class BatchHistoryRowVm
{
    public Guid BatchId { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public string ModuleDisplay { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public bool IsDiscarded { get; init; }
    public string OutcomeDisplay { get; init; } = string.Empty;
    public string OutputDisplay { get; init; } = string.Empty;
    public string DiscardReasonDisplay { get; init; } = string.Empty;
    public string ResponsibleUserDisplay { get; init; } = string.Empty;
    public string FinishedAtDisplay { get; init; } = string.Empty;
    public Guid? OutputStockLotId { get; init; }

    public Visibility CanTraceVisibility => OutputStockLotId.HasValue && OutputStockLotId.Value != Guid.Empty
        ? Visibility.Visible
        : Visibility.Collapsed;
}

public sealed record BatchHistoryNavigationPreset(
    ProductionBatchOutcome? Outcome = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null
);

public partial class TraceabilityPage : Page
{
    private const int DEFAULT_JOURNAL_LOOKBACK_DAYS = 30;
    private const string QUERY_DATE_FORMAT = "yyyy-MM-dd";
    private const string DISPLAY_DATETIME_FORMAT = "dd.MM.yyyy HH:mm";
    private const string DISPLAY_SHORT_DATETIME_FORMAT = "dd.MM HH:mm";
    private const string DISPLAY_DATE_FORMAT = "dd.MM.yyyy";
    private const string EMPTY_DASH = "—";
    private const string PROP_DISPLAY = "Display";
    private const string PROP_VALUE = "Value";
    private const string PART_EDITABLE_TEXTBOX = "PART_EditableTextBox";
    private const string DOC_FONT_FAMILY = "Segoe UI";
    private const string SEPARATOR_PIPE = " | ";
    private const string COLON_SPACE = ": ";
    private const string HASH_PREFIX = "#";

    private const string RES_WARNING_BRUSH = "WarningBrush";
    private const string RES_SUCCESS_BRUSH = "SuccessBrush";
    private const string RES_ACCENT_BRUSH = "AccentBrush";

    private const string LOC_BADGE_DIR_FORWARD = "TRACE_BADGE_DIR_FORWARD";
    private const string LOC_BADGE_DIR_BACKWARD = "TRACE_BADGE_DIR_BACKWARD";
    private const string LOC_BADGE_RAW = "TRACE_BADGE_RAW";
    private const string LOC_BADGE_BATCH = "TRACE_BADGE_BATCH";
    private const string LOC_BADGE_AGING = "TRACE_BADGE_AGING";
    private const string LOC_BADGE_PRODUCT = "TRACE_BADGE_PRODUCT";
    private const string LOC_BADGE_CUSTOMER = "TRACE_BADGE_CUSTOMER";
    private const string LOC_BADGE_DISCARD = "TRACE_BADGE_DISCARD";
    private const string LOC_BADGE_CO_INGREDIENT = "TRACE_BADGE_CO_INGREDIENT";
    private const string LOC_BADGE_STORAGE = "TRACE_BADGE_STORAGE";
    private const string LOC_BADGE_STOCK_IDLE = "TRACE_BADGE_STOCK_IDLE";

    private const string LOC_CAP_SUPPLIER = "TRACE_CAP_SUPPLIER";
    private const string LOC_CAP_ORIGIN = "TRACE_CAP_ORIGIN";
    private const string LOC_CAP_QTY_RAW = "TRACE_CAP_QTY_RAW";
    private const string LOC_CAP_QTY_PRODUCT = "TRACE_CAP_QTY_PRODUCT";
    private const string LOC_CAP_WAREHOUSE_FMT = "TRACE_CAP_WAREHOUSE_FMT";

    private const string LOC_STATUS_NOT_USED = "TRACE_STATUS_NOT_USED";
    private const string LOC_STATUS_USED_BATCHES_FMT = "TRACE_STATUS_USED_BATCHES_FMT";
    private const string LOC_STATUS_SHIPPED_FMT = "TRACE_STATUS_SHIPPED_FMT";
    private const string LOC_STATUS_IN_WAREHOUSE = "TRACE_STATUS_IN_WAREHOUSE";

    private const string LOC_EXPIRY_FMT = "TRACE_EXPIRY_FMT";
    private const string LOC_EXPIRY_NONE = "TRACE_EXPIRY_NONE";
    private const string LOC_DATE_RECEIVED_FMT = "TRACE_DATE_RECEIVED_FMT";
    private const string LOC_DATE_CREATED_FMT = "TRACE_DATE_CREATED_FMT";
    private const string LOC_ORIGIN_BATCH_FMT = "TRACE_ORIGIN_BATCH_FMT";
    private const string LOC_ORIGIN_DIRECT = "TRACE_ORIGIN_DIRECT";
    private const string LOC_INTERNAL_PRODUCTION = "TRACE_INTERNAL_PRODUCTION";

    private const string LOC_NODE_QTY_FLOW_FMT = "TRACE_NODE_QTY_FLOW_FMT";
    private const string LOC_NODE_WAREHOUSE_FMT = "TRACE_NODE_WAREHOUSE_FMT";
    private const string LOC_NODE_DATE_FMT = "TRACE_NODE_DATE_FMT";
    private const string LOC_NODE_SOURCE = "TRACE_NODE_SOURCE";
    private const string LOC_NODE_FREE_STOCK_FMT = "TRACE_NODE_FREE_STOCK_FMT";
    private const string LOC_NODE_USED_IN_BATCH_FMT = "TRACE_NODE_USED_IN_BATCH_FMT";
    private const string LOC_NODE_SANITATION_CHAMBER_FMT = "TRACE_NODE_SANITATION_CHAMBER_FMT";
    private const string LOC_NODE_SANITATION_OK_FMT = "TRACE_NODE_SANITATION_OK_FMT";
    private const string LOC_NODE_SANITATION_WARN = "TRACE_NODE_SANITATION_WARN";
    private const string LOC_NODE_EQUIPMENT_FMT = "TRACE_NODE_EQUIPMENT_FMT";
    private const string LOC_NODE_TECHNOLOGIST_FMT = "TRACE_NODE_TECHNOLOGIST_FMT";
    private const string LOC_NODE_DISCARD_TITLE = "TRACE_NODE_DISCARD_TITLE";
    private const string LOC_NODE_SHIPPED_FMT = "TRACE_NODE_SHIPPED_FMT";
    private const string LOC_NODE_NO_SHIPMENTS = "TRACE_NODE_NO_SHIPMENTS";

    private const string LOC_PRINT_HEADER = "TRACE_PRINT_HEADER";
    private const string LOC_PRINT_DATE_FMT = "TRACE_PRINT_DATE_FMT";
    private const string LOC_PRINT_DOC_TITLE = "TRACE_PRINT_DOC_TITLE";

    private const string LOC_LABEL_RAW_LOT = "TRACE_LABEL_RAW_LOT";
    private const string LOC_LABEL_BATCH_COOK = "TRACE_LABEL_BATCH_COOK";
    private const string LOC_LABEL_STARTED_AT = "TRACE_LABEL_STARTED_AT";
    private const string LOC_LABEL_LOT = "TRACE_LABEL_LOT";
    private const string LOC_LABEL_STOCK_REMAIN = "TRACE_LABEL_STOCK_REMAIN";
    private const string LOC_LABEL_CUSTOMER = "TRACE_LABEL_CUSTOMER";
    private const string LOC_LABEL_IN_STOCK = "TRACE_LABEL_IN_STOCK";
    private const string LOC_LABEL_AGING = "TRACE_LABEL_AGING";
    private const string LOC_LABEL_DAYS_IN_CHAMBER = "TRACE_LABEL_DAYS_IN_CHAMBER";
    private const string LOC_LABEL_SHRINKAGE = "TRACE_LABEL_SHRINKAGE";
    private const string LOC_LABEL_YIELD = "TRACE_LABEL_YIELD";
    private const string LOC_LABEL_OF_PLAN = "TRACE_LABEL_OF_PLAN";
    private const string LOC_LABEL_CONSUMPTION = "TRACE_LABEL_CONSUMPTION";

    private const string LOC_DEFAULT_CUSTOMER = "TRACE_DEFAULT_CUSTOMER_PLACEHOLDER";
    private const string LOC_DEFAULT_CHAMBER = "TRACE_DEFAULT_CHAMBER_PLACEHOLDER";
    private const string LOC_MSG_NOT_FOUND = "TRACE_MSG_NOT_FOUND";
    private const string LOC_MSG_CARD_DEV_FMT = "TRACE_MSG_CARD_IN_DEVELOPMENT_FMT";

    private const string LOC_JRN_ALL_MODULES = "TRACE_JRN_OPT_ALL_MODULES";
    private const string LOC_JRN_ALL_STATUSES = "TRACE_JRN_OPT_ALL_STATUSES";
    private const string LOC_JRN_COMPLETED = "TRACE_JRN_STATUS_COMPLETED";
    private const string LOC_JRN_DISCARDED = "TRACE_JRN_STATUS_DISCARDED";
    private const string LOC_JRN_SUMMARY_COMPLETED_FMT = "TRACE_JRN_SUMMARY_COMPLETED_FMT";
    private const string LOC_JRN_SUMMARY_DISCARDED_FMT = "TRACE_JRN_SUMMARY_DISCARDED_FMT";
    private const string LOC_JRN_PLAN_SHORT = "TRACE_JRN_PLAN_SHORT";

    private const string LOC_NAV_CHEESE = "NAV_CHEESE_MAKING";
    private const string LOC_NAV_FERMENTATION = "NAV_FERMENTATION";
    private const string LOC_NAV_BREWERY = "NAV_BREWERY";
    private const string LOC_NAV_MEAT = "NAV_MEAT_PROCESSING";

    private const string LOC_UI_READY = "UI_STATUS_READY";
    private const string LOC_UI_LOADED = "UI_MSG_DATA_LOADED_SUCCESS";
    private const string LOC_UI_ERR_LOAD = "UI_ERR_DATA_LOAD";
    private const string LOC_UI_ERR_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";
    private const string LOC_UI_UNIT_KG = "UI_UNIT_KG";
    private const string LOC_SALES_UNIT_PCS = "SALES_UNIT_PCS";
    private const string LOC_ENTITY_CUSTOMER = "UI_ENTITY_CUSTOMER";
    private const string LOC_ENTITY_SUPPLIER = "UI_ENTITY_SUPPLIER";

    private const string ICON_DISCARD = "🗑️";
    private const string ICON_TRUCK = "🚚";
    private const string ICON_BOX = "📦";

    private List<LookupItem> _allRawLots = [];
    private List<LookupItem> _allProductLots = [];
    private bool _journalLoadedOnce;

    public ObservableCollection<LookupItem> FilteredRawLots { get; } = [];
    public ObservableCollection<LookupItem> FilteredProductLots { get; } = [];
    public ObservableCollection<TraceTreeNode> TreeNodes { get; } = [];
    public ObservableCollection<BatchHistoryRowVm> BatchHistoryRows { get; } = [];

    public TraceabilityPage() : this(null)
    {
    }

    public TraceabilityPage(object? presetObj = null)
    {
        InitializeComponent();

        RawLotsComboBox.ItemsSource = FilteredRawLots;
        ProductLotsComboBox.ItemsSource = FilteredProductLots;
        TraceTreeView.ItemsSource = TreeNodes;
        BatchHistoryDataGrid.ItemsSource = BatchHistoryRows;

        InitJournalFilters(presetObj as BatchHistoryNavigationPreset);

        Loaded += async (_, _) =>
        {
            await LoadAllLotsAsync();
            if (TabJournalBtn.IsChecked == true && !_journalLoadedOnce)
            {
                await LoadJournalAsync();
            }
        };
    }

    private void InitJournalFilters(BatchHistoryNavigationPreset? preset)
    {
        JournalFromDatePicker.SelectedDate = preset?.FromDate ?? DateTime.Now.AddDays(-DEFAULT_JOURNAL_LOOKBACK_DAYS);
        JournalToDatePicker.SelectedDate = preset?.ToDate ?? DateTime.Now;

        JournalModuleComboBox.ItemsSource = new[]
        {
            new { Value = (AppModule?)null, Display = Get(LOC_JRN_ALL_MODULES) },
            new { Value = (AppModule?)AppModule.CHEESE_MAKING, Display = Get(LOC_NAV_CHEESE) },
            new { Value = (AppModule?)AppModule.BREWERY, Display = Get(LOC_NAV_BREWERY) },
            new { Value = (AppModule?)AppModule.MEAT_PROCESSING, Display = Get(LOC_NAV_MEAT) },
            new { Value = (AppModule?)AppModule.FERMENTATION, Display = Get(LOC_NAV_FERMENTATION) }
        };
        JournalModuleComboBox.DisplayMemberPath = PROP_DISPLAY;
        JournalModuleComboBox.SelectedValuePath = PROP_VALUE;
        JournalModuleComboBox.SelectedIndex = 0;

        JournalOutcomeComboBox.ItemsSource = new[]
        {
            new { Value = (ProductionBatchOutcome?)null, Display = Get(LOC_JRN_ALL_STATUSES) },
            new { Value = (ProductionBatchOutcome?)ProductionBatchOutcome.COMPLETED, Display = Get(LOC_JRN_COMPLETED) },
            new { Value = (ProductionBatchOutcome?)ProductionBatchOutcome.DISCARDED, Display = Get(LOC_JRN_DISCARDED) }
        };
        JournalOutcomeComboBox.DisplayMemberPath = PROP_DISPLAY;
        JournalOutcomeComboBox.SelectedValuePath = PROP_VALUE;
        JournalOutcomeComboBox.SelectedValue = preset?.Outcome;

        if (preset != null)
        {
            TabJournalBtn.IsChecked = true;
        }
    }

    private async void SubMenuTab_Checked(object sender, RoutedEventArgs e)
    {
        if (TraceabilitySectionGrid == null || JournalSectionGrid == null) return;

        bool isJournal = TabJournalBtn.IsChecked == true;
        TraceabilitySectionGrid.Visibility = isJournal ? Visibility.Collapsed : Visibility.Visible;
        JournalSectionGrid.Visibility = isJournal ? Visibility.Visible : Visibility.Collapsed;

        if (isJournal && !_journalLoadedOnce && IsLoaded)
        {
            await LoadJournalAsync();
        }
    }

    private async void LoadJournal_Click(object sender, RoutedEventArgs e)
    {
        await LoadJournalAsync();
    }

    private async Task LoadJournalAsync()
    {
        try
        {
            var queryParts = new List<string>();

            if (JournalFromDatePicker.SelectedDate.HasValue)
                queryParts.Add($"fromDate={JournalFromDatePicker.SelectedDate.Value.ToString(QUERY_DATE_FORMAT, CultureInfo.InvariantCulture)}");

            if (JournalToDatePicker.SelectedDate.HasValue)
                queryParts.Add($"toDate={JournalToDatePicker.SelectedDate.Value.ToString(QUERY_DATE_FORMAT, CultureInfo.InvariantCulture)}");

            if (JournalModuleComboBox.SelectedValue is AppModule selectedModule && selectedModule != AppModule.NONE)
                queryParts.Add($"module={selectedModule}");

            if (JournalOutcomeComboBox.SelectedValue is ProductionBatchOutcome selectedOutcome)
                queryParts.Add($"outcome={selectedOutcome}");

            var url = queryParts.Count > 0
                ? $"{ApiEndpoints.Traceability.BATCH_HISTORY}?{string.Join("&", queryParts)}"
                : ApiEndpoints.Traceability.BATCH_HISTORY;

            var items = await ApiService.Instance.GetAsync<List<ProductionBatchHistoryItemDto>>(url) ?? [];
            _journalLoadedOnce = true;

            BatchHistoryRows.Clear();
            int completedCount = 0;
            int discardedCount = 0;

            var unitsSuffix = Get(LOC_SALES_UNIT_PCS);

            foreach (var item in items)
            {
                bool isDiscarded = item.Outcome == ProductionBatchOutcome.DISCARDED;
                if (isDiscarded)
                    discardedCount++;
                else
                    completedCount++;

                string outputText = isDiscarded
                    ? $"{item.PlannedQuantity:N2} ({Get(LOC_JRN_PLAN_SHORT)})"
                    : item.UnitsCount > 1
                        ? $"{item.ActualQuantity:N2} ({item.UnitsCount} {unitsSuffix})"
                        : $"{item.ActualQuantity:N2}";

                BatchHistoryRows.Add(new BatchHistoryRowVm
                {
                    BatchId = item.BatchId,
                    BatchNumber = item.BatchNumber,
                    ModuleDisplay = GetModuleDisplayName(item.Module),
                    ProductName = item.ProductName,
                    IsDiscarded = isDiscarded,
                    OutcomeDisplay = isDiscarded
                        ? Get(LOC_JRN_DISCARDED)
                        : Get(LOC_JRN_COMPLETED),
                    OutputDisplay = outputText,
                    DiscardReasonDisplay = !string.IsNullOrWhiteSpace(item.DiscardReason) ? item.DiscardReason : EMPTY_DASH,
                    ResponsibleUserDisplay = item.ResponsibleUserDisplay,
                    FinishedAtDisplay = item.FinishedAtUtc.ToLocalTime().ToString(DISPLAY_DATETIME_FORMAT, CultureInfo.CurrentCulture),
                    OutputStockLotId = item.OutputStockLotId
                });
            }

            JournalCompletedCountText.Text = string.Format(Get(LOC_JRN_SUMMARY_COMPLETED_FMT), completedCount);
            JournalDiscardedCountText.Text = string.Format(Get(LOC_JRN_SUMMARY_DISCARDED_FMT), discardedCount);
            SetStatus(LOC_UI_LOADED, Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusRaw($"{Get(LOC_UI_ERR_LOAD)}{COLON_SPACE}{ex.Message}", Brushes.Red);
        }
    }

    private static string GetModuleDisplayName(AppModule module) => module switch
    {
        AppModule.CHEESE_MAKING => Get(LOC_NAV_CHEESE),
        AppModule.FERMENTATION => Get(LOC_NAV_FERMENTATION),
        AppModule.BREWERY => Get(LOC_NAV_BREWERY),
        AppModule.MEAT_PROCESSING => Get(LOC_NAV_MEAT),
        _ => module.ToString()
    };

    private async void BatchHistoryDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (BatchHistoryDataGrid.SelectedItem is BatchHistoryRowVm row && row.OutputStockLotId.HasValue)
        {
            await OpenBatchInTraceabilityAsync(row.OutputStockLotId.Value);
        }
    }

    private async void TraceJournalBatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is BatchHistoryRowVm row && row.OutputStockLotId.HasValue)
        {
            await OpenBatchInTraceabilityAsync(row.OutputStockLotId.Value);
        }
    }

    private async Task OpenBatchInTraceabilityAsync(Guid productStockLotId)
    {
        TabTraceabilityBtn.IsChecked = true;

        ApplyComboFilter(ProductLotsComboBox, _allProductLots, FilteredProductLots, string.Empty);
        ProductLotsComboBox.SelectedValue = productStockLotId;

        TreeNodes.Clear();
        LotPassportCard.Visibility = Visibility.Collapsed;
        PrintPassportButton.IsEnabled = false;
        await RunBackwardTraceabilityAsync(productStockLotId);
    }

    private async Task LoadAllLotsAsync()
    {
        try
        {
            var rawTask = ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.Traceability.FORWARD_LOTS);
            var productTask = ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.Traceability.BACKWARD_LOTS);

            await Task.WhenAll(rawTask, productTask);

            _allRawLots = rawTask.Result?.Select(l => new LookupItem(l.Id, l.Name)).ToList() ?? [];
            _allProductLots = productTask.Result?.Select(l => new LookupItem(l.Id, l.Name)).ToList() ?? [];

            ApplyComboFilter(RawLotsComboBox, _allRawLots, FilteredRawLots, string.Empty);
            ApplyComboFilter(ProductLotsComboBox, _allProductLots, FilteredProductLots, string.Empty);

            if (FilteredRawLots.Count > 0) RawLotsComboBox.SelectedIndex = 0;
            if (FilteredProductLots.Count > 0) ProductLotsComboBox.SelectedIndex = 0;

            SetStatus(LOC_UI_LOADED, Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusRaw($"{Get(LOC_UI_ERR_LOAD)}{COLON_SPACE}{ex.Message}", Brushes.Red);
        }
    }

    private void RawLotsComboBox_KeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Up or Key.Down or Key.Enter or Key.Escape or Key.Tab) return;
        ApplyComboFilter(RawLotsComboBox, _allRawLots, FilteredRawLots, RawLotsComboBox.Text);
    }

    private void ProductLotsComboBox_KeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Up or Key.Down or Key.Enter or Key.Escape or Key.Tab) return;
        ApplyComboFilter(ProductLotsComboBox, _allProductLots, FilteredProductLots, ProductLotsComboBox.Text);
    }

    private static void ApplyComboFilter(
        ComboBox combo,
        List<LookupItem> source,
        ObservableCollection<LookupItem> target,
        string query)
    {
        var trimmed = query?.Trim() ?? string.Empty;
        var matches = string.IsNullOrEmpty(trimmed)
            ? source
            : source.Where(x => x.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase)).ToList();

        target.Clear();
        foreach (var item in matches)
            target.Add(item);

        if (!string.IsNullOrEmpty(trimmed))
        {
            combo.Text = query;
            if (combo.Template.FindName(PART_EDITABLE_TEXTBOX, combo) is TextBox tb)
                tb.CaretIndex = tb.Text.Length;

            if (target.Count > 0)
                combo.IsDropDownOpen = true;
        }
    }

    private static Guid? ResolveSelectedLotId(ComboBox combo, List<LookupItem> source)
    {
        if (combo.SelectedValue is Guid id && id != Guid.Empty)
            return id;

        if (!string.IsNullOrWhiteSpace(combo.Text))
        {
            var exact = source.FirstOrDefault(x => x.Name.Equals(combo.Text.Trim(), StringComparison.OrdinalIgnoreCase));
            if (exact != null) return exact.Id;
        }

        return null;
    }

    private async void RunForward_Click(object sender, RoutedEventArgs e)
    {
        var stockLotId = ResolveSelectedLotId(RawLotsComboBox, _allRawLots);
        if (!stockLotId.HasValue)
        {
            SetStatus(LOC_UI_ERR_INPUT, Brushes.Red);
            return;
        }

        TreeNodes.Clear();
        LotPassportCard.Visibility = Visibility.Collapsed;
        PrintPassportButton.IsEnabled = false;
        await RunForwardTraceabilityAsync(stockLotId.Value);
    }

    private async void RunBackward_Click(object sender, RoutedEventArgs e)
    {
        var stockLotId = ResolveSelectedLotId(ProductLotsComboBox, _allProductLots);
        if (!stockLotId.HasValue)
        {
            SetStatus(LOC_UI_ERR_INPUT, Brushes.Red);
            return;
        }

        TreeNodes.Clear();
        LotPassportCard.Visibility = Visibility.Collapsed;
        PrintPassportButton.IsEnabled = false;
        await RunBackwardTraceabilityAsync(stockLotId.Value);
    }

    private async Task RunForwardTraceabilityAsync(Guid stockLotId)
    {
        try
        {
            var endpoint = $"{ApiEndpoints.Traceability.FORWARD}/{stockLotId}";
            var traceData = await ApiService.Instance.GetAsync<ForwardTraceabilityDto>(endpoint);

            if (traceData != null && !string.IsNullOrEmpty(traceData.RawMaterialName))
            {
                var uom = ResolveUnit(traceData.UnitOfMeasure);
                var batchesCount = traceData.Batches?.Count ?? 0;
                var sourceDisplay = ResolveForwardSourceDisplay(traceData);

                PopulateForwardPassport(traceData, uom, batchesCount, sourceDisplay);

                var rootDetails = new StringBuilder();
                rootDetails.Append($"{Get(LOC_LABEL_RAW_LOT)}{COLON_SPACE}{traceData.RawMaterialBatchNumber}");
                if (traceData.InitialQuantity > 0)
                    rootDetails.Append($"{SEPARATOR_PIPE}{string.Format(Get(LOC_NODE_QTY_FLOW_FMT), $"{traceData.InitialQuantity:N2}", $"{traceData.CurrentStockQuantity:N2}", uom)}");
                if (!string.IsNullOrWhiteSpace(traceData.WarehouseName) && traceData.WarehouseName != ClientConstants.NOT_AVAILABLE)
                    rootDetails.Append($"{SEPARATOR_PIPE}{string.Format(Get(LOC_NODE_WAREHOUSE_FMT), traceData.WarehouseName)}");
                if (traceData.ReceivedDate.HasValue)
                    rootDetails.Append($"{SEPARATOR_PIPE}{string.Format(Get(LOC_NODE_DATE_FMT), traceData.ReceivedDate.Value.ToLocalTime().ToString(DISPLAY_DATE_FORMAT, CultureInfo.CurrentCulture))}");

                bool hasClickableSupplier = traceData.SupplierId.HasValue
                                            && traceData.SupplierId.Value != Guid.Empty
                                            && !string.IsNullOrWhiteSpace(traceData.SupplierName)
                                            && traceData.SupplierName != EMPTY_DASH
                                            && traceData.SupplierName != ClientConstants.NOT_AVAILABLE;

                if (!string.IsNullOrWhiteSpace(sourceDisplay) && sourceDisplay != EMPTY_DASH)
                {
                    rootDetails.Append($"{SEPARATOR_PIPE}{Get(LOC_NODE_SOURCE)}{COLON_SPACE}");
                }

                var rootNode = new TraceTreeNode
                {
                    Kind = TraceNodeKind.RawMaterial,
                    Icon = ClientConstants.Icons.RAW_MATERIAL,
                    StageBadge = Get(LOC_BADGE_RAW),
                    Title = traceData.RawMaterialName,
                    PrefixDetails = rootDetails.ToString(),
                    LinkText = !string.IsNullOrWhiteSpace(sourceDisplay) && sourceDisplay != EMPTY_DASH ? sourceDisplay : string.Empty,
                    LinkType = hasClickableSupplier ? TraceLinkType.Supplier : TraceLinkType.None,
                    TargetId = traceData.SupplierId ?? Guid.Empty
                };

                if (batchesCount == 0)
                {
                    rootNode.Children.Add(new TraceTreeNode
                    {
                        Kind = TraceNodeKind.RawMaterial,
                        Icon = ICON_BOX,
                        StageBadge = Get(LOC_BADGE_STOCK_IDLE),
                        Title = Get(LOC_STATUS_NOT_USED),
                        PrefixDetails = string.Format(Get(LOC_NODE_FREE_STOCK_FMT), $"{traceData.CurrentStockQuantity:N2}", uom)
                    });
                }

                foreach (var batch in traceData.Batches ?? [])
                {
                    var trackedIngredient = (batch.ConsumedIngredients ?? [])
                        .FirstOrDefault(i => i.RawMaterialStockLotId == stockLotId);

                    var extraPrefix = trackedIngredient != null
                        ? string.Format(Get(LOC_NODE_USED_IN_BATCH_FMT), $"{trackedIngredient.QuantityUsed:N2}", ResolveUnit(trackedIngredient.UnitOfMeasure))
                        : null;

                    var batchNode = BuildBatchNode(batch, extraPrefix);

                    foreach (var ing in batch.ConsumedIngredients ?? [])
                    {
                        if (ing.RawMaterialStockLotId == stockLotId)
                            continue;

                        var ingUom = !string.IsNullOrEmpty(ing.UnitOfMeasure) ? $" {ing.UnitOfMeasure}" : string.Empty;

                        batchNode.Children.Add(new TraceTreeNode
                        {
                            Kind = TraceNodeKind.RawMaterial,
                            Icon = ClientConstants.Icons.RAW_MATERIAL,
                            StageBadge = Get(LOC_BADGE_CO_INGREDIENT),
                            Title = ing.RawMaterialName,
                            PrefixDetails = $"{Get(LOC_LABEL_LOT)}{COLON_SPACE}{ing.BatchNumber}{SEPARATOR_PIPE}{Get(LOC_LABEL_CONSUMPTION)}{COLON_SPACE}{ing.QuantityUsed:N2}{ingUom}"
                        });
                    }

                    foreach (var outLot in batch.OutputProductLots ?? [])
                    {
                        var outUom = ResolveUnit(outLot.UnitOfMeasure);
                        var lotNode = new TraceTreeNode
                        {
                            Kind = TraceNodeKind.Product,
                            Icon = ClientConstants.Icons.FINISHED_PRODUCT,
                            StageBadge = Get(LOC_BADGE_PRODUCT),
                            Title = outLot.ProductName,
                            PrefixDetails = $"{Get(LOC_LABEL_LOT)}{COLON_SPACE}{outLot.BatchNumber}{SEPARATOR_PIPE}{Get(LOC_LABEL_STOCK_REMAIN)}{COLON_SPACE}{outLot.CurrentStockQuantity:N2} {outUom}"
                        };

                        if (IsRealAging(outLot.AgingDaysTotal, outLot.StorageChamberName))
                        {
                            var lossInfo = outLot.AgingLossPercentage > 0
                                ? $"{SEPARATOR_PIPE}{Get(LOC_LABEL_SHRINKAGE)}{COLON_SPACE}{outLot.AgingLossPercentage:N2}%"
                                : string.Empty;

                            lotNode.Children.Add(new TraceTreeNode
                            {
                                Kind = TraceNodeKind.Aging,
                                Icon = ClientConstants.Icons.AGING_LOT,
                                StageBadge = Get(LOC_BADGE_AGING),
                                Title = $"{Get(LOC_LABEL_AGING)}{COLON_SPACE}{outLot.StorageChamberName}",
                                PrefixDetails = $"{Get(LOC_LABEL_DAYS_IN_CHAMBER)}{COLON_SPACE}{outLot.AgingDaysTotal}{lossInfo}"
                            });
                        }

                        AppendCustomerNodes(lotNode, outLot.Customers, outUom, null);
                        batchNode.Children.Add(lotNode);
                    }

                    rootNode.Children.Add(batchNode);
                }

                TreeNodes.Add(rootNode);
                PrintPassportButton.IsEnabled = true;
                SetStatus(LOC_UI_LOADED, Brushes.Green);
            }
            else
            {
                SetStatus(LOC_MSG_NOT_FOUND, Brushes.OrangeRed);
            }
        }
        catch (Exception ex)
        {
            SetStatusRaw($"{Get(LOC_UI_ERR_LOAD)}{COLON_SPACE}{ex.Message}", Brushes.Red);
        }
    }

    private async Task RunBackwardTraceabilityAsync(Guid productStockLotId)
    {
        try
        {
            var endpoint = $"{ApiEndpoints.Traceability.BACKWARD}/{productStockLotId}";
            var traceData = await ApiService.Instance.GetAsync<BackwardTraceabilityDto>(endpoint);

            if (traceData != null)
            {
                var uom = ResolveUnit(traceData.UnitOfMeasure);
                PopulateBackwardPassport(traceData, uom);

                var rootNode = new TraceTreeNode
                {
                    Kind = TraceNodeKind.Product,
                    Icon = ClientConstants.Icons.FINISHED_PRODUCT,
                    StageBadge = Get(LOC_BADGE_PRODUCT),
                    Title = traceData.ProductName,
                    PrefixDetails = $"{Get(LOC_LABEL_LOT)}{COLON_SPACE}{traceData.ProductBatchNumber}{SEPARATOR_PIPE}{Get(LOC_LABEL_STOCK_REMAIN)}{COLON_SPACE}{traceData.CurrentStockQuantity:N2} {uom}"
                };

                AppendCustomerNodes(rootNode, traceData.Customers, uom, traceData.CustomerName);

                TraceTreeNode parentForBatch = rootNode;

                if (IsRealAging(traceData.AgingDaysTotal, traceData.StorageChamberName))
                {
                    var agingLossInfo = traceData.AgingLossPercentage > 0
                        ? $"{SEPARATOR_PIPE}{Get(LOC_LABEL_SHRINKAGE)}{COLON_SPACE}{traceData.AgingLossPercentage:N2}%"
                        : string.Empty;

                    var chamberSanitation = traceData.ChamberLastSanitationAt.HasValue
                        ? $"{SEPARATOR_PIPE}{string.Format(Get(LOC_NODE_SANITATION_CHAMBER_FMT), traceData.ChamberLastSanitationAt.Value.ToLocalTime().ToString(DISPLAY_DATE_FORMAT, CultureInfo.CurrentCulture))}"
                        : string.Empty;

                    var agingNode = new TraceTreeNode
                    {
                        Kind = TraceNodeKind.Aging,
                        Icon = ClientConstants.Icons.AGING_LOT,
                        StageBadge = Get(LOC_BADGE_AGING),
                        Title = $"{Get(LOC_LABEL_AGING)}{COLON_SPACE}{traceData.StorageChamberName}",
                        PrefixDetails = $"{Get(LOC_LABEL_DAYS_IN_CHAMBER)}{COLON_SPACE}{traceData.AgingDaysTotal}{agingLossInfo}{chamberSanitation}"
                    };

                    rootNode.Children.Add(agingNode);
                    parentForBatch = agingNode;
                }

                if (traceData.OriginBatch != null)
                {
                    var batchNode = BuildBatchNode(traceData.OriginBatch);

                    foreach (var ing in traceData.OriginBatch.ConsumedIngredients ?? [])
                    {
                        bool hasSupplier = !string.IsNullOrEmpty(ing.SupplierName) && ing.SupplierName != EMPTY_DASH && ing.SupplierName != ClientConstants.NOT_AVAILABLE;
                        var ingUom = !string.IsNullOrEmpty(ing.UnitOfMeasure) ? $" {ing.UnitOfMeasure}" : string.Empty;

                        batchNode.Children.Add(new TraceTreeNode
                        {
                            Kind = TraceNodeKind.RawMaterial,
                            Icon = ClientConstants.Icons.RAW_MATERIAL,
                            StageBadge = Get(LOC_BADGE_RAW),
                            Title = ing.RawMaterialName,
                            PrefixDetails = $"{Get(LOC_LABEL_LOT)}{COLON_SPACE}{ing.BatchNumber}{SEPARATOR_PIPE}{Get(LOC_LABEL_CONSUMPTION)}{COLON_SPACE}{ing.QuantityUsed:N2}{ingUom}" + (hasSupplier ? $"{SEPARATOR_PIPE}{Get(LOC_NODE_SOURCE)}{COLON_SPACE}" : string.Empty),
                            LinkText = hasSupplier ? ing.SupplierName : string.Empty,
                            LinkType = hasSupplier && ing.SupplierId.HasValue ? TraceLinkType.Supplier : TraceLinkType.None,
                            TargetId = ing.SupplierId ?? Guid.Empty
                        });
                    }

                    parentForBatch.Children.Add(batchNode);
                }

                TreeNodes.Add(rootNode);
                PrintPassportButton.IsEnabled = true;
                SetStatus(LOC_UI_LOADED, Brushes.Green);
            }
            else
            {
                SetStatus(LOC_MSG_NOT_FOUND, Brushes.OrangeRed);
            }
        }
        catch (Exception ex)
        {
            SetStatusRaw($"{Get(LOC_UI_ERR_LOAD)}{COLON_SPACE}{ex.Message}", Brushes.Red);
        }
    }

    private static string ResolveForwardSourceDisplay(ForwardTraceabilityDto data)
    {
        if (!string.IsNullOrWhiteSpace(data.SupplierName)
            && data.SupplierName != EMPTY_DASH
            && data.SupplierName != ClientConstants.NOT_AVAILABLE)
        {
            return data.SupplierName;
        }

        if (data.IsSemiFinished)
            return Get(LOC_INTERNAL_PRODUCTION);

        return EMPTY_DASH;
    }

    private void PopulateForwardPassport(ForwardTraceabilityDto data, string uom, int batchesCount, string sourceDisplay)
    {
        PassportDirectionBadgeText.Text = Get(LOC_BADGE_DIR_FORWARD);
        PassportBatchText.Text = $"{HASH_PREFIX}{data.RawMaterialBatchNumber}";
        PassportTitleText.Text = data.RawMaterialName;

        PassportSourceCaptionText.Text = Get(LOC_CAP_SUPPLIER);
        PassportSourceValueText.Text = sourceDisplay;
        PassportWarehouseText.Text = string.Format(Get(LOC_CAP_WAREHOUSE_FMT), data.WarehouseName);

        PassportQuantityCaptionText.Text = Get(LOC_CAP_QTY_RAW);
        var initialQty = data.InitialQuantity > 0 ? data.InitialQuantity : data.CurrentStockQuantity;
        PassportQuantityText.Text = $"{initialQty:N2} → {data.CurrentStockQuantity:N2} {uom}";
        PassportDatesText.Text = data.ReceivedDate.HasValue
            ? string.Format(Get(LOC_DATE_RECEIVED_FMT), data.ReceivedDate.Value.ToLocalTime().ToString(DISPLAY_DATE_FORMAT, CultureInfo.CurrentCulture))
            : string.Empty;

        if (batchesCount == 0)
        {
            PassportMovementStatusText.Text = Get(LOC_STATUS_NOT_USED);
            PassportMovementStatusText.Foreground = (Brush)Application.Current.FindResource(RES_WARNING_BRUSH);
        }
        else
        {
            PassportMovementStatusText.Text = string.Format(Get(LOC_STATUS_USED_BATCHES_FMT), batchesCount);
            PassportMovementStatusText.Foreground = (Brush)Application.Current.FindResource(RES_SUCCESS_BRUSH);
        }

        PassportExpiryText.Text = data.ExpirationDate.HasValue
            ? string.Format(Get(LOC_EXPIRY_FMT), data.ExpirationDate.Value.ToLocalTime().ToString(DISPLAY_DATE_FORMAT, CultureInfo.CurrentCulture))
            : Get(LOC_EXPIRY_NONE);

        LotPassportCard.Visibility = Visibility.Visible;
    }

    private void PopulateBackwardPassport(BackwardTraceabilityDto data, string uom)
    {
        PassportDirectionBadgeText.Text = Get(LOC_BADGE_DIR_BACKWARD);
        PassportBatchText.Text = $"{HASH_PREFIX}{data.ProductBatchNumber}";
        PassportTitleText.Text = data.ProductName;

        PassportSourceCaptionText.Text = Get(LOC_CAP_ORIGIN);
        PassportSourceValueText.Text = data.OriginBatch != null
            ? string.Format(Get(LOC_ORIGIN_BATCH_FMT), data.OriginBatch.BatchName)
            : Get(LOC_ORIGIN_DIRECT);
        PassportWarehouseText.Text = string.Format(Get(LOC_CAP_WAREHOUSE_FMT), data.WarehouseName);

        PassportQuantityCaptionText.Text = Get(LOC_CAP_QTY_PRODUCT);
        var initialQty = data.InitialQuantity > 0 ? data.InitialQuantity : data.CurrentStockQuantity;
        PassportQuantityText.Text = $"{initialQty:N2} → {data.CurrentStockQuantity:N2} {uom}";
        PassportDatesText.Text = data.CreatedDate.HasValue
            ? string.Format(Get(LOC_DATE_CREATED_FMT), data.CreatedDate.Value.ToLocalTime().ToString(DISPLAY_DATE_FORMAT, CultureInfo.CurrentCulture))
            : string.Empty;

        if (data.Customers != null && data.Customers.Count > 0)
        {
            PassportMovementStatusText.Text = string.Format(Get(LOC_STATUS_SHIPPED_FMT), data.Customers.Count);
            PassportMovementStatusText.Foreground = (Brush)Application.Current.FindResource(RES_SUCCESS_BRUSH);
        }
        else
        {
            PassportMovementStatusText.Text = Get(LOC_STATUS_IN_WAREHOUSE);
            PassportMovementStatusText.Foreground = (Brush)Application.Current.FindResource(RES_ACCENT_BRUSH);
        }

        PassportExpiryText.Text = data.ExpirationDate.HasValue
            ? string.Format(Get(LOC_EXPIRY_FMT), data.ExpirationDate.Value.ToLocalTime().ToString(DISPLAY_DATE_FORMAT, CultureInfo.CurrentCulture))
            : Get(LOC_EXPIRY_NONE);

        LotPassportCard.Visibility = Visibility.Visible;
    }

    private static TraceTreeNode BuildBatchNode(TraceabilityProductionBatchDto batch, string? trackedUsagePrefix = null)
    {
        var batchCode = !string.IsNullOrWhiteSpace(batch.BatchName)
            ? batch.BatchName
            : batch.ProductionBatchId.ToString()[..8].ToUpperInvariant();

        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(trackedUsagePrefix))
            sb.Append($"{trackedUsagePrefix}{SEPARATOR_PIPE}");

        sb.Append($"{Get(LOC_LABEL_STARTED_AT)}{COLON_SPACE}{batch.StartedAt.ToLocalTime().ToString(DISPLAY_DATETIME_FORMAT, CultureInfo.CurrentCulture)}");

        if (batch.OutputYieldPercentage > 0)
            sb.Append($"{SEPARATOR_PIPE}{Get(LOC_LABEL_YIELD)}{COLON_SPACE}{batch.ActualOutputQuantity:N2} ({batch.OutputYieldPercentage:N1}% {Get(LOC_LABEL_OF_PLAN)})");

        if (!string.IsNullOrWhiteSpace(batch.EquipmentName))
        {
            var sanStatus = batch.LastSanitationAt.HasValue
                ? string.Format(Get(LOC_NODE_SANITATION_OK_FMT), batch.LastSanitationAt.Value.ToLocalTime().ToString(DISPLAY_SHORT_DATETIME_FORMAT, CultureInfo.CurrentCulture))
                : Get(LOC_NODE_SANITATION_WARN);
            sb.Append($"{SEPARATOR_PIPE}{string.Format(Get(LOC_NODE_EQUIPMENT_FMT), batch.EquipmentName, sanStatus)}");
        }

        if (!string.IsNullOrWhiteSpace(batch.ResponsibleUserEmail))
            sb.Append($"{SEPARATOR_PIPE}{string.Format(Get(LOC_NODE_TECHNOLOGIST_FMT), batch.ResponsibleUserEmail)}");

        var node = new TraceTreeNode
        {
            Kind = TraceNodeKind.Batch,
            Icon = ClientConstants.Icons.PRODUCTION_BATCH,
            StageBadge = Get(LOC_BADGE_BATCH),
            Title = $"{Get(LOC_LABEL_BATCH_COOK)} {HASH_PREFIX}{batchCode}",
            PrefixDetails = sb.ToString()
        };

        if (!string.IsNullOrWhiteSpace(batch.DiscardReason))
        {
            node.Children.Add(new TraceTreeNode
            {
                Kind = TraceNodeKind.Discard,
                Icon = ICON_DISCARD,
                StageBadge = Get(LOC_BADGE_DISCARD),
                Title = Get(LOC_NODE_DISCARD_TITLE),
                PrefixDetails = batch.DiscardReason
            });
        }

        return node;
    }

    private static bool IsRealAging(int agingDaysTotal, string? storageChamberName)
    {
        if (agingDaysTotal > 0)
            return true;

        if (string.IsNullOrWhiteSpace(storageChamberName))
            return false;

        return !storageChamberName.Equals(DomainConstants.Defaults.DEFAULT_CHAMBER_NAME, StringComparison.OrdinalIgnoreCase)
               && !storageChamberName.Equals(Get(LOC_DEFAULT_CHAMBER), StringComparison.OrdinalIgnoreCase);
    }

    private static void AppendCustomerNodes(
        TraceTreeNode parent,
        List<TraceabilityCustomerDto>? customers,
        string uom,
        string? fallbackName)
    {
        if (customers != null && customers.Count > 0)
        {
            foreach (var c in customers)
            {
                parent.Children.Add(new TraceTreeNode
                {
                    Kind = TraceNodeKind.Customer,
                    Icon = ICON_TRUCK,
                    StageBadge = Get(LOC_BADGE_CUSTOMER),
                    Title = Get(LOC_LABEL_CUSTOMER),
                    PrefixDetails = COLON_SPACE,
                    LinkText = c.CustomerName,
                    LinkType = TraceLinkType.Customer,
                    TargetId = c.CustomerId,
                    SuffixDetails = c.QuantityShipped > 0
                        ? string.Format(Get(LOC_NODE_SHIPPED_FMT), $"{c.QuantityShipped:N2}", uom)
                        : string.Empty
                });
            }
            return;
        }

        bool isDefaultPlaceholder = string.IsNullOrWhiteSpace(fallbackName)
            || fallbackName.Equals(DomainConstants.Defaults.DEFAULT_CUSTOMER_NAME, StringComparison.OrdinalIgnoreCase)
            || fallbackName.Equals(Get(LOC_DEFAULT_CUSTOMER), StringComparison.OrdinalIgnoreCase);

        var inStockText = isDefaultPlaceholder
            ? Get(LOC_LABEL_IN_STOCK)
            : fallbackName!;

        parent.Children.Add(new TraceTreeNode
        {
            Kind = TraceNodeKind.Product,
            Icon = ICON_BOX,
            StageBadge = Get(LOC_BADGE_STORAGE),
            Title = inStockText,
            PrefixDetails = Get(LOC_NODE_NO_SHIPMENTS)
        });
    }

    private static string ResolveUnit(string? uom)
    {
        if (!string.IsNullOrWhiteSpace(uom))
            return uom;

        return Get(LOC_UI_UNIT_KG);
    }

    private void PrintPassport_Click(object sender, RoutedEventArgs e)
    {
        if (TreeNodes.Count == 0) return;

        var doc = new FlowDocument
        {
            FontFamily = new FontFamily(DOC_FONT_FAMILY),
            FontSize = 12,
            PagePadding = new Thickness(40)
        };

        doc.Blocks.Add(new Paragraph(new Run(Get(LOC_PRINT_HEADER)))
        {
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 4)
        });

        doc.Blocks.Add(new Paragraph(new Run(string.Format(Get(LOC_PRINT_DATE_FMT), DateTime.Now.ToString(DISPLAY_DATETIME_FORMAT, CultureInfo.CurrentCulture))))
        {
            FontSize = 11,
            Foreground = Brushes.Gray,
            Margin = new Thickness(0, 0, 0, 16)
        });

        foreach (var root in TreeNodes)
            AppendNodeToDocument(doc, root, 0);

        var printDialog = new PrintDialog();
        if (printDialog.ShowDialog() == true)
        {
            doc.PageWidth = printDialog.PrintableAreaWidth;
            doc.ColumnWidth = printDialog.PrintableAreaWidth;
            printDialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, Get(LOC_PRINT_DOC_TITLE));
        }
    }

    private static void AppendNodeToDocument(FlowDocument doc, TraceTreeNode node, int level)
    {
        var p = new Paragraph
        {
            Margin = new Thickness(level * 20, 3, 0, 3)
        };

        p.Inlines.Add(new Run($"{node.Icon} [{node.StageBadge}] {node.Title} ") { FontWeight = FontWeights.Bold });
        p.Inlines.Add(new Run($"{node.PrefixDetails}{node.LinkText}{node.SuffixDetails}"));
        doc.Blocks.Add(p);

        foreach (var child in node.Children)
            AppendNodeToDocument(doc, child, level + 1);
    }

    private void EntityLink_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Hyperlink link && link.DataContext is TraceTreeNode node)
        {
            string entityType = node.LinkType == TraceLinkType.Customer ? Get(LOC_ENTITY_CUSTOMER) : Get(LOC_ENTITY_SUPPLIER);
            var msgFormat = Get(LOC_MSG_CARD_DEV_FMT);
            AlertWindow.ShowSuccess(Window.GetWindow(this), string.Format(msgFormat, entityType, node.LinkText, node.TargetId));
        }
    }

    private void SetStatus(string msgKey, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = Get(msgKey);
    }

    private void SetStatusRaw(string text, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = text;
    }
}