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

public sealed class TraceTreeNode
{
    public string Icon { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string PrefixDetails { get; set; } = string.Empty;
    public string LinkText { get; set; } = string.Empty;
    public string SuffixDetails { get; set; } = string.Empty;

    public TraceLinkType LinkType { get; set; } = TraceLinkType.None;
    public Guid TargetId { get; set; }

    public bool HasLink => LinkType != TraceLinkType.None && !string.IsNullOrEmpty(LinkText);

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
    private const string EMPTY_DASH = "—";
    private const string PROP_DISPLAY = "Display";
    private const string PROP_VALUE = "Value";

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
            new { Value = (AppModule?)null, Display = Get("TRACE_JRN_OPT_ALL_MODULES") },
            new { Value = (AppModule?)AppModule.CHEESE_MAKING, Display = Get("NAV_CHEESE_MAKING") },
            new { Value = (AppModule?)AppModule.FERMENTATION, Display = Get("NAV_FERMENTATION") }
        };
        JournalModuleComboBox.DisplayMemberPath = PROP_DISPLAY;
        JournalModuleComboBox.SelectedValuePath = PROP_VALUE;
        JournalModuleComboBox.SelectedIndex = 0;

        JournalOutcomeComboBox.ItemsSource = new[]
        {
            new { Value = (ProductionBatchOutcome?)null, Display = Get("TRACE_JRN_OPT_ALL_STATUSES") },
            new { Value = (ProductionBatchOutcome?)ProductionBatchOutcome.COMPLETED, Display = Get("TRACE_JRN_STATUS_COMPLETED") },
            new { Value = (ProductionBatchOutcome?)ProductionBatchOutcome.DISCARDED, Display = Get("TRACE_JRN_STATUS_DISCARDED") }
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

            var unitsSuffix = Get("SALES_UNIT_PCS");
            if (unitsSuffix == "SALES_UNIT_PCS") unitsSuffix = "шт";

            foreach (var item in items)
            {
                bool isDiscarded = item.Outcome == ProductionBatchOutcome.DISCARDED;
                if (isDiscarded)
                    discardedCount++;
                else
                    completedCount++;

                string outputText = isDiscarded
                    ? $"{item.PlannedQuantity:N2} ({Get("TRACE_JRN_PLAN_SHORT")})"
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
                        ? Get("TRACE_JRN_STATUS_DISCARDED")
                        : Get("TRACE_JRN_STATUS_COMPLETED"),
                    OutputDisplay = outputText,
                    DiscardReasonDisplay = !string.IsNullOrWhiteSpace(item.DiscardReason) ? item.DiscardReason : EMPTY_DASH,
                    ResponsibleUserDisplay = item.ResponsibleUserDisplay,
                    FinishedAtDisplay = item.FinishedAtUtc.ToLocalTime().ToString(DISPLAY_DATETIME_FORMAT, CultureInfo.CurrentCulture),
                    OutputStockLotId = item.OutputStockLotId
                });
            }

            JournalCompletedCountText.Text = string.Format(Get("TRACE_JRN_SUMMARY_COMPLETED_FMT"), completedCount);
            JournalDiscardedCountText.Text = string.Format(Get("TRACE_JRN_SUMMARY_DISCARDED_FMT"), discardedCount);
            SetStatus("UI_MSG_DATA_LOADED_SUCCESS", Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusRaw($"{Get("UI_ERR_DATA_LOAD")}: {ex.Message}", Brushes.Red);
        }
    }

    private static string GetModuleDisplayName(AppModule module) => module switch
    {
        AppModule.CHEESE_MAKING => Get("NAV_CHEESE_MAKING"),
        AppModule.FERMENTATION => Get("NAV_FERMENTATION"),
        AppModule.BREWERY => Get("NAV_BREWERY"),
        AppModule.MEAT_PROCESSING => Get("NAV_MEAT_PROCESSING"),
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

            SetStatus("UI_MSG_DATA_LOADED_SUCCESS", Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusRaw($"{Get("UI_ERR_DATA_LOAD")}: {ex.Message}", Brushes.Red);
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
            if (combo.Template.FindName("PART_EditableTextBox", combo) is TextBox tb)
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
            SetStatus("UI_ERR_INVALID_INPUT_FIELDS", Brushes.Red);
            return;
        }

        TreeNodes.Clear();
        PrintPassportButton.IsEnabled = false;
        await RunForwardTraceabilityAsync(stockLotId.Value);
    }

    private async void RunBackward_Click(object sender, RoutedEventArgs e)
    {
        var stockLotId = ResolveSelectedLotId(ProductLotsComboBox, _allProductLots);
        if (!stockLotId.HasValue)
        {
            SetStatus("UI_ERR_INVALID_INPUT_FIELDS", Brushes.Red);
            return;
        }

        TreeNodes.Clear();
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
                var rootNode = new TraceTreeNode
                {
                    Icon = ClientConstants.Icons.RAW_MATERIAL,
                    Title = traceData.RawMaterialName,
                    PrefixDetails = $"{Get("TRACE_LABEL_RAW_LOT")}: {traceData.RawMaterialBatchNumber}"
                };

                foreach (var batch in traceData.Batches ?? [])
                {
                    var batchNode = BuildBatchNode(batch);

                    foreach (var outLot in batch.OutputProductLots ?? [])
                    {
                        var uom = ResolveUnit(outLot.UnitOfMeasure);
                        var lotNode = new TraceTreeNode
                        {
                            Icon = ClientConstants.Icons.FINISHED_PRODUCT,
                            Title = outLot.ProductName,
                            PrefixDetails = $"{Get("TRACE_LABEL_LOT")}: {outLot.BatchNumber} | {Get("TRACE_LABEL_STOCK_REMAIN")}: {outLot.CurrentStockQuantity:N2} {uom}"
                        };

                        if (outLot.AgingDaysTotal > 0 || !string.IsNullOrWhiteSpace(outLot.StorageChamberName))
                        {
                            var lossInfo = outLot.AgingLossPercentage > 0
                                ? $" | {Get("TRACE_LABEL_SHRINKAGE")}: {outLot.AgingLossPercentage:N2}%"
                                : string.Empty;

                            lotNode.Children.Add(new TraceTreeNode
                            {
                                Icon = ClientConstants.Icons.AGING_LOT,
                                Title = $"{Get("TRACE_LABEL_AGING")}: {outLot.StorageChamberName}",
                                PrefixDetails = $"{Get("TRACE_LABEL_DAYS_IN_CHAMBER")}: {outLot.AgingDaysTotal}{lossInfo}"
                            });
                        }

                        AppendCustomerNodes(lotNode, outLot.Customers, uom, null);
                        batchNode.Children.Add(lotNode);
                    }

                    rootNode.Children.Add(batchNode);
                }

                TreeNodes.Add(rootNode);
                PrintPassportButton.IsEnabled = true;
                SetStatus("UI_MSG_DATA_LOADED_SUCCESS", Brushes.Green);
            }
            else
            {
                SetStatus("TRACE_MSG_NOT_FOUND", Brushes.OrangeRed);
            }
        }
        catch (Exception ex)
        {
            SetStatusRaw($"{Get("UI_ERR_DATA_LOAD")}: {ex.Message}", Brushes.Red);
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

                var rootNode = new TraceTreeNode
                {
                    Icon = ClientConstants.Icons.FINISHED_PRODUCT,
                    Title = traceData.ProductName,
                    PrefixDetails = $"{Get("TRACE_LABEL_LOT")}: {traceData.ProductBatchNumber} | {Get("TRACE_LABEL_STOCK_REMAIN")}: {traceData.CurrentStockQuantity:N2} {uom}"
                };

                AppendCustomerNodes(rootNode, traceData.Customers, uom, traceData.CustomerName);

                TraceTreeNode parentForBatch = rootNode;

                bool hasRealAging = traceData.AgingDaysTotal > 0 ||
                    (!string.IsNullOrWhiteSpace(traceData.StorageChamberName)
                     && traceData.StorageChamberName != Get("TRACE_DEFAULT_CHAMBER_PLACEHOLDER"));

                if (hasRealAging)
                {
                    var agingLossInfo = traceData.AgingLossPercentage > 0
                        ? $" | {Get("TRACE_LABEL_SHRINKAGE")}: {traceData.AgingLossPercentage:N2}%"
                        : string.Empty;

                    var chamberSanitation = traceData.ChamberLastSanitationAt.HasValue
                        ? $" | Санитария камеры: {traceData.ChamberLastSanitationAt.Value.ToLocalTime():dd.MM.yyyy}"
                        : string.Empty;

                    var agingNode = new TraceTreeNode
                    {
                        Icon = ClientConstants.Icons.AGING_LOT,
                        Title = $"{Get("TRACE_LABEL_AGING")}: {traceData.StorageChamberName}",
                        PrefixDetails = $"{Get("TRACE_LABEL_DAYS_IN_CHAMBER")}: {traceData.AgingDaysTotal}{agingLossInfo}{chamberSanitation}"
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
                            Icon = ClientConstants.Icons.RAW_MATERIAL,
                            Title = ing.RawMaterialName,
                            PrefixDetails = $"{Get("TRACE_LABEL_LOT")}: {ing.BatchNumber} | {Get("TRACE_LABEL_CONSUMPTION")}: {ing.QuantityUsed:N2}{ingUom}" + (hasSupplier ? $" | {Get("TRACE_LABEL_SUPPLIER")}: " : string.Empty),
                            LinkText = hasSupplier ? ing.SupplierName : string.Empty,
                            LinkType = hasSupplier && ing.SupplierId.HasValue ? TraceLinkType.Supplier : TraceLinkType.None,
                            TargetId = ing.SupplierId ?? Guid.Empty
                        });
                    }

                    parentForBatch.Children.Add(batchNode);
                }

                TreeNodes.Add(rootNode);
                PrintPassportButton.IsEnabled = true;
                SetStatus("UI_MSG_DATA_LOADED_SUCCESS", Brushes.Green);
            }
            else
            {
                SetStatus("TRACE_MSG_NOT_FOUND", Brushes.OrangeRed);
            }
        }
        catch (Exception ex)
        {
            SetStatusRaw($"{Get("UI_ERR_DATA_LOAD")}: {ex.Message}", Brushes.Red);
        }
    }

    private static TraceTreeNode BuildBatchNode(TraceabilityProductionBatchDto batch)
    {
        var batchCode = !string.IsNullOrWhiteSpace(batch.BatchName)
            ? batch.BatchName
            : batch.ProductionBatchId.ToString()[..8].ToUpperInvariant();

        var sb = new StringBuilder();
        sb.Append($"{Get("TRACE_LABEL_STARTED_AT")}: {batch.StartedAt.ToLocalTime():dd.MM.yyyy HH:mm}");

        if (batch.OutputYieldPercentage > 0)
            sb.Append($" | {Get("TRACE_LABEL_YIELD")}: {batch.ActualOutputQuantity:N2} ({batch.OutputYieldPercentage:N1}% {Get("TRACE_LABEL_OF_PLAN")})");

        if (!string.IsNullOrWhiteSpace(batch.EquipmentName))
        {
            var sanStatus = batch.LastSanitationAt.HasValue
                ? $"✅ мойка {batch.LastSanitationAt.Value.ToLocalTime():dd.MM HH:mm}"
                : "⚠️ нет подтверждённой мойки до варки";
            sb.Append($" | Оборудование: {batch.EquipmentName} ({sanStatus})");
        }

        if (!string.IsNullOrWhiteSpace(batch.ResponsibleUserEmail))
            sb.Append($" | Технолог: {batch.ResponsibleUserEmail}");

        var node = new TraceTreeNode
        {
            Icon = ClientConstants.Icons.PRODUCTION_BATCH,
            Title = $"{Get("TRACE_LABEL_BATCH_COOK")} #{batchCode}",
            PrefixDetails = sb.ToString()
        };

        if (!string.IsNullOrWhiteSpace(batch.DiscardReason))
        {
            node.Children.Add(new TraceTreeNode
            {
                Icon = "🗑️",
                Title = "Брак / списание партии",
                PrefixDetails = batch.DiscardReason
            });
        }

        return node;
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
                    Icon = "🚚",
                    Title = Get("TRACE_LABEL_CUSTOMER"),
                    PrefixDetails = ": ",
                    LinkText = c.CustomerName,
                    LinkType = TraceLinkType.Customer,
                    TargetId = c.CustomerId,
                    SuffixDetails = c.QuantityShipped > 0 ? $" — отгружено {c.QuantityShipped:N2} {uom}" : string.Empty
                });
            }
            return;
        }

        var inStockText = !string.IsNullOrWhiteSpace(fallbackName) && fallbackName != Get("TRACE_DEFAULT_CUSTOMER_PLACEHOLDER")
            ? fallbackName
            : Get("TRACE_LABEL_IN_STOCK");

        parent.Children.Add(new TraceTreeNode
        {
            Icon = "📦",
            Title = Get("TRACE_LABEL_CUSTOMER"),
            PrefixDetails = $": {inStockText}"
        });
    }

    private static string ResolveUnit(string? uom)
    {
        if (!string.IsNullOrWhiteSpace(uom))
            return uom;

        var localized = Get("UI_UNIT_KG");
        return localized == "UI_UNIT_KG" ? "кг" : localized;
    }

    private void PrintPassport_Click(object sender, RoutedEventArgs e)
    {
        if (TreeNodes.Count == 0) return;

        var doc = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12,
            PagePadding = new Thickness(40)
        };

        doc.Blocks.Add(new Paragraph(new Run("ПАСПОРТ ПРОСЛЕЖИВАЕМОСТИ ПАРТИИ (CRAFTFLOW)"))
        {
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 4)
        });

        doc.Blocks.Add(new Paragraph(new Run($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}"))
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
            printDialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, "Паспорт партии CraftFlow");
        }
    }

    private static void AppendNodeToDocument(FlowDocument doc, TraceTreeNode node, int level)
    {
        var p = new Paragraph
        {
            Margin = new Thickness(level * 20, 3, 0, 3)
        };

        p.Inlines.Add(new Run($"{node.Icon} {node.Title} ") { FontWeight = FontWeights.Bold });
        p.Inlines.Add(new Run($"{node.PrefixDetails}{node.LinkText}{node.SuffixDetails}"));
        doc.Blocks.Add(p);

        foreach (var child in node.Children)
            AppendNodeToDocument(doc, child, level + 1);
    }

    private void EntityLink_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Hyperlink link && link.DataContext is TraceTreeNode node)
        {
            string entityType = node.LinkType == TraceLinkType.Customer ? Get("UI_ENTITY_CUSTOMER") : Get("UI_ENTITY_SUPPLIER");
            var msgFormat = Get("TRACE_MSG_CARD_IN_DEVELOPMENT_FMT");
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