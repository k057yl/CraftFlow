using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Analytics.Dashboard;
using CraftFlow.SharedKernel.Dtos.Traceability;
using CraftFlow.SharedKernel.Enums.Analytics;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Enums.Traceability;
using CraftFlow.Wpf.Pages.CheeseMaking;
using CraftFlow.Wpf.Pages.Fermentation;
using CraftFlow.Wpf.Pages.ProductionSettings;
using CraftFlow.Wpf.Pages.Sales;
using CraftFlow.Wpf.Pages.Traceability;
using CraftFlow.Wpf.Pages.WarehouseAndSuppliers;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace CraftFlow.Wpf.Pages.Dashboard;

public sealed class TopProductSalesRow
{
    public string ProductName { get; init; } = string.Empty;
    public string QuantityDisplay { get; init; } = string.Empty;
    public string RevenueDisplay { get; init; } = string.Empty;
}

public sealed class DashboardAttentionRow
{
    public DashboardAttentionCategory Category { get; init; }
    public string CategoryDisplay { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string DateDisplay { get; init; } = string.Empty;
    public bool IsOverdue { get; init; }
    public Guid? EntityId { get; init; }
}

public partial class DashboardPage : Page
{
    private const int SHORT_LOOKBACK_DAYS = 7;
    private const int DEFAULT_LOOKBACK_DAYS = 30;
    private const int FIRST_DAY_OF_MONTH = 1;

    private const string QUERY_DATE_FORMAT = "yyyy-MM-dd";
    private const string DISPLAY_DATE_FORMAT = "dd.MM.yyyy";
    private const string CURRENCY_FORMAT = "${0:N2}";
    private const string QUANTITY_FORMAT = "N2";
    private const string POSITIVE_DELTA_FORMAT = "+{0:0.#}%";
    private const string NEGATIVE_DELTA_FORMAT = "{0:0.#}%";

    private const string RES_SUCCESS_BRUSH = "SuccessBrush";
    private const string RES_DANGER_BRUSH = "DangerBrush";

    public ObservableCollection<TopProductSalesRow> TopProducts { get; } = [];
    public ObservableCollection<DashboardAttentionRow> AttentionItems { get; } = [];

    public DashboardPage(DashboardSummaryDto? initialSummary = null)
    {
        InitializeComponent();

        TopProductsDataGrid.ItemsSource = TopProducts;
        AttentionItemsDataGrid.ItemsSource = AttentionItems;

        FromDatePicker.SelectedDate = DateTime.Now.AddDays(-DEFAULT_LOOKBACK_DAYS);
        ToDatePicker.SelectedDate = DateTime.Now;

        if (!PermissionService.Instance.HasPermission(AppPermission.DASHBOARD_VIEW))
        {
            return;
        }

        if (initialSummary != null)
        {
            BindData(initialSummary);
        }
        else
        {
            Loaded += async (_, _) => await LoadDashboardAsync();
        }
    }

    private async void RefreshDashboard_Click(object sender, RoutedEventArgs e)
    {
        await LoadDashboardAsync();
    }

    private async void Period7Days_Click(object sender, RoutedEventArgs e)
    {
        FromDatePicker.SelectedDate = DateTime.Now.AddDays(-SHORT_LOOKBACK_DAYS);
        ToDatePicker.SelectedDate = DateTime.Now;
        await LoadDashboardAsync();
    }

    private async void Period30Days_Click(object sender, RoutedEventArgs e)
    {
        FromDatePicker.SelectedDate = DateTime.Now.AddDays(-DEFAULT_LOOKBACK_DAYS);
        ToDatePicker.SelectedDate = DateTime.Now;
        await LoadDashboardAsync();
    }

    private async void PeriodCurrentMonth_Click(object sender, RoutedEventArgs e)
    {
        var today = DateTime.Now;
        FromDatePicker.SelectedDate = new DateTime(today.Year, today.Month, FIRST_DAY_OF_MONTH);
        ToDatePicker.SelectedDate = today;
        await LoadDashboardAsync();
    }

    private void ExpiringLotsCard_Click(object sender, MouseButtonEventArgs e) => NavigateToWarehouse();
    private void PendingProcurementsCard_Click(object sender, MouseButtonEventArgs e) => NavigateToWarehouse();
    private void NavigateToWarehouse_Click(object sender, MouseButtonEventArgs e) => NavigateToWarehouse();

    private void OverdueSanitationCard_Click(object sender, MouseButtonEventArgs e) => NavigateToProductionSettings();
    private void NavigateToProductionSettings_Click(object sender, MouseButtonEventArgs e) => NavigateToProductionSettings();

    private void ReadyAgingLotsCard_Click(object sender, MouseButtonEventArgs e) => NavigateToCheeseMaking();
    private void NavigateToCheeseMaking_Click(object sender, MouseButtonEventArgs e) => NavigateToCheeseMaking();

    private void NavigateToFermentation_Click(object sender, MouseButtonEventArgs e) => NavigateToFermentation();
    private void NavigateToCompletedBatches_Click(object sender, MouseButtonEventArgs e) => NavigateToTraceability(ProductionBatchOutcome.COMPLETED);
    private void NavigateToDiscardedBatches_Click(object sender, MouseButtonEventArgs e) => NavigateToTraceability(ProductionBatchOutcome.DISCARDED);
    private void NavigateToSales_Click(object sender, MouseButtonEventArgs e) => NavigateToSales();

    private void TopProductsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (TopProductsDataGrid.SelectedItem is TopProductSalesRow)
        {
            NavigateToSales();
        }
    }

    private void AttentionItemsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (AttentionItemsDataGrid.SelectedItem is not DashboardAttentionRow row) return;

        switch (row.Category)
        {
            case DashboardAttentionCategory.EXPIRING_STOCK:
                NavigateToWarehouse();
                break;
            case DashboardAttentionCategory.SANITATION_DUE:
                NavigateToProductionSettings();
                break;
            case DashboardAttentionCategory.AGING_READY:
                NavigateToCheeseMaking();
                break;
        }
    }

    private void NavigateToWarehouse()
    {
        var ps = PermissionService.Instance;
        if (ps.HasPermission(AppPermission.PROCUREMENT_VIEW) || ps.HasPermission(AppPermission.SUPPLIERS_MANAGE))
        {
            NavigationService?.Navigate(new WarehouseAndSuppliersPage());
        }
    }

    private void NavigateToProductionSettings()
    {
        var ps = PermissionService.Instance;
        if (ps.HasPermission(AppPermission.RECIPES_MANAGE) || ps.HasPermission(AppPermission.RAW_MATERIALS_MANAGE))
        {
            NavigationService?.Navigate(new ProductionSettingsPage());
        }
    }

    private void NavigateToCheeseMaking()
    {
        var ps = PermissionService.Instance;
        if (ps.HasPermission(AppPermission.PRODUCTION_VIEW) || ps.HasPermission(AppPermission.PRODUCTION_EXECUTE))
        {
            NavigationService?.Navigate(new CheeseMakingPage());
        }
    }

    private void NavigateToFermentation()
    {
        var ps = PermissionService.Instance;
        if (ps.HasPermission(AppPermission.PRODUCTION_VIEW) || ps.HasPermission(AppPermission.PRODUCTION_EXECUTE))
        {
            NavigationService?.Navigate(new FermentationPage());
        }
    }

    private void NavigateToTraceability(ProductionBatchOutcome? outcome = null)
    {
        var ps = PermissionService.Instance;
        if (ps.HasPermission(AppPermission.PRODUCTION_VIEW) || ps.HasPermission(AppPermission.PRODUCTION_EXECUTE))
        {
            var preset = outcome.HasValue
                ? new BatchHistoryNavigationPreset(outcome, FromDatePicker.SelectedDate, ToDatePicker.SelectedDate)
                : null;

            NavigationService?.Navigate(new TraceabilityPage(preset));
        }
    }

    private void NavigateToSales()
    {
        var ps = PermissionService.Instance;
        if (ps.HasPermission(AppPermission.SALES_VIEW) || ps.HasPermission(AppPermission.SALES_MANAGE))
        {
            NavigationService?.Navigate(new SalesPage());
        }
    }

    private async Task LoadDashboardAsync()
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.DASHBOARD_VIEW)) return;

        var fromDate = FromDatePicker.SelectedDate?.ToString(QUERY_DATE_FORMAT, CultureInfo.InvariantCulture);
        var toDate = ToDatePicker.SelectedDate?.ToString(QUERY_DATE_FORMAT, CultureInfo.InvariantCulture);

        var url = $"{ApiEndpoints.Analytics.DASHBOARD}?fromDate={fromDate}&toDate={toDate}";

        var summary = await ApiService.Instance.GetAsync<DashboardSummaryDto>(url);
        if (summary != null)
        {
            BindData(summary);
        }
    }

    private void BindData(DashboardSummaryDto summary)
    {
        // Алармы
        ExpiringLotsTextBlock.Text = summary.ExpiringStockLotsCount.ToString();
        OverdueSanitationTextBlock.Text = summary.OverdueSanitationTasksCount.ToString();
        ReadyAgingLotsTextBlock.Text = summary.ReadyForReleaseAgingLotsCount.ToString();
        PendingProcurementsTextBlock.Text = summary.PendingProcurementsCount.ToString();

        // Продажи и динамика
        TotalRevenueTextBlock.Text = string.Format(CultureInfo.CurrentCulture, CURRENCY_FORMAT, summary.TotalSalesRevenue);
        SalesOrdersCountTextBlock.Text = summary.SalesOrdersCount.ToString();
        AvgOrderValueTextBlock.Text = string.Format(CultureInfo.CurrentCulture, CURRENCY_FORMAT, summary.AverageOrderValue);
        TotalDiscountsTextBlock.Text = string.Format(CultureInfo.CurrentCulture, CURRENCY_FORMAT, summary.TotalDiscountsGiven);

        BindDeltaIndicator(RevenueDeltaTextBlock, summary.RevenueDeltaPercentage);
        BindDeltaIndicator(OrdersDeltaTextBlock, summary.OrdersDeltaPercentage);

        // Производство
        ActiveCheeseTextBlock.Text = summary.ActiveCheeseBatchesCount.ToString();
        ActiveFermTextBlock.Text = summary.ActiveFermentationBatchesCount.ToString();
        ActiveAgingTextBlock.Text = summary.ActiveAgingLotsCount.ToString();
        CompletedBatchesTextBlock.Text = summary.CompletedBatchesInPeriodCount.ToString();
        DiscardedBatchesTextBlock.Text = summary.DiscardedBatchesInPeriodCount.ToString();

        // Склад и справочники
        RawLotsCountTextBlock.Text = summary.RawMaterialLotsCount.ToString();
        FinishedLotsCountTextBlock.Text = summary.FinishedProductLotsCount.ToString();
        ProductsCountTextBlock.Text = $"{summary.TotalProducts} / {summary.TotalRecipes}";
        CustomersCountTextBlock.Text = summary.TotalCustomers.ToString();

        // Топ продаж
        TopProducts.Clear();
        foreach (var item in summary.TopSellingProducts)
        {
            TopProducts.Add(new TopProductSalesRow
            {
                ProductName = item.ProductName,
                QuantityDisplay = item.TotalQuantitySold.ToString(QUANTITY_FORMAT, CultureInfo.CurrentCulture),
                RevenueDisplay = string.Format(CultureInfo.CurrentCulture, CURRENCY_FORMAT, item.TotalRevenue)
            });
        }

        // Требует внимания
        AttentionItems.Clear();
        foreach (var item in summary.AttentionItems)
        {
            AttentionItems.Add(new DashboardAttentionRow
            {
                Category = item.Category,
                CategoryDisplay = LocalizationService.Get(item.CategoryKey),
                Title = item.Title,
                DateDisplay = item.DueDate.ToLocalTime().ToString(DISPLAY_DATE_FORMAT, CultureInfo.CurrentCulture),
                IsOverdue = item.IsOverdue,
                EntityId = item.EntityId
            });
        }
    }

    private static void BindDeltaIndicator(TextBlock target, decimal? deltaPercentage)
    {
        if (!deltaPercentage.HasValue)
        {
            target.Visibility = Visibility.Collapsed;
            return;
        }

        var value = deltaPercentage.Value;
        target.Text = value >= 0m
            ? string.Format(CultureInfo.CurrentCulture, POSITIVE_DELTA_FORMAT, value)
            : string.Format(CultureInfo.CurrentCulture, NEGATIVE_DELTA_FORMAT, value);

        var brushKey = value >= 0m ? RES_SUCCESS_BRUSH : RES_DANGER_BRUSH;
        var fallback = value >= 0m ? Brushes.SeaGreen : Brushes.IndianRed;
        target.Foreground = Application.Current.TryFindResource(brushKey) as Brush ?? fallback;
        target.Visibility = Visibility.Visible;
    }
}