using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog.Inventory;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Sale;
using CraftFlow.SharedKernel.Enums.Identity;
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

public partial class SalesPage : Page
{
    public ObservableCollection<CustomerDto> Customers { get; } = [];
    public ObservableCollection<LookupItem> Warehouses { get; } = [];
    public ObservableCollection<SalesStockLotViewItem> AvailableLots { get; } = [];
    public ObservableCollection<InvoiceItemRow> InvoiceItems { get; } = [];

    private const decimal DEFAULT_MARKUP_MULTIPLIER = 1.40m;
    private bool _isInitializing = true;
    private Guid? _editingCustomerId;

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

        InvoiceItems.CollectionChanged += (s, e) => RecalculateOrderTotals();
        DiscountsViewControl.StatusUpdated += SetStatusRaw;

        Loaded += async (s, e) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            _isInitializing = true;

            CustomerFormGroupBox.IsEnabled = PermissionService.Instance.HasPermission(AppPermission.CUSTOMERS_MANAGE);

            var customers = await ApiService.Instance.GetAsync<List<CustomerDto>>(SalesConstants.CUSTOMERS);
            Customers.Clear();
            customers?.ForEach(c => Customers.Add(c));

            var warehouses = await ApiService.Instance.GetAsync<List<LookupDto>>(InventoryConstants.WAREHOUSES);
            Warehouses.Clear();
            warehouses?.ForEach(w => Warehouses.Add(new LookupItem(w.Id, w.Name)));

            if (OrderCustomerComboBox.SelectedIndex < 0 && Customers.Count > 0)
                OrderCustomerComboBox.SelectedIndex = 0;

            if (OrderWarehouseComboBox.SelectedIndex < 0 && Warehouses.Count > 0)
                OrderWarehouseComboBox.SelectedIndex = Warehouses.Count > 1 ? 1 : 0;

            _isInitializing = false;

            SetStatus("UI_MSG_DATA_LOADED_SUCCESS", Brushes.Green);

            await RefreshWarehouseStockLotsAsync();

            if (PermissionService.Instance.HasPermission(AppPermission.SALES_MANAGE))
            {
                await DiscountsViewControl.LoadAsync();
            }
        }
        catch (Exception ex)
        {
            _isInitializing = false;
            SetStatusRaw($"{Get("UI_MSG_DATA_LOAD_ERROR")}: {ex.Message}", Brushes.Red);
        }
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
        await RefreshWarehouseStockLotsAsync();
    }

    private async Task RefreshWarehouseStockLotsAsync()
    {
        if (OrderWarehouseComboBox.SelectedValue is not Guid warehouseId || warehouseId == Guid.Empty)
            return;

        try
        {
            var stockLots = await ApiService.Instance.GetAsync<List<StockLotDto>>($"{InventoryConstants.STOCK_LOTS}?warehouseId={warehouseId}");

            AvailableLots.Clear();

            if (stockLots != null)
            {
                foreach (var dto in stockLots.Where(l => l.Quantity > 0))
                {
                    var viewItem = new SalesStockLotViewItem
                    {
                        Id = dto.Id,
                        BatchNumber = dto.BatchNumber ?? "—",
                        ProductName = dto.ItemName,
                        Quantity = dto.Quantity,
                        UnitPrice = dto.UnitPrice,
                        UnitsCount = 0
                    };

                    try
                    {
                        var details = await ApiService.Instance.GetAsync<StockLotDetailsDto>($"api/sales/stock-lots/{dto.Id}/details");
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
            SetStatusRaw($"{Get("UI_MSG_DATA_LOAD_ERROR")}: {ex.Message}", Brushes.Red);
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
            var allIds = lot.Items.Select(i => i.Id).ToList();
            decimal totalWeight = lot.Items.Sum(i => i.CurrentWeight);
            AddLotToInvoice(lot, totalWeight, allIds.Count, allIds);
        }
        else
        {
            AddLotToInvoice(lot, lot.Quantity, lot.UnitsCount, []);
        }
    }

    private void AddSelectedUnitsToInvoice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SalesStockLotViewItem lot)
        {
            if (lot.Items.Count == 0)
            {
                AddFullLotToInvoice(lot);
                return;
            }

            var selectedUnits = lot.Items.Where(i => i.IsSelected).ToList();

            if (selectedUnits.Count == 0)
            {
                SetStatus("UI_MSG_INVALID_INPUT_FIELDS", Brushes.Red);
                return;
            }

            decimal selectedWeight = selectedUnits.Sum(u => u.CurrentWeight);
            var selectedIds = selectedUnits.Select(u => u.Id).ToList();

            AddLotToInvoice(lot, selectedWeight, selectedUnits.Count, selectedIds);
        }
    }

    private void AddLotToInvoice(SalesStockLotViewItem lot, decimal weight, int unitsCount, List<Guid> selectedItemIds)
    {
        string unitsSuffix = Get("SALES_UNIT_PCS");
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

        decimal basePrice = lot.UnitPrice > 0 ? lot.UnitPrice * DEFAULT_MARKUP_MULTIPLIER : 450.00m;

        var row = new InvoiceItemRow
        {
            StockLotId = lot.Id,
            BatchNumber = displayBatch,
            ProductName = string.IsNullOrWhiteSpace(lot.ProductName) ? lot.BatchNumber : lot.ProductName,
            AvailableQuantity = lot.Quantity,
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
            InvoiceItems.Remove(row);
    }

    private void ClearInvoice_Click(object sender, RoutedEventArgs e)
    {
        InvoiceItems.Clear();
        ManualDiscountTextBox.Text = "0";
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

        decimal subtotal = InvoiceItems.Sum(i => i.TotalSum);
        decimal customerDiscount = (OrderCustomerComboBox?.SelectedItem as CustomerDto)?.PersonalDiscountPercentage ?? 0m;
        decimal manualDiscount = GetManualDiscount();
        decimal previewDiscount = Math.Max(customerDiscount, manualDiscount);

        decimal finalSum = Math.Round(subtotal * (1m - previewDiscount / 100m), 2);
        TotalOrderSumTextBlock.Text = $"${finalSum:F2}";

        if (AppliedDiscountHintTextBlock != null)
        {
            AppliedDiscountHintTextBlock.Text = previewDiscount > 0m
                ? string.Format(Get("SALES_DISCOUNT_PREVIEW_FMT"), previewDiscount)
                : string.Empty;
        }

        if (ShipOrderButton != null)
            ShipOrderButton.IsEnabled = InvoiceItems.Count > 0;
    }

    private async void SaveCustomer_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.CUSTOMERS_MANAGE))
        {
            AlertWindow.ShowError(Window.GetWindow(this), Get("SALES_ERR_PERMISSION_CUSTOMERS_MANAGE_REQUIRED"));
            return;
        }

        var name = CustomerNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            SetStatus("UI_MSG_INVALID_INPUT_FIELDS", Brushes.Red);
            return;
        }

        var discountRaw = CustomerDiscountTextBox.Text.Replace(',', '.').Trim();
        if (!decimal.TryParse(discountRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var personalDiscount) ||
            personalDiscount < 0m || personalDiscount > 100m)
        {
            SetStatus("UI_MSG_INVALID_INPUT_FIELDS", Brushes.Red);
            return;
        }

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
                $"{SalesConstants.CUSTOMERS}/{_editingCustomerId.Value}",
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
                    PersonalDiscountPercentage = personalDiscount
                });
        }
        else
        {
            (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(
                SalesConstants.CUSTOMERS,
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
                    PersonalDiscountPercentage = personalDiscount
                });
        }

        if (isSuccess)
        {
            var msgKey = _editingCustomerId.HasValue
                ? "SALES_MSG_CUSTOMER_UPDATED_SUCCESS"
                : "SALES_MSG_CUSTOMER_CREATED_SUCCESS";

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
        CustomerContactPersonTextBox.Text = customer.ContactPerson ?? string.Empty;
        CustomerLegalNameTextBox.Text = customer.LegalName ?? string.Empty;
        CustomerTaxIdTextBox.Text = customer.TaxId ?? string.Empty;
        CustomerPhoneTextBox.Text = customer.Phone ?? string.Empty;
        CustomerEmailTextBox.Text = customer.Email ?? string.Empty;
        CustomerDiscountTextBox.Text = customer.PersonalDiscountPercentage.ToString("0.##", CultureInfo.InvariantCulture);
        CustomerAddressTextBox.Text = customer.DeliveryAddress ?? string.Empty;
        CustomerNotesTextBox.Text = customer.Notes ?? string.Empty;

        CustomerFormGroupBox.Header = Get("SALES_HEADER_CUSTOMER_EDIT");
        SaveCustomerButton.Content = Get("UI_BTN_SAVE_CHANGES");
        ResetCustomerFormButton.Visibility = Visibility.Visible;
    }

    private void ResetCustomerForm_Click(object sender, RoutedEventArgs e) => ResetCustomerForm();

    private void ResetCustomerForm()
    {
        _editingCustomerId = null;
        CustomerNameTextBox.Clear();
        CustomerContactPersonTextBox.Clear();
        CustomerLegalNameTextBox.Clear();
        CustomerTaxIdTextBox.Clear();
        CustomerPhoneTextBox.Clear();
        CustomerEmailTextBox.Clear();
        CustomerDiscountTextBox.Text = "0";
        CustomerAddressTextBox.Clear();
        CustomerNotesTextBox.Clear();

        CustomerFormGroupBox.Header = Get("SALES_GROUP_REGISTER_CUSTOMER");
        SaveCustomerButton.Content = Get("SALES_BTN_CREATE_CUSTOMER");
        ResetCustomerFormButton.Visibility = Visibility.Collapsed;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async void ShipOrder_Click(object sender, RoutedEventArgs e)
    {
        if (OrderCustomerComboBox.SelectedValue is not Guid customerId ||
            OrderWarehouseComboBox.SelectedValue is not Guid warehouseId)
        {
            SetStatus("UI_MSG_INVALID_INPUT_FIELDS", Brushes.Red);
            return;
        }

        if (InvoiceItems.Count == 0)
        {
            SetStatus("UI_MSG_INVALID_INPUT_FIELDS", Brushes.Red);
            return;
        }

        foreach (var item in InvoiceItems)
        {
            if (item.Quantity <= 0 || item.Quantity > item.AvailableQuantity)
            {
                SetStatusRaw(
                    string.Format(Get("SALES_ERR_INVALID_SHIP_QTY_FMT"), item.BatchNumber, item.Quantity, item.AvailableQuantity),
                    Brushes.Red);
                return;
            }
        }

        var itemsPayload = InvoiceItems.Select(i => new
        {
            StockLotId = i.StockLotId,
            Quantity = i.Quantity,
            UnitPrice = i.SellingPrice,
            StockLotItemIds = i.SelectedItemIds.Count > 0 ? i.SelectedItemIds : null
        }).ToList();

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(SalesConstants.ORDERS_SHIP, new
        {
            CustomerId = customerId,
            WarehouseId = warehouseId,
            Items = itemsPayload,
            ManualDiscountPercentage = GetManualDiscount()
        });

        if (isSuccess)
        {
            var msgFormat = Get("SALES_MSG_ORDER_SHIPPED_SUCCESS_FMT");
            SetStatusRaw(string.Format(msgFormat, contentOrError), Brushes.Green);

            PrintInvoiceDocument(customerId, InvoiceItems.ToList(), contentOrError);

            InvoiceItems.Clear();
            ManualDiscountTextBox.Text = "0";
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
            var customerName = customer?.Name ?? Get("SALES_LABEL_SELECT_CUSTOMER");

            FlowDocument doc = new FlowDocument
            {
                PagePadding = new Thickness(40),
                ColumnWidth = double.PositiveInfinity
            };

            Paragraph header = new Paragraph(new Run(string.Format(Get("SALES_PRINT_HEADER_FMT"), orderId[..Math.Min(8, orderId.Length)].ToUpper())))
            {
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            };
            doc.Blocks.Add(header);

            var infoLines = $"{Get("SALES_PRINT_DATE")}: {DateTime.Now:dd.MM.yyyy HH:mm}\n{Get("SALES_LABEL_SELECT_CUSTOMER")} {customerName}";
            if (!string.IsNullOrWhiteSpace(customer?.LegalName))
                infoLines += $" ({customer.LegalName})";
            if (!string.IsNullOrWhiteSpace(customer?.DeliveryAddress))
                infoLines += $"\n{Get("SALES_CUSTOMER_DELIVERY_ADDRESS")} {customer.DeliveryAddress}";

            Paragraph info = new Paragraph(new Run(infoLines))
            {
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 15)
            };
            doc.Blocks.Add(info);

            Table table = new Table { CellSpacing = 0, BorderThickness = new Thickness(1), BorderBrush = Brushes.Black };
            table.Columns.Add(new TableColumn { Width = new GridLength(220) });
            table.Columns.Add(new TableColumn { Width = new GridLength(90) });
            table.Columns.Add(new TableColumn { Width = new GridLength(90) });
            table.Columns.Add(new TableColumn { Width = new GridLength(100) });

            TableRowGroup group = new TableRowGroup();

            TableRow headerRow = new TableRow { Background = Brushes.LightGray };
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(Get("SALES_PRINT_COL_PRODUCT"))) { FontWeight = FontWeights.Bold }));
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(Get("SALES_PRINT_COL_QTY"))) { FontWeight = FontWeights.Bold }));
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(Get("SALES_PRINT_COL_PRICE"))) { FontWeight = FontWeights.Bold }));
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(Get("SALES_COL_TOTAL_SUM"))) { FontWeight = FontWeights.Bold }));
            group.Rows.Add(headerRow);

            foreach (var item in items)
            {
                TableRow row = new TableRow();
                row.Cells.Add(new TableCell(new Paragraph(new Run($"{item.ProductName} ({item.BatchNumber})"))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Quantity.ToString("F2")))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.SellingPrice.ToString("F2")))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.TotalSum.ToString("F2")))));
                group.Rows.Add(row);
            }

            table.RowGroups.Add(group);
            doc.Blocks.Add(table);

            decimal subtotal = items.Sum(i => i.TotalSum);
            decimal previewDiscount = Math.Max(customer?.PersonalDiscountPercentage ?? 0m, GetManualDiscount());
            decimal totalSum = Math.Round(subtotal * (1m - previewDiscount / 100m), 2);

            Paragraph total = new Paragraph(new Run($"\n{Get("SALES_LABEL_TOTAL_ORDER_SUM")}: ${totalSum:F2}"))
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
                printDialog.PrintDocument(idpSource.DocumentPaginator, Get("SALES_PRINT_DOC_TITLE"));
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