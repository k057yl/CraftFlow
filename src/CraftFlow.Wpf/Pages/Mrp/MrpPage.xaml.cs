using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.MRP;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CraftFlow.Wpf.Pages.Mrp;

public sealed record MrpManualPlanRow(
    Guid RowId,
    Guid RecipeId,
    string RecipeName,
    decimal Quantity
);

public sealed class MrpRequirementRow : INotifyPropertyChanged
{
    private decimal _shortageQuantity;
    private Guid? _selectedSupplierId;
    private decimal _unitPrice;

    public Guid RawMaterialId { get; init; }
    public string RawMaterialName { get; init; } = string.Empty;
    public string UnitCode { get; init; } = string.Empty;
    public decimal TotalRequiredQuantity { get; init; }
    public decimal CurrentStockQuantity { get; init; }
    public decimal OnOrderQuantity { get; init; }

    public decimal ShortageQuantity
    {
        get => _shortageQuantity;
        set
        {
            if (_shortageQuantity != value)
            {
                _shortageQuantity = value;
                OnPropertyChanged();
            }
        }
    }

    public Guid? SelectedSupplierId
    {
        get => _selectedSupplierId;
        set
        {
            if (_selectedSupplierId != value)
            {
                _selectedSupplierId = value;
                OnPropertyChanged();
            }
        }
    }

    public decimal UnitPrice
    {
        get => _unitPrice;
        set
        {
            if (_unitPrice != value)
            {
                _unitPrice = value;
                OnPropertyChanged();
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public partial class MrpPage : Page
{
    private const string ACTIVE_RECIPES_QUERY = $"{ApiEndpoints.Catalog.RECIPES}?includeArchived=false";

    private const string RES_SUCCESS_BRUSH = "SuccessBrush";
    private const string RES_WARNING_BRUSH = "WarningBrush";
    private const string RES_DANGER_BRUSH = "DangerBrush";

    private const int DEFAULT_LOOKBACK_DAYS = 7;
    private const int DEFAULT_HORIZON_DAYS = 14;

    public ObservableCollection<ProductDemandSummaryDto> ProductDemands { get; } = [];
    public ObservableCollection<MrpRequirementRow> SummaryRequirements { get; } = [];
    public ObservableCollection<LookupItem> Suppliers { get; } = [];
    public ObservableCollection<LookupItem> Warehouses { get; } = [];
    public ObservableCollection<LookupItem> Recipes { get; } = [];
    public ObservableCollection<MrpManualPlanRow> ManualPlans { get; } = [];

    private bool _isInitialLoading = true;

    public MrpPage()
    {
        InitializeComponent();

        ProductDemandsDataGrid.ItemsSource = ProductDemands;
        MrpSummaryDataGrid.ItemsSource = SummaryRequirements;
        ManualPlansDataGrid.ItemsSource = ManualPlans;

        SupplierComboBox.ItemsSource = Suppliers;
        WarehouseComboBox.ItemsSource = Warehouses;
        PlanBatchRecipeComboBox.ItemsSource = Recipes;

        Loaded += MrpPage_Loaded;
    }

    private static Brush GetThemeBrush(string key, Brush fallback) =>
        Application.Current.TryFindResource(key) as Brush ?? fallback;

    private async void MrpPage_Loaded(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.PROCUREMENT_VIEW) &&
            !PermissionService.Instance.HasPermission(AppPermission.PRODUCTION_VIEW))
        {
            SetStatus("MRP_ERR_ACCESS_DENIED", GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            return;
        }

        FilterFromDatePicker.SelectedDate = DateTime.Today.AddDays(-DEFAULT_LOOKBACK_DAYS);
        FilterToDatePicker.SelectedDate = DateTime.Today.AddDays(DEFAULT_HORIZON_DAYS);

        await LoadLookupsAsync();
        _isInitialLoading = false;
        await CalculateMrpOnFlyAsync();
    }

    private async Task LoadLookupsAsync()
    {
        try
        {
            if (PermissionService.Instance.HasPermission(AppPermission.SUPPLIERS_MANAGE) ||
                PermissionService.Instance.HasPermission(AppPermission.PROCUREMENT_VIEW))
            {
                var suppliers = await ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.Purchasing.SUPPLIERS);
                Suppliers.Clear();
                Suppliers.Add(new LookupItem(Guid.Empty, LocalizationService.Get("MRP_OPTION_NO_SUPPLIER")));
                suppliers?.ForEach(s => Suppliers.Add(new LookupItem(s.Id, s.Name)));
            }

            var warehouses = await ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.Inventory.WAREHOUSES);
            Warehouses.Clear();
            warehouses?.ForEach(w => Warehouses.Add(new LookupItem(w.Id, w.Name)));

            var recipes = await ApiService.Instance.GetAsync<List<LookupDto>>(ACTIVE_RECIPES_QUERY);
            Recipes.Clear();
            recipes?.ForEach(r => Recipes.Add(new LookupItem(r.Id, r.Name)));

            if (SupplierComboBox.SelectedIndex < 0 && Suppliers.Count > 0) SupplierComboBox.SelectedIndex = 0;
            if (WarehouseComboBox.SelectedIndex < 0 && Warehouses.Count > 0) WarehouseComboBox.SelectedIndex = 0;
            if (PlanBatchRecipeComboBox.SelectedIndex < 0 && Recipes.Count > 0) PlanBatchRecipeComboBox.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            SetStatusRaw(ex.Message, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
        }
    }

    private async void ApplyFilter_Click(object sender, RoutedEventArgs e)
    {
        if (!_isInitialLoading && IsLoaded)
        {
            await CalculateMrpOnFlyAsync();
        }
    }

    private async void CalculationOption_Changed(object sender, RoutedEventArgs e)
    {
        if (!_isInitialLoading && IsLoaded)
        {
            await CalculateMrpOnFlyAsync();
        }
    }

    private async void AddManualPlan_Click(object sender, RoutedEventArgs e)
    {
        if (PlanBatchRecipeComboBox.SelectedItem is not LookupItem recipe ||
            !TryParseDecimal(PlanBatchQuantityTextBox.Text, out var qty) || qty <= 0m)
        {
            SetStatus("MRP_ERR_INVALID_INPUT_FIELDS", GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            return;
        }

        ManualPlans.Add(new MrpManualPlanRow(Guid.NewGuid(), recipe.Id, recipe.Name, qty));
        await CalculateMrpOnFlyAsync();
    }

    private async void RemoveManualPlan_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Guid rowId }) return;

        var row = ManualPlans.FirstOrDefault(x => x.RowId == rowId);
        if (row == null) return;

        ManualPlans.Remove(row);
        await CalculateMrpOnFlyAsync();
    }

    private async Task CalculateMrpOnFlyAsync()
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.PROCUREMENT_VIEW)) return;

        try
        {
            DateTime? fromUtc = FilterFromDatePicker.SelectedDate.HasValue
                ? DateTime.SpecifyKind(FilterFromDatePicker.SelectedDate.Value.Date, DateTimeKind.Local).ToUniversalTime()
                : null;

            DateTime? toUtc = FilterToDatePicker.SelectedDate.HasValue
                ? DateTime.SpecifyKind(FilterToDatePicker.SelectedDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Local).ToUniversalTime()
                : null;

            var manualItems = ManualPlans
                .Select(m => new MrpManualPlanItemDto(m.RecipeId, m.Quantity))
                .ToList();

            var request = new CalculateMrpRequestDto(
                IncludeCustomerOrders: IncludeOrdersCheckBox.IsChecked == true,
                OrdersFromUtc: fromUtc,
                OrdersToUtc: toUtc,
                ManualPlans: manualItems);

            var result = await ApiService.Instance.GetMrpRequirementsAsync(request);

            ProductDemands.Clear();
            SummaryRequirements.Clear();

            if (result.IsSuccess && result.Value != null)
            {
                foreach (var demand in result.Value.ProductDemands)
                {
                    ProductDemands.Add(demand);
                }

                var fallbackSupplierId = SupplierComboBox.SelectedValue is Guid fbId && fbId != Guid.Empty
                    ? fbId
                    : Guid.Empty;

                foreach (var req in result.Value.SummaryRequirements)
                {
                    var resolvedSupplier = req.SuggestedSupplierId.HasValue && Suppliers.Any(s => s.Id == req.SuggestedSupplierId.Value)
                        ? req.SuggestedSupplierId.Value
                        : fallbackSupplierId;

                    SummaryRequirements.Add(new MrpRequirementRow
                    {
                        RawMaterialId = req.RawMaterialId,
                        RawMaterialName = req.RawMaterialName,
                        UnitCode = req.UnitCode,
                        TotalRequiredQuantity = req.TotalRequiredQuantity,
                        CurrentStockQuantity = req.CurrentStockQuantity,
                        OnOrderQuantity = req.OnOrderQuantity,
                        ShortageQuantity = req.ShortageQuantity,
                        SelectedSupplierId = resolvedSupplier,
                        UnitPrice = req.SuggestedUnitPrice
                    });
                }

                SetStatus("MRP_MSG_DATA_LOADED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
            }
            else
            {
                SetStatusRaw(result.Error.Code, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            }
        }
        catch (Exception ex)
        {
            SetStatusRaw(ex.Message, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
        }
    }

    private async void CreatePurchaseOrder_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.PROCUREMENT_RECEIVE))
        {
            SetStatus("MRP_ERR_ACCESS_DENIED_PURCHASE", GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            return;
        }

        if (WarehouseComboBox.SelectedValue is not Guid warehouseId || warehouseId == Guid.Empty)
        {
            SetStatus("MRP_ERR_INVALID_INPUT_FIELDS", GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            return;
        }

        var fallbackSupplierId = SupplierComboBox.SelectedValue is Guid fbId && fbId != Guid.Empty
            ? fbId
            : Guid.Empty;

        var rowsToOrder = SummaryRequirements
            .Where(r => r.ShortageQuantity > 0m)
            .ToList();

        if (rowsToOrder.Count == 0)
        {
            SetStatus("MRP_MSG_NO_SHORTAGE", GetThemeBrush(RES_WARNING_BRUSH, Brushes.Orange));
            return;
        }

        var unresolved = rowsToOrder
            .Where(r => (!r.SelectedSupplierId.HasValue || r.SelectedSupplierId.Value == Guid.Empty) && fallbackSupplierId == Guid.Empty)
            .Select(r => r.RawMaterialName)
            .ToList();

        if (unresolved.Count > 0)
        {
            var template = LocalizationService.Get("MRP_ERR_SUPPLIER_NOT_SELECTED_FMT");
            SetStatusRaw(string.Format(template, string.Join(", ", unresolved)), GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
            return;
        }

        var groupedOrders = rowsToOrder
            .GroupBy(r => r.SelectedSupplierId.HasValue && r.SelectedSupplierId.Value != Guid.Empty
                ? r.SelectedSupplierId.Value
                : fallbackSupplierId)
            .Select(g => new MrpSupplierOrderGroupDto(
                SupplierId: g.Key,
                Items: g.Select(x => new MrpPurchaseItemRequestDto(x.RawMaterialId, x.ShortageQuantity, x.UnitPrice)).ToList()))
            .ToList();

        var command = new CreateProcurementFromMrpCommand(warehouseId, groupedOrders);
        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Mrp.CREATE_PURCHASE_ORDER, command);

        if (isSuccess)
        {
            var successTemplate = LocalizationService.Get("MRP_ORDERS_CREATED_COUNT_FMT");
            SetStatusRaw(string.Format(successTemplate, contentOrError), GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
            await CalculateMrpOnFlyAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
        }
    }

    private static bool TryParseDecimal(string text, out decimal result)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            result = 0m;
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