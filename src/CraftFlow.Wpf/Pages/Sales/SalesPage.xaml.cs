using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Dtos.Sales;
using CraftFlow.SharedKernel.Enums.Common;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Enums.Sales;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Models.Sales;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Sales;

public sealed record PreOrderProductLookup(
    Guid Id,
    string Name,
    string UnitCode,
    string DisplayName
);

public sealed record PreOrderDraftRow(
    Guid ProductId,
    string ProductName,
    string UnitCode,
    decimal Quantity,
    decimal UnitPrice
)
{
    public string QuantityDisplay => $"{Quantity:0.##} {UnitCode}";
}

public sealed record PreOrderViewRow(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    Guid WarehouseId,
    string DeliveryDateDisplay,
    string ItemsSummary,
    decimal TotalAmount,
    List<PreOrderItemDto> Items
);

public partial class SalesPage : Page
{
    private sealed record EnumOption<T>(T Value, string Name) where T : struct, Enum;

    public ObservableCollection<CustomerDto> Customers { get; } = [];
    public ObservableCollection<LookupItem> Warehouses { get; } = [];
    public ObservableCollection<SalesStockLotViewItem> AvailableLots { get; } = [];
    public ObservableCollection<InvoiceItemRow> InvoiceItems { get; } = [];

    public ObservableCollection<PreOrderProductLookup> PreOrderProducts { get; } = [];
    public ObservableCollection<PreOrderDraftRow> PreOrderDraftItems { get; } = [];
    public ObservableCollection<PreOrderViewRow> ActivePreOrders { get; } = [];

    private const decimal DEFAULT_MARKUP_MULTIPLIER = 1.40m;
    private const decimal FALLBACK_SELLING_PRICE = 450.00m;
    private const int DEFAULT_PREORDER_LEAD_DAYS = 2;

    private const string EMPTY_PLACEHOLDER = "—";
    private const string DEFAULT_ZERO_TEXT = "0";
    private const string DEFAULT_ONE_TEXT = "1";
    private const string DISCOUNT_NUMBER_FORMAT = "0.##";
    private const string DECIMAL_NUMBER_FORMAT = "F2";
    private const string DATE_FORMAT = "dd.MM.yyyy";
    private const string DATETIME_FORMAT = "dd.MM.yyyy HH:mm";
    private const string STOCK_LOT_DETAILS_ENDPOINT_FMT = "api/sales/stock-lots/{0}/details";

    private const string RES_DANGER_BRUSH = "DangerBrush";
    private const string RES_WARNING_BRUSH = "WarningBrush";

    private const string KEY_DATA_LOADED_SUCCESS = "UI_MSG_DATA_LOADED_SUCCESS";
    private const string KEY_DATA_LOAD_ERROR = "UI_MSG_DATA_LOAD_ERROR";
    private const string KEY_INVALID_INPUT_FIELDS = "UI_MSG_INVALID_INPUT_FIELDS";
    private const string KEY_SAVE_CHANGES = "UI_BTN_SAVE_CHANGES";

    private const string KEY_UNIT_PCS = "SALES_UNIT_PCS";
    private const string KEY_DISCOUNT_PREVIEW_FMT = "SALES_DISCOUNT_PREVIEW_FMT";
    private const string KEY_WARN_BELOW_COST = "SALES_WARN_BELOW_COST";
    private const string KEY_WARN_MANUAL_OVERRIDE = "SALES_WARN_MANUAL_OVERRIDE";

    private const string KEY_ERR_PERMISSION_CUSTOMERS = "SALES_ERR_PERMISSION_CUSTOMERS_MANAGE_REQUIRED";
    private const string KEY_MSG_CUSTOMER_UPDATED = "SALES_MSG_CUSTOMER_UPDATED_SUCCESS";
    private const string KEY_MSG_CUSTOMER_CREATED = "SALES_MSG_CUSTOMER_CREATED_SUCCESS";
    private const string KEY_HEADER_CUSTOMER_EDIT = "SALES_HEADER_CUSTOMER_EDIT";
    private const string KEY_GROUP_REGISTER_CUSTOMER = "SALES_GROUP_REGISTER_CUSTOMER";
    private const string KEY_BTN_CREATE_CUSTOMER = "SALES_BTN_CREATE_CUSTOMER";

    private const string KEY_TIER_LOW = "SALES_TIER_LOW";
    private const string KEY_TIER_STANDARD = "SALES_TIER_STANDARD";
    private const string KEY_TIER_VIP = "SALES_TIER_VIP";
    private const string KEY_TIER_CRITICAL = "SALES_TIER_CRITICAL";

    private const string KEY_CHANNEL_RETAIL = "SALES_CHANNEL_RETAIL";
    private const string KEY_CHANNEL_HORECA = "SALES_CHANNEL_HORECA";
    private const string KEY_CHANNEL_WHOLESALE = "SALES_CHANNEL_WHOLESALE";

    private const string KEY_PAYMENT_PREPAID = "SALES_PAYMENT_PREPAID";
    private const string KEY_PAYMENT_ON_DELIVERY = "SALES_PAYMENT_ON_DELIVERY";
    private const string KEY_PAYMENT_POSTPAID = "SALES_PAYMENT_POSTPAID";

    private const string KEY_ERR_INVALID_SHIP_QTY_FMT = "SALES_ERR_INVALID_SHIP_QTY_FMT";
    private const string KEY_MSG_ORDER_SHIPPED_FMT = "SALES_MSG_ORDER_SHIPPED_SUCCESS_FMT";

    private const string KEY_MSG_PREORDER_CREATED = "SALES_MSG_PREORDER_CREATED";
    private const string KEY_MSG_PREORDER_CANCELLED = "SALES_MSG_PREORDER_CANCELLED";

    private const string KEY_SELECT_CUSTOMER = "SALES_LABEL_SELECT_CUSTOMER";
    private const string KEY_DELIVERY_ADDRESS = "SALES_CUSTOMER_DELIVERY_ADDRESS";
    private const string KEY_TOTAL_ORDER_SUM = "SALES_LABEL_TOTAL_ORDER_SUM";
    private const string KEY_PRINT_DOC_TITLE = "SALES_PRINT_DOC_TITLE";
    private const string KEY_PRINT_HEADER_FMT = "SALES_PRINT_HEADER_FMT";
    private const string KEY_PRINT_DATE = "SALES_PRINT_DATE";
    private const string KEY_PRINT_COL_PRODUCT = "SALES_PRINT_COL_PRODUCT";
    private const string KEY_PRINT_COL_QTY = "SALES_PRINT_COL_QTY";
    private const string KEY_PRINT_COL_PRICE = "SALES_PRINT_COL_PRICE";
    private const string KEY_PRINT_COL_DISCOUNT = "SALES_PRINT_COL_DISCOUNT";
    private const string KEY_COL_TOTAL_SUM = "SALES_COL_TOTAL_SUM";
    private const string KEY_PRINT_OVERRIDE_NOTE_FMT = "SALES_PRINT_OVERRIDE_NOTE_FMT";

    private const string SELLABLE_STOCK_LOTS_ENDPOINT_FMT = "{0}?warehouseId={1}&onlySellableProducts=true";

    private bool _isInitializing = true;
    private Guid? _editingCustomerId;
    private Guid? _fulfillingPreOrderId;

    public SalesPage() : this(null)
    {
    }

    public SalesPage(object? dummy = null)
    {
        InitializeComponent();

        OrderCustomerComboBox.ItemsSource = Customers;
        OrderWarehouseComboBox.ItemsSource = Warehouses;
        CustomersDataGrid.ItemsSource = Customers;
        AvailableLotsDataGrid.ItemsSource = AvailableLots;
        InvoiceItemsDataGrid.ItemsSource = InvoiceItems;

        PreOrderCustomerComboBox.ItemsSource = Customers;
        PreOrderWarehouseComboBox.ItemsSource = Warehouses;
        PreOrderProductComboBox.ItemsSource = PreOrderProducts;
        PreOrderDraftItemsDataGrid.ItemsSource = PreOrderDraftItems;
        ActivePreOrdersDataGrid.ItemsSource = ActivePreOrders;

        InitializeCustomerClassificationLookups();

        InvoiceItems.CollectionChanged += (s, e) => RecalculateOrderTotals();
        DiscountsViewControl.StatusUpdated += SetStatusRaw;

        Loaded += async (s, e) => await LoadDataAsync();
    }

    private void InitializeCustomerClassificationLookups()
    {
        CustomerTierComboBox.ItemsSource = new List<EnumOption<CustomerTier>>
        {
            new(CustomerTier.LOW, Get(KEY_TIER_LOW)),
            new(CustomerTier.STANDARD, Get(KEY_TIER_STANDARD)),
            new(CustomerTier.VIP, Get(KEY_TIER_VIP)),
            new(CustomerTier.CRITICAL, Get(KEY_TIER_CRITICAL))
        };
        CustomerTierComboBox.SelectedValue = CustomerTier.STANDARD;

        CustomerChannelComboBox.ItemsSource = new List<EnumOption<SalesChannel>>
        {
            new(SalesChannel.RETAIL, Get(KEY_CHANNEL_RETAIL)),
            new(SalesChannel.HORECA, Get(KEY_CHANNEL_HORECA)),
            new(SalesChannel.WHOLESALE, Get(KEY_CHANNEL_WHOLESALE))
        };
        CustomerChannelComboBox.SelectedValue = SalesChannel.RETAIL;

        CustomerPaymentTermsComboBox.ItemsSource = new List<EnumOption<PaymentTerms>>
        {
            new(PaymentTerms.PREPAID, Get(KEY_PAYMENT_PREPAID)),
            new(PaymentTerms.ON_DELIVERY, Get(KEY_PAYMENT_ON_DELIVERY)),
            new(PaymentTerms.POSTPAID, Get(KEY_PAYMENT_POSTPAID))
        };
        CustomerPaymentTermsComboBox.SelectedValue = PaymentTerms.ON_DELIVERY;
    }

    private async Task LoadDataAsync()
    {
        try
        {
            _isInitializing = true;

            CustomerFormGroupBox.IsEnabled = PermissionService.Instance.HasPermission(AppPermission.CUSTOMERS_MANAGE);

            var customers = await ApiService.Instance.GetAsync<List<CustomerDto>>(ApiEndpoints.Sales.CUSTOMERS);
            Customers.Clear();
            customers?.ForEach(c => Customers.Add(c));

            var warehouses = await ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.Inventory.WAREHOUSES);
            Warehouses.Clear();
            warehouses?.ForEach(w => Warehouses.Add(new LookupItem(w.Id, w.Name)));

            var products = await ApiService.Instance.GetAsync<List<ProductDto>>(ApiEndpoints.Catalog.PRODUCTS);
            PreOrderProducts.Clear();
            foreach (var p in (products ?? []).Where(x => !x.IsSemiFinished))
            {
                var display = string.IsNullOrWhiteSpace(p.UnitOfMeasureCode)
                    ? p.Name
                    : $"{p.Name} ({p.UnitOfMeasureCode})";
                PreOrderProducts.Add(new PreOrderProductLookup(p.Id, p.Name, p.UnitOfMeasureCode, display));
            }

            if (OrderCustomerComboBox.SelectedIndex < 0 && Customers.Count > 0)
                OrderCustomerComboBox.SelectedIndex = 0;

            if (OrderWarehouseComboBox.SelectedIndex < 0 && Warehouses.Count > 0)
                OrderWarehouseComboBox.SelectedIndex = Warehouses.Count > 1 ? 1 : 0;

            if (PreOrderCustomerComboBox.SelectedIndex < 0 && Customers.Count > 0)
                PreOrderCustomerComboBox.SelectedIndex = 0;

            if (PreOrderWarehouseComboBox.SelectedIndex < 0 && Warehouses.Count > 0)
                PreOrderWarehouseComboBox.SelectedIndex = Warehouses.Count > 1 ? 1 : 0;

            if (PreOrderProductComboBox.SelectedIndex < 0 && PreOrderProducts.Count > 0)
                PreOrderProductComboBox.SelectedIndex = 0;

            if (PreOrderDeliveryDatePicker.SelectedDate == null)
                PreOrderDeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(DEFAULT_PREORDER_LEAD_DAYS);

            _isInitializing = false;

            SetStatus(KEY_DATA_LOADED_SUCCESS, Brushes.Green);

            await RefreshWarehouseStockLotsAsync();

            if (PermissionService.Instance.HasPermission(AppPermission.SALES_MANAGE))
            {
                await DiscountsViewControl.LoadAsync();
                await LoadPreOrdersAsync();
            }
        }
        catch (Exception ex)
        {
            _isInitializing = false;
            SetStatusRaw($"{Get(KEY_DATA_LOAD_ERROR)}: {ex.Message}", Brushes.Red);
        }
    }

    private async Task LoadPreOrdersAsync()
    {
        try
        {
            var preOrders = await ApiService.Instance.GetAsync<List<PreOrderDto>>(ApiEndpoints.Sales.PRE_ORDERS);
            ActivePreOrders.Clear();

            foreach (var po in preOrders ?? [])
            {
                var dateText = po.DesiredDeliveryDate.HasValue
                    ? po.DesiredDeliveryDate.Value.ToLocalTime().ToString(DATE_FORMAT)
                    : po.CreatedAt.ToLocalTime().ToString(DATE_FORMAT);

                var summary = string.Join(", ", po.Items.Select(i =>
                    i.FulfilledQuantity > 0m
                        ? $"{i.ProductName}: {i.RemainingQuantity:0.##}/{i.OrderedQuantity:0.##} {i.UnitCode}"
                        : $"{i.ProductName}: {i.RemainingQuantity:0.##} {i.UnitCode}"));

                ActivePreOrders.Add(new PreOrderViewRow(
                    Id: po.Id,
                    CustomerId: po.CustomerId,
                    CustomerName: po.CustomerName,
                    WarehouseId: po.WarehouseId,
                    DeliveryDateDisplay: dateText,
                    ItemsSummary: summary,
                    TotalAmount: po.TotalAmount,
                    Items: po.Items));
            }
        }
        catch
        {
        }
    }

    private void AddPreOrderItem_Click(object sender, RoutedEventArgs e)
    {
        if (PreOrderProductComboBox.SelectedItem is not PreOrderProductLookup product ||
            !TryParseDecimal(PreOrderQtyTextBox.Text, out var qty) || qty <= 0m ||
            !TryParseDecimal(PreOrderPriceTextBox.Text, out var price) || price < 0m)
        {
            SetStatus(KEY_INVALID_INPUT_FIELDS, Brushes.Red);
            return;
        }

        var existing = PreOrderDraftItems.FirstOrDefault(x => x.ProductId == product.Id);
        if (existing != null)
        {
            var index = PreOrderDraftItems.IndexOf(existing);
            PreOrderDraftItems[index] = existing with { Quantity = existing.Quantity + qty, UnitPrice = price };
        }
        else
        {
            PreOrderDraftItems.Add(new PreOrderDraftRow(product.Id, product.Name, product.UnitCode, qty, price));
        }

        PreOrderQtyTextBox.Text = DEFAULT_ONE_TEXT;
    }

    private void RemovePreOrderDraftItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: PreOrderDraftRow row })
        {
            PreOrderDraftItems.Remove(row);
        }
    }

    private async void CreatePreOrder_Click(object sender, RoutedEventArgs e)
    {
        if (PreOrderCustomerComboBox.SelectedValue is not Guid customerId || customerId == Guid.Empty ||
            PreOrderWarehouseComboBox.SelectedValue is not Guid warehouseId || warehouseId == Guid.Empty ||
            PreOrderDraftItems.Count == 0)
        {
            SetStatus(KEY_INVALID_INPUT_FIELDS, Brushes.Red);
            return;
        }

        var deliveryDateLocal = (PreOrderDeliveryDatePicker.SelectedDate ?? DateTime.Today.AddDays(DEFAULT_PREORDER_LEAD_DAYS)).Date;
        var deliveryDateUtc = DateTime.SpecifyKind(deliveryDateLocal, DateTimeKind.Local).ToUniversalTime();

        var request = new CreatePreOrderRequestDto(
            CustomerId: customerId,
            WarehouseId: warehouseId,
            DesiredDeliveryDate: deliveryDateUtc,
            Notes: NormalizeOptional(PreOrderNotesTextBox.Text),
            Items: PreOrderDraftItems
                .Select(i => new CreatePreOrderItemDto(i.ProductId, i.Quantity, i.UnitPrice))
                .ToList());

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Sales.PRE_ORDERS, request);

        if (isSuccess)
        {
            PreOrderDraftItems.Clear();
            PreOrderNotesTextBox.Clear();
            SetStatus(KEY_MSG_PREORDER_CREATED, Brushes.Green);
            await LoadPreOrdersAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, Brushes.Red);
        }
    }

    private async void TransferPreOrderToShipment_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: PreOrderViewRow preOrder })
            return;

        _isInitializing = true;
        OrderCustomerComboBox.SelectedValue = preOrder.CustomerId;
        OrderWarehouseComboBox.SelectedValue = preOrder.WarehouseId;
        _isInitializing = false;

        InvoiceItems.Clear();
        _fulfillingPreOrderId = preOrder.Id;

        await RefreshWarehouseStockLotsAsync();

        foreach (var item in preOrder.Items.Where(i => i.RemainingQuantity > 0m))
        {
            var needed = item.RemainingQuantity;
            var matchingLots = AvailableLots
                .Where(l => string.Equals(l.ProductName, item.ProductName, StringComparison.OrdinalIgnoreCase) && l.RemainingQuantity > 0m)
                .ToList();

            foreach (var lot in matchingLots)
            {
                if (needed <= 0m) break;

                if (lot.Items.Count > 0)
                {
                    var freeUnits = lot.Items.Where(u => !u.IsInInvoice).ToList();
                    if (freeUnits.Count == 0) continue;

                    var pickedUnits = new List<SalesLotItemViewItem>();
                    decimal pickedWeight = 0m;

                    foreach (var unit in freeUnits)
                    {
                        if (pickedWeight >= needed) break;
                        unit.IsInInvoice = true;
                        pickedUnits.Add(unit);
                        pickedWeight += unit.CurrentWeight;
                    }

                    if (pickedUnits.Count > 0)
                    {
                        lot.NotifyRemainingChanged();
                        AddOrUpdateLotInInvoice(lot, pickedWeight, pickedUnits.Count, pickedUnits.Select(u => u.Id).ToList());
                        if (item.UnitPrice > 0m && InvoiceItems.LastOrDefault()?.StockLotId == lot.Id)
                        {
                            InvoiceItems.Last().SellingPrice = item.UnitPrice;
                        }
                        needed -= pickedWeight;
                    }
                }
                else
                {
                    var takeQty = Math.Min(lot.RemainingQuantity, needed);
                    AddOrUpdateLotInInvoice(lot, takeQty, lot.UnitsCount, []);
                    if (item.UnitPrice > 0m && InvoiceItems.LastOrDefault()?.StockLotId == lot.Id)
                    {
                        InvoiceItems.Last().SellingPrice = item.UnitPrice;
                    }
                    needed -= takeQty;
                }
            }
        }

        RecalculateOrderTotals();
        SalesTabControl.SelectedIndex = 0;
    }

    private async void CancelPreOrder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: PreOrderViewRow preOrder })
            return;

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(
            ApiEndpoints.Sales.CancelPreOrder(preOrder.Id),
            new { });

        if (isSuccess)
        {
            if (_fulfillingPreOrderId == preOrder.Id)
                _fulfillingPreOrderId = null;

            SetStatus(KEY_MSG_PREORDER_CANCELLED, Brushes.Orange);
            await LoadPreOrdersAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, Brushes.Red);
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

    private void OrderCustomer_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        RecalculateOrderTotals();
    }

    private void ManualDiscountTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing) return;
        RecalculateOrderTotals();
    }

    private async void OrderWarehouse_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;

        InvoiceItems.Clear();
        _fulfillingPreOrderId = null;
        await RefreshWarehouseStockLotsAsync();
    }

    private async Task RefreshWarehouseStockLotsAsync()
    {
        if (OrderWarehouseComboBox.SelectedValue is not Guid warehouseId || warehouseId == Guid.Empty)
            return;

        try
        {
            var stockLots = await ApiService.Instance.GetAsync<List<StockLotDto>>(
                string.Format(SELLABLE_STOCK_LOTS_ENDPOINT_FMT, ApiEndpoints.Inventory.STOCK_LOTS, warehouseId));

            AvailableLots.Clear();

            if (stockLots != null)
            {
                foreach (var dto in stockLots.Where(l => l.Quantity > 0))
                {
                    var viewItem = new SalesStockLotViewItem
                    {
                        Id = dto.Id,
                        BatchNumber = dto.BatchNumber ?? EMPTY_PLACEHOLDER,
                        ProductName = dto.ItemName,
                        Quantity = dto.Quantity,
                        UnitPrice = dto.UnitPrice,
                        UnitsCount = 0
                    };

                    try
                    {
                        var details = await ApiService.Instance.GetAsync<StockLotDetailsDto>(string.Format(STOCK_LOT_DETAILS_ENDPOINT_FMT, dto.Id));
                        if (details != null)
                        {
                            viewItem.UnitsCount = details.UnitsCount;

                            if (details.Items.Count > 0)
                            {
                                viewItem.Items = new ObservableCollection<SalesLotItemViewItem>(
                                    details.Items.Select(i => new SalesLotItemViewItem
                                    {
                                        Id = i.Id,
                                        ItemNumber = i.ItemNumber,
                                        CurrentWeight = i.CurrentWeight
                                    })
                                );
                                viewItem.UnitsCount = viewItem.Items.Count;
                            }
                        }
                    }
                    catch
                    {
                    }

                    AvailableLots.Add(viewItem);
                }
            }
        }
        catch (Exception ex)
        {
            AvailableLots.Clear();
            SetStatusRaw($"{Get(KEY_DATA_LOAD_ERROR)}: {ex.Message}", Brushes.Red);
        }

        RecalculateOrderTotals();
    }

    private void AvailableLotsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (AvailableLotsDataGrid.SelectedItem is SalesStockLotViewItem selectedLot)
            AddFullLotToInvoice(selectedLot);
    }

    private void AddLotButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SalesStockLotViewItem selectedLot)
            AddFullLotToInvoice(selectedLot);
    }

    private void AddFullLotToInvoice(SalesStockLotViewItem lot)
    {
        if (lot.Items.Count > 0)
        {
            var remainingUnits = lot.Items.Where(i => !i.IsInInvoice).ToList();
            if (remainingUnits.Count == 0)
                return;

            foreach (var unit in remainingUnits)
                unit.IsInInvoice = true;

            lot.NotifyRemainingChanged();

            var allSelected = lot.Items.Where(i => i.IsInInvoice).ToList();
            decimal totalWeight = allSelected.Sum(i => i.CurrentWeight);
            var selectedIds = allSelected.Select(i => i.Id).ToList();

            AddOrUpdateLotInInvoice(lot, totalWeight, selectedIds.Count, selectedIds);
        }
        else
        {
            AddOrUpdateLotInInvoice(lot, lot.Quantity, lot.UnitsCount, []);
        }
    }

    private void AddSingleUnitToInvoice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not SalesLotItemViewItem unit)
            return;

        var parentLot = AvailableLots.FirstOrDefault(l => l.Items.Contains(unit));
        if (parentLot == null)
            return;

        unit.IsInInvoice = true;
        parentLot.NotifyRemainingChanged();

        var selectedUnits = parentLot.Items.Where(i => i.IsInInvoice).ToList();
        decimal selectedWeight = selectedUnits.Sum(u => u.CurrentWeight);
        var selectedIds = selectedUnits.Select(u => u.Id).ToList();

        AddOrUpdateLotInInvoice(parentLot, selectedWeight, selectedUnits.Count, selectedIds);
    }

    private void AddOrUpdateLotInInvoice(SalesStockLotViewItem lot, decimal weight, int unitsCount, List<Guid> selectedItemIds)
    {
        string unitsSuffix = Get(KEY_UNIT_PCS);
        string displayUnits = unitsCount > 0 ? $" ({unitsCount} {unitsSuffix})" : string.Empty;
        string displayBatch = $"{lot.BatchNumber}{displayUnits}";

        var existing = InvoiceItems.FirstOrDefault(i => i.StockLotId == lot.Id);
        if (existing != null)
        {
            existing.BatchNumber = displayBatch;
            existing.Quantity = weight;
            existing.SelectedItemIds = selectedItemIds;
            InvoiceItemsDataGrid.Items.Refresh();
            RecalculateOrderTotals();
            return;
        }

        decimal basePrice = lot.UnitPrice > 0 ? lot.UnitPrice * DEFAULT_MARKUP_MULTIPLIER : FALLBACK_SELLING_PRICE;

        var row = new InvoiceItemRow
        {
            StockLotId = lot.Id,
            BatchNumber = displayBatch,
            ProductName = string.IsNullOrWhiteSpace(lot.ProductName) ? lot.BatchNumber : lot.ProductName,
            AvailableQuantity = lot.Quantity,
            CostPrice = lot.UnitPrice,
            Quantity = weight,
            SellingPrice = Math.Round(basePrice, 2),
            SelectedItemIds = selectedItemIds
        };

        row.PropertyChanged += (s, ev) => RecalculateOrderTotals();
        InvoiceItems.Add(row);
    }

    private void RemoveInvoiceItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is InvoiceItemRow row)
        {
            RestoreLotUnits(row.StockLotId);
            InvoiceItems.Remove(row);
        }
    }

    private void ClearInvoice_Click(object sender, RoutedEventArgs e)
    {
        foreach (var row in InvoiceItems)
            RestoreLotUnits(row.StockLotId);

        InvoiceItems.Clear();
        _fulfillingPreOrderId = null;
        ManualDiscountTextBox.Text = DEFAULT_ZERO_TEXT;
    }

    private void RestoreLotUnits(Guid stockLotId)
    {
        var lot = AvailableLots.FirstOrDefault(l => l.Id == stockLotId);
        if (lot == null || lot.Items.Count == 0)
            return;

        foreach (var item in lot.Items)
            item.IsInInvoice = false;

        lot.NotifyRemainingChanged();
    }

    private void InvoiceItemsDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        Dispatcher.BeginInvoke(RecalculateOrderTotals);
    }

    private decimal GetManualDiscount()
    {
        if (ManualDiscountTextBox == null) return 0m;
        var raw = ManualDiscountTextBox.Text.Replace(',', '.').Trim();
        return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? Math.Clamp(parsed, 0m, 100m)
            : 0m;
    }

    private void RecalculateOrderTotals()
    {
        if (TotalOrderSumTextBlock == null)
            return;

        decimal customerDiscount = (OrderCustomerComboBox?.SelectedItem as CustomerDto)?.PersonalDiscountPercentage ?? 0m;
        decimal orderManualDiscount = GetManualDiscount();
        decimal standardOrderDiscount = Math.Max(customerDiscount, orderManualDiscount);

        decimal finalSum = 0m;
        bool hasAnyOverride = false;
        bool hasAnyBelowCost = false;

        foreach (var row in InvoiceItems)
        {
            decimal effectiveUnitPrice;
            if (row.HasManualOverride)
            {
                hasAnyOverride = true;
                finalSum += row.TotalSum;
                effectiveUnitPrice = row.EffectiveUnitPrice;
            }
            else
            {
                decimal rowTotal = Math.Round(row.Quantity * row.SellingPrice * (1m - standardOrderDiscount / 100m), 2);
                finalSum += rowTotal;
                effectiveUnitPrice = Math.Round(row.SellingPrice * (1m - standardOrderDiscount / 100m), 2);
            }

            if (row.CostPrice > 0m && effectiveUnitPrice < row.CostPrice)
            {
                hasAnyBelowCost = true;
            }
        }

        TotalOrderSumTextBlock.Text = $"${finalSum.ToString(DECIMAL_NUMBER_FORMAT, CultureInfo.InvariantCulture)}";

        if (AppliedDiscountHintTextBlock != null)
        {
            AppliedDiscountHintTextBlock.Text = standardOrderDiscount > 0m
                ? string.Format(Get(KEY_DISCOUNT_PREVIEW_FMT), standardOrderDiscount)
                : string.Empty;
        }

        if (InvoiceOverrideWarningTextBlock != null)
        {
            if (hasAnyBelowCost)
            {
                InvoiceOverrideWarningTextBlock.Text = Get(KEY_WARN_BELOW_COST);
                InvoiceOverrideWarningTextBlock.Foreground = GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red);
                InvoiceOverrideWarningTextBlock.Visibility = Visibility.Visible;
            }
            else if (hasAnyOverride)
            {
                InvoiceOverrideWarningTextBlock.Text = Get(KEY_WARN_MANUAL_OVERRIDE);
                InvoiceOverrideWarningTextBlock.Foreground = GetThemeBrush(RES_WARNING_BRUSH, Brushes.DarkOrange);
                InvoiceOverrideWarningTextBlock.Visibility = Visibility.Visible;
            }
            else
            {
                InvoiceOverrideWarningTextBlock.Visibility = Visibility.Collapsed;
            }
        }

        if (ShipOrderButton != null)
            ShipOrderButton.IsEnabled = InvoiceItems.Count > 0;
    }

    private static Brush GetThemeBrush(string key, Brush fallback) =>
        Application.Current.TryFindResource(key) as Brush ?? fallback;

    private async void SaveCustomer_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.CUSTOMERS_MANAGE))
        {
            AlertWindow.ShowError(Window.GetWindow(this), Get(KEY_ERR_PERMISSION_CUSTOMERS));
            return;
        }

        var name = CustomerNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            SetStatus(KEY_INVALID_INPUT_FIELDS, Brushes.Red);
            return;
        }

        var discountRaw = CustomerDiscountTextBox.Text.Replace(',', '.').Trim();
        if (!decimal.TryParse(discountRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var personalDiscount) ||
            personalDiscount < 0m || personalDiscount > 100m)
        {
            SetStatus(KEY_INVALID_INPUT_FIELDS, Brushes.Red);
            return;
        }

        var tier = CustomerTierComboBox.SelectedValue is CustomerTier selectedTier
            ? selectedTier
            : CustomerTier.STANDARD;
        var channel = CustomerChannelComboBox.SelectedValue is SalesChannel selectedChannel
            ? selectedChannel
            : SalesChannel.RETAIL;
        var paymentTerms = CustomerPaymentTermsComboBox.SelectedValue is PaymentTerms selectedPayment
            ? selectedPayment
            : PaymentTerms.ON_DELIVERY;

        var contactPerson = NormalizeOptional(CustomerContactPersonTextBox.Text);
        var phone = NormalizeOptional(CustomerPhoneTextBox.Text);
        var email = NormalizeOptional(CustomerEmailTextBox.Text);
        var legalName = NormalizeOptional(CustomerLegalNameTextBox.Text);
        var taxId = NormalizeOptional(CustomerTaxIdTextBox.Text);
        var deliveryAddress = NormalizeOptional(CustomerAddressTextBox.Text);
        var notes = NormalizeOptional(CustomerNotesTextBox.Text);

        bool isSuccess;
        string contentOrError;

        if (_editingCustomerId.HasValue)
        {
            (isSuccess, contentOrError) = await ApiService.Instance.PutAndReadAsync(
                $"{ApiEndpoints.Sales.CUSTOMERS}/{_editingCustomerId.Value}",
                new
                {
                    Id = _editingCustomerId.Value,
                    Name = name,
                    ContactPerson = contactPerson,
                    Phone = phone,
                    Email = email,
                    LegalName = legalName,
                    TaxId = taxId,
                    DeliveryAddress = deliveryAddress,
                    Notes = notes,
                    PersonalDiscountPercentage = personalDiscount,
                    Tier = tier,
                    Channel = channel,
                    PaymentTerms = paymentTerms
                });
        }
        else
        {
            (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(
                ApiEndpoints.Sales.CUSTOMERS,
                new
                {
                    Name = name,
                    ContactPerson = contactPerson,
                    Phone = phone,
                    Email = email,
                    LegalName = legalName,
                    TaxId = taxId,
                    DeliveryAddress = deliveryAddress,
                    Notes = notes,
                    PersonalDiscountPercentage = personalDiscount,
                    Tier = tier,
                    Channel = channel,
                    PaymentTerms = paymentTerms
                });
        }

        if (isSuccess)
        {
            var msgKey = _editingCustomerId.HasValue
                ? KEY_MSG_CUSTOMER_UPDATED
                : KEY_MSG_CUSTOMER_CREATED;

            SetStatus(msgKey, Brushes.Green);
            AlertWindow.ShowSuccess(Window.GetWindow(this), Get(msgKey));

            ResetCustomerForm();
            await LoadDataAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, Brushes.Red);
            AlertWindow.ShowError(Window.GetWindow(this), contentOrError);
        }
    }

    private void EditCustomerRow_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.CUSTOMERS_MANAGE)) return;
        if (sender is Button btn && btn.Tag is CustomerDto customer)
            PopulateCustomerFormForEdit(customer);
    }

    private void CustomersDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.CUSTOMERS_MANAGE)) return;
        if (CustomersDataGrid.SelectedItem is CustomerDto customer)
            PopulateCustomerFormForEdit(customer);
    }

    private void PopulateCustomerFormForEdit(CustomerDto customer)
    {
        _editingCustomerId = customer.Id;
        CustomerNameTextBox.Text = customer.Name;
        CustomerTierComboBox.SelectedValue = customer.Tier;
        CustomerChannelComboBox.SelectedValue = customer.Channel;
        CustomerPaymentTermsComboBox.SelectedValue = customer.PaymentTerms;
        CustomerContactPersonTextBox.Text = customer.ContactPerson ?? string.Empty;
        CustomerLegalNameTextBox.Text = customer.LegalName ?? string.Empty;
        CustomerTaxIdTextBox.Text = customer.TaxId ?? string.Empty;
        CustomerPhoneTextBox.Text = customer.Phone ?? string.Empty;
        CustomerEmailTextBox.Text = customer.Email ?? string.Empty;
        CustomerDiscountTextBox.Text = customer.PersonalDiscountPercentage.ToString(DISCOUNT_NUMBER_FORMAT, CultureInfo.InvariantCulture);
        CustomerAddressTextBox.Text = customer.DeliveryAddress ?? string.Empty;
        CustomerNotesTextBox.Text = customer.Notes ?? string.Empty;

        CustomerFormGroupBox.Header = Get(KEY_HEADER_CUSTOMER_EDIT);
        SaveCustomerButton.Content = Get(KEY_SAVE_CHANGES);
        ResetCustomerFormButton.Visibility = Visibility.Visible;
    }

    private void ResetCustomerForm_Click(object sender, RoutedEventArgs e) => ResetCustomerForm();

    private void ResetCustomerForm()
    {
        _editingCustomerId = null;
        CustomerNameTextBox.Clear();
        CustomerTierComboBox.SelectedValue = CustomerTier.STANDARD;
        CustomerChannelComboBox.SelectedValue = SalesChannel.RETAIL;
        CustomerPaymentTermsComboBox.SelectedValue = PaymentTerms.ON_DELIVERY;
        CustomerContactPersonTextBox.Clear();
        CustomerLegalNameTextBox.Clear();
        CustomerTaxIdTextBox.Clear();
        CustomerPhoneTextBox.Clear();
        CustomerEmailTextBox.Clear();
        CustomerDiscountTextBox.Text = DEFAULT_ZERO_TEXT;
        CustomerAddressTextBox.Clear();
        CustomerNotesTextBox.Clear();

        CustomerFormGroupBox.Header = Get(KEY_GROUP_REGISTER_CUSTOMER);
        SaveCustomerButton.Content = Get(KEY_BTN_CREATE_CUSTOMER);
        ResetCustomerFormButton.Visibility = Visibility.Collapsed;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async void ShipOrder_Click(object sender, RoutedEventArgs e)
    {
        if (OrderCustomerComboBox.SelectedValue is not Guid customerId ||
            OrderWarehouseComboBox.SelectedValue is not Guid warehouseId)
        {
            SetStatus(KEY_INVALID_INPUT_FIELDS, Brushes.Red);
            return;
        }

        if (InvoiceItems.Count == 0)
        {
            SetStatus(KEY_INVALID_INPUT_FIELDS, Brushes.Red);
            return;
        }

        foreach (var item in InvoiceItems)
        {
            if (item.Quantity <= 0 || item.Quantity > item.AvailableQuantity)
            {
                SetStatusRaw(
                    string.Format(Get(KEY_ERR_INVALID_SHIP_QTY_FMT), item.BatchNumber, item.Quantity, item.AvailableQuantity),
                    Brushes.Red);
                return;
            }
        }

        var itemsPayload = InvoiceItems.Select(i => new
        {
            StockLotId = i.StockLotId,
            Quantity = i.Quantity,
            UnitPrice = i.SellingPrice,
            StockLotItemIds = i.SelectedItemIds.Count > 0 ? i.SelectedItemIds : null,
            ManualDiscountPercentage = i.HasManualOverride ? i.ManualDiscountPercentage : (decimal?)null
        }).ToList();

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Sales.ORDERS_SHIP, new
        {
            CustomerId = customerId,
            WarehouseId = warehouseId,
            Items = itemsPayload,
            ManualDiscountPercentage = GetManualDiscount(),
            FulfillPreOrderId = _fulfillingPreOrderId
        });

        if (isSuccess)
        {
            var msgFormat = Get(KEY_MSG_ORDER_SHIPPED_FMT);
            SetStatusRaw(string.Format(msgFormat, contentOrError), Brushes.Green);

            PrintInvoiceDocument(customerId, InvoiceItems.ToList(), contentOrError);

            InvoiceItems.Clear();
            _fulfillingPreOrderId = null;
            ManualDiscountTextBox.Text = DEFAULT_ZERO_TEXT;
            await LoadDataAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, Brushes.Red);
        }
    }

    private void PrintInvoiceDocument(Guid customerId, List<InvoiceItemRow> items, string orderId)
    {
        try
        {
            var customer = OrderCustomerComboBox.SelectedItem as CustomerDto;
            var customerName = customer?.Name ?? Get(KEY_SELECT_CUSTOMER);
            decimal standardOrderDiscount = Math.Max(customer?.PersonalDiscountPercentage ?? 0m, GetManualDiscount());

            FlowDocument doc = new FlowDocument
            {
                PagePadding = new Thickness(40),
                ColumnWidth = double.PositiveInfinity
            };

            Paragraph header = new Paragraph(new Run(string.Format(Get(KEY_PRINT_HEADER_FMT), orderId[..Math.Min(8, orderId.Length)].ToUpper())))
            {
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            };
            doc.Blocks.Add(header);

            var infoLines = $"{Get(KEY_PRINT_DATE)}: {DateTime.Now.ToString(DATETIME_FORMAT)}\n{Get(KEY_SELECT_CUSTOMER)} {customerName}";
            if (!string.IsNullOrWhiteSpace(customer?.LegalName))
                infoLines += $" ({customer.LegalName})";
            if (!string.IsNullOrWhiteSpace(customer?.DeliveryAddress))
                infoLines += $"\n{Get(KEY_DELIVERY_ADDRESS)} {customer.DeliveryAddress}";

            Paragraph info = new Paragraph(new Run(infoLines))
            {
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 15)
            };
            doc.Blocks.Add(info);

            Table table = new Table { CellSpacing = 0, BorderThickness = new Thickness(1), BorderBrush = Brushes.Black };
            table.Columns.Add(new TableColumn { Width = new GridLength(210) });
            table.Columns.Add(new TableColumn { Width = new GridLength(75) });
            table.Columns.Add(new TableColumn { Width = new GridLength(75) });
            table.Columns.Add(new TableColumn { Width = new GridLength(65) });
            table.Columns.Add(new TableColumn { Width = new GridLength(95) });

            TableRowGroup group = new TableRowGroup();

            TableRow headerRow = new TableRow { Background = Brushes.LightGray };
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(Get(KEY_PRINT_COL_PRODUCT))) { FontWeight = FontWeights.Bold }));
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(Get(KEY_PRINT_COL_QTY))) { FontWeight = FontWeights.Bold }));
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(Get(KEY_PRINT_COL_PRICE))) { FontWeight = FontWeights.Bold }));
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(Get(KEY_PRINT_COL_DISCOUNT))) { FontWeight = FontWeights.Bold }));
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(Get(KEY_COL_TOTAL_SUM))) { FontWeight = FontWeights.Bold }));
            group.Rows.Add(headerRow);

            decimal totalSum = 0m;
            var overriddenBatches = new List<string>();

            foreach (var item in items)
            {
                decimal appliedDiscount = item.HasManualOverride ? item.ManualDiscountPercentage : standardOrderDiscount;
                decimal lineTotal = Math.Round(item.Quantity * item.SellingPrice * (1m - appliedDiscount / 100m), 2);
                totalSum += lineTotal;

                string title = $"{item.ProductName} ({item.BatchNumber})";
                if (item.HasManualOverride)
                {
                    title += " *";
                    overriddenBatches.Add($"{item.ProductName} (-{item.ManualDiscountPercentage.ToString(DISCOUNT_NUMBER_FORMAT, CultureInfo.InvariantCulture)}%)");
                }

                TableRow row = new TableRow();
                row.Cells.Add(new TableCell(new Paragraph(new Run(title))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Quantity.ToString(DECIMAL_NUMBER_FORMAT)))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.SellingPrice.ToString(DECIMAL_NUMBER_FORMAT)))));
                row.Cells.Add(new TableCell(new Paragraph(new Run($"{appliedDiscount.ToString(DISCOUNT_NUMBER_FORMAT)}%"))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(lineTotal.ToString(DECIMAL_NUMBER_FORMAT)))));
                group.Rows.Add(row);
            }

            table.RowGroups.Add(group);
            doc.Blocks.Add(table);

            if (overriddenBatches.Count > 0)
            {
                Paragraph overrideNote = new Paragraph(new Run(string.Format(Get(KEY_PRINT_OVERRIDE_NOTE_FMT), string.Join(", ", overriddenBatches))))
                {
                    FontSize = 10,
                    FontStyle = FontStyles.Italic,
                    Margin = new Thickness(0, 8, 0, 0)
                };
                doc.Blocks.Add(overrideNote);
            }

            Paragraph total = new Paragraph(new Run($"\n{Get(KEY_TOTAL_ORDER_SUM)}: ${totalSum.ToString(DECIMAL_NUMBER_FORMAT, CultureInfo.InvariantCulture)}"))
            {
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Right
            };
            doc.Blocks.Add(total);

            PrintDialog printDialog = new PrintDialog();
            if (printDialog.ShowDialog() == true)
            {
                IDocumentPaginatorSource idpSource = doc;
                printDialog.PrintDocument(idpSource.DocumentPaginator, Get(KEY_PRINT_DOC_TITLE));
            }
        }
        catch { }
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