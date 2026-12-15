using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Analytics.Dashboard;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.Wpf.Pages.CheeseMaking;
using CraftFlow.Wpf.Pages.ProductionSettings;
using CraftFlow.Wpf.Pages.WarehouseAndSuppliers;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CraftFlow.Wpf.Pages.Dashboard;

public sealed class TopProductSalesRow
{
    public string ProductName { get; init; } = string.Empty;
    public string QuantityDisplay { get; init; } = string.Empty;
    public string RevenueDisplay { get; init; } = string.Empty;
}

public sealed class DashboardAttentionRow
{
    public string CategoryDisplay { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string DateDisplay { get; init; } = string.Empty;
    public bool IsOverdue { get; init; }
}

public partial class DashboardPage : Page
{
    private const int DEFAULT_LOOKBACK_DAYS = 30;
    private const string QUERY_DATE_FORMAT = "yyyy-MM-dd";
    private const string DISPLAY_DATE_FORMAT = "dd.MM.yyyy";
    private const string CURRENCY_FORMAT = "${0:N2}";
    private const string QUANTITY_FORMAT = "N2";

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

    private void ExpiringLotsCard_Click(object sender, MouseButtonEventArgs e)
    {
        var ps = PermissionService.Instance;
        if (ps.HasPermission(AppPermission.PROCUREMENT_VIEW) || ps.HasPermission(AppPermission.SUPPLIERS_MANAGE))
        {
            NavigationService?.Navigate(new WarehouseAndSuppliersPage());
        }
    }

    private void OverdueSanitationCard_Click(object sender, MouseButtonEventArgs e)
    {
        var ps = PermissionService.Instance;
        if (ps.HasPermission(AppPermission.RECIPES_MANAGE) || ps.HasPermission(AppPermission.RAW_MATERIALS_MANAGE))
        {
            NavigationService?.Navigate(new ProductionSettingsPage());
        }
    }

    private void ReadyAgingLotsCard_Click(object sender, MouseButtonEventArgs e)
    {
        var ps = PermissionService.Instance;
        if (ps.HasPermission(AppPermission.PRODUCTION_VIEW) || ps.HasPermission(AppPermission.PRODUCTION_EXECUTE))
        {
            NavigationService?.Navigate(new CheeseMakingPage());
        }
    }

    private void PendingProcurementsCard_Click(object sender, MouseButtonEventArgs e)
    {
        var ps = PermissionService.Instance;
        if (ps.HasPermission(AppPermission.PROCUREMENT_VIEW) || ps.HasPermission(AppPermission.SUPPLIERS_MANAGE))
        {
            NavigationService?.Navigate(new WarehouseAndSuppliersPage());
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

        // Продажи
        TotalRevenueTextBlock.Text = string.Format(CultureInfo.CurrentCulture, CURRENCY_FORMAT, summary.TotalSalesRevenue);
        SalesOrdersCountTextBlock.Text = summary.SalesOrdersCount.ToString();
        AvgOrderValueTextBlock.Text = string.Format(CultureInfo.CurrentCulture, CURRENCY_FORMAT, summary.AverageOrderValue);
        TotalDiscountsTextBlock.Text = string.Format(CultureInfo.CurrentCulture, CURRENCY_FORMAT, summary.TotalDiscountsGiven);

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
                CategoryDisplay = LocalizationService.Get(item.CategoryKey),
                Title = item.Title,
                DateDisplay = item.DueDate.ToLocalTime().ToString(DISPLAY_DATE_FORMAT, CultureInfo.CurrentCulture),
                IsOverdue = item.IsOverdue
            });
        }
    }
}