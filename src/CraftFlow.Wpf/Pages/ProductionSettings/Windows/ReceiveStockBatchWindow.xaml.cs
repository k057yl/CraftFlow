using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Models.WarehouseAndSuppliers;
using CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace CraftFlow.Wpf.Windows;

public partial class ReceiveStockBatchWindow : Window
{
    private const string DEFAULT_UNIT_CODE = "l";

    private readonly Dictionary<Guid, StorageLocationDto> _reservedLocations = [];
    private Dictionary<string, Guid> _uomIdsByCode = new(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<StorageLocationDto> AvailableLocations { get; } = [];
    public ObservableCollection<StorageLocationDto> SelectedLocations { get; } = [];
    public ObservableCollection<ReceiptDraftItem> DraftItems { get; } = [];

    public ReceiveStockBatchWindow(
        IEnumerable<LookupItem> suppliers,
        IEnumerable<LookupItem> warehouses,
        IEnumerable<LookupItem> rawMaterials)
    {
        InitializeComponent();

        var supplierList = suppliers.ToList();
        StockSupplierComboBox.ItemsSource = supplierList;
        if (supplierList.Count > 0)
            StockSupplierComboBox.SelectedIndex = 0;

        StockWarehouseComboBox.ItemsSource = warehouses.ToList();
        StockRawMaterialComboBox.ItemsSource = rawMaterials.ToList();

        AvailableLocationsListBox.ItemsSource = AvailableLocations;
        SelectedLocationsListBox.ItemsSource = SelectedLocations;

        ReceiptDraftDataGrid.ItemsSource = DraftItems;
        DraftItems.CollectionChanged += (s, e) =>
        {
            UpdateDraftSummary();
            ValidateCapacity();
        };

        UpdateDraftSummary();
        Loaded += async (_, _) => await LoadUnitsOfMeasureAsync();
    }

    private async Task LoadUnitsOfMeasureAsync()
    {
        var uoms = await ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.Catalog.UOM);
        if (uoms == null) return;

        _uomIdsByCode = uoms
            .Where(u => !string.IsNullOrWhiteSpace(u.Code))
            .ToDictionary(u => u.Code.Trim(), u => u.Id, StringComparer.OrdinalIgnoreCase);
    }

    private void StockRawMaterialComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (StockRawMaterialComboBox.SelectedItem is LookupItem selectedRaw && !string.IsNullOrWhiteSpace(selectedRaw.Code))
        {
            SelectUnitInComboBox(selectedRaw.Code);
        }
        ValidateCapacity();
    }

    private void SelectUnitInComboBox(string unitTag)
    {
        foreach (ComboBoxItem item in UnitOfMeasureComboBox.Items)
        {
            if (string.Equals(item.Tag?.ToString(), unitTag, StringComparison.OrdinalIgnoreCase))
            {
                UnitOfMeasureComboBox.SelectedItem = item;
                break;
            }
        }
    }

    private string GetSelectedUnitTag() =>
        (UnitOfMeasureComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? DEFAULT_UNIT_CODE;

    private string GetSelectedUnitDisplayText() =>
        (UnitOfMeasureComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? LocalizationService.Get("UOM_L");

    private void UnitOfMeasureComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        ValidateCapacity();

    private async void StockWarehouseComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectedLocations.Clear();
        DraftItems.Clear();
        _reservedLocations.Clear();

        if (StockWarehouseComboBox.SelectedValue is Guid warehouseId && warehouseId != Guid.Empty)
        {
            await LoadLocationsForWarehouseAsync(warehouseId);
        }
        else
        {
            AvailableLocations.Clear();
        }
        ValidateCapacity();
    }

    private async Task LoadLocationsForWarehouseAsync(Guid warehouseId)
    {
        try
        {
            var locations = await ApiService.Instance.GetAsync<List<StorageLocationDto>>($"{ApiEndpoints.Inventory.WAREHOUSES_LOCATIONS}?warehouseId={warehouseId}");
            AvailableLocations.Clear();

            locations?.Where(l => l.LocationType != StorageLocationType.BREWING_VESSEL
                               && l.Status == StorageLocationStatus.AVAILABLE
                               && !_reservedLocations.ContainsKey(l.Id))
                     .ToList()
                     .ForEach(l => AvailableLocations.Add(l));
        }
        catch { }
    }

    private void AddLocationToSelected_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is StorageLocationDto location)
        {
            AvailableLocations.Remove(location);
            SelectedLocations.Add(location);

            if (!string.IsNullOrWhiteSpace(location.UnitOfMeasure))
            {
                SelectUnitInComboBox(location.UnitOfMeasure);
            }

            ValidateCapacity();
        }
    }

    private void RemoveLocationFromSelected_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is StorageLocationDto location)
        {
            SelectedLocations.Remove(location);
            AvailableLocations.Add(location);
            ValidateCapacity();
        }
    }

    private void StockQuantityTextBox_TextChanged(object sender, TextChangedEventArgs e) =>
        ValidateCapacity();

    private void ValidateCapacity()
    {
        if (CapacityWarningTextBlock == null || AddDraftLineButton == null || StockQuantityTextBox == null)
            return;

        if (string.IsNullOrWhiteSpace(StockQuantityTextBox.Text))
        {
            CapacityWarningTextBlock.Text = string.Empty;
            AddDraftLineButton.IsEnabled = true;
            return;
        }

        var rawQuantityText = StockQuantityTextBox.Text.Replace(',', '.');
        if (!decimal.TryParse(rawQuantityText, NumberStyles.Any, CultureInfo.InvariantCulture, out var requiredQuantity) || requiredQuantity <= 0)
        {
            CapacityWarningTextBlock.Text = LocalizationService.Get("UI_MSG_INVALID_INPUT_FIELDS");
            CapacityWarningTextBlock.Foreground = Brushes.Red;
            AddDraftLineButton.IsEnabled = false;
            return;
        }

        if (SelectedLocations.Count == 0)
        {
            CapacityWarningTextBlock.Text = string.Empty;
            AddDraftLineButton.IsEnabled = true;
            return;
        }

        var selectedIds = SelectedLocations.Select(l => l.Id).ToHashSet();
        decimal reservedInDraft = DraftItems
            .Where(d => d.StorageLocationIds.Any(id => selectedIds.Contains(id)))
            .Sum(d => d.Quantity);

        decimal totalCapacity = SelectedLocations.Sum(loc =>
        {
            decimal cap = loc.Capacity ?? 0;
            return cap > loc.CurrentVolume ? cap - loc.CurrentVolume : 0;
        });

        decimal effectiveFreeCapacity = Math.Max(0, totalCapacity - reservedInDraft);

        if (effectiveFreeCapacity < requiredQuantity)
        {
            var format = LocalizationService.Get("WH_CAPACITY_WARNING_INSUFFICIENT");
            CapacityWarningTextBlock.Text = string.Format(format, requiredQuantity, effectiveFreeCapacity);
            CapacityWarningTextBlock.Foreground = Brushes.Red;
            AddDraftLineButton.IsEnabled = false;
        }
        else
        {
            var format = LocalizationService.Get("WH_CAPACITY_WARNING_SUFFICIENT");
            CapacityWarningTextBlock.Text = string.Format(format, effectiveFreeCapacity, requiredQuantity);
            CapacityWarningTextBlock.Foreground = Brushes.Green;
            AddDraftLineButton.IsEnabled = true;
        }
    }

    private void DraftInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AddDraftLine_Click(sender, e);
        }
    }

    private void AddDraftLine_Click(object sender, RoutedEventArgs e)
    {
        if (StockRawMaterialComboBox.SelectedItem is not LookupItem selectedRawMaterial)
        {
            AlertWindow.ShowError(this, LocalizationService.Get("UI_MSG_INVALID_INPUT_FIELDS"));
            return;
        }

        var rawQuantityText = StockQuantityTextBox.Text.Replace(',', '.');
        var rawPriceText = StockUnitPriceTextBox.Text.Replace(',', '.');

        if (!decimal.TryParse(rawQuantityText, NumberStyles.Any, CultureInfo.InvariantCulture, out var quantity) || quantity <= 0 ||
            !decimal.TryParse(rawPriceText, NumberStyles.Any, CultureInfo.InvariantCulture, out var unitPrice) || unitPrice < 0)
        {
            AlertWindow.ShowError(this, LocalizationService.Get("UI_MSG_INVALID_INPUT_FIELDS"));
            return;
        }

        var batchNumber = string.IsNullOrWhiteSpace(StockBatchTextBox.Text)
            ? InvoiceNumberTextBox.Text.Trim()
            : StockBatchTextBox.Text.Trim();

        var locationIds = SelectedLocations.Select(l => l.Id).ToList();
        var locationsDisplay = SelectedLocations.Count > 0
            ? string.Join(", ", SelectedLocations.Select(l => l.Name))
            : "—";

        DraftItems.Add(new ReceiptDraftItem
        {
            ItemId = selectedRawMaterial.Id,
            ItemName = selectedRawMaterial.Name,
            Quantity = quantity,
            UnitPrice = unitPrice,
            UnitOfMeasure = GetSelectedUnitTag(),
            UnitOfMeasureDisplay = GetSelectedUnitDisplayText(),
            BatchNumber = batchNumber,
            ExpirationDate = ExpirationDatePicker.SelectedDate,
            StorageLocationIds = locationIds,
            StorageLocationsDisplay = locationsDisplay
        });

        // Переносим использованную тару в резерв накладной, чтобы не предлагать повторно
        foreach (var loc in SelectedLocations.ToList())
        {
            SelectedLocations.Remove(loc);
            _reservedLocations[loc.Id] = loc;
        }

        StockRawMaterialComboBox.SelectedItem = null;
        StockRawMaterialComboBox.Text = string.Empty;
        StockQuantityTextBox.Clear();
        StockUnitPriceTextBox.Clear();
        StockBatchTextBox.Clear();
        ExpirationDatePicker.SelectedDate = null;
        CapacityWarningTextBlock.Text = string.Empty;

        StockRawMaterialComboBox.Focus();
    }

    private void RemoveDraftLine_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not ReceiptDraftItem item) return;

        DraftItems.Remove(item);

        foreach (var locId in item.StorageLocationIds)
        {
            if (!DraftItems.Any(d => d.StorageLocationIds.Contains(locId)) &&
                _reservedLocations.Remove(locId, out var loc))
            {
                AvailableLocations.Add(loc);
            }
        }
    }

    private void ClearDraftLines_Click(object sender, RoutedEventArgs e)
    {
        DraftItems.Clear();

        foreach (var loc in _reservedLocations.Values)
        {
            AvailableLocations.Add(loc);
        }
        _reservedLocations.Clear();
    }

    private void ReceiptDraftDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            UpdateDraftSummary();
            ValidateCapacity();
        }, DispatcherPriority.Background);
    }

    private void UpdateDraftSummary()
    {
        int count = DraftItems.Count;
        decimal total = DraftItems.Sum(x => x.LineTotal);

        DraftSummaryTextBlock.Text = string.Format(LocalizationService.Get("WH_DRAFT_SUMMARY_FMT"), count, total);
        SubmitReceiptBatchButton.IsEnabled = count > 0;
    }

    private void ImportInvoiceFile_Click(object sender, RoutedEventArgs e)
    {
        AlertWindow.ShowSuccess(this, LocalizationService.Get("WH_MSG_IMPORT_IN_DEV"));
    }

    private async void QuickCreateLocation_Click(object sender, RoutedEventArgs e)
    {
        Guid? currentWarehouseId = StockWarehouseComboBox.SelectedValue as Guid?;

        var dialog = new CreateStorageLocationWindow(currentWarehouseId)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true && currentWarehouseId.HasValue && currentWarehouseId != Guid.Empty)
        {
            await LoadLocationsForWarehouseAsync(currentWarehouseId.Value);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private async void SubmitReceiptBatch_Click(object sender, RoutedEventArgs e)
    {
        if (DraftItems.Count == 0) return;

        if (StockSupplierComboBox.SelectedItem is not LookupItem selectedSupplier ||
            StockWarehouseComboBox.SelectedItem is not LookupItem selectedWarehouse)
        {
            AlertWindow.ShowError(this, LocalizationService.Get("UI_MSG_INVALID_INPUT_FIELDS"));
            return;
        }

        var request = new ReceiveStockBatchRequest(
            SupplierId: selectedSupplier.Id,
            WarehouseId: selectedWarehouse.Id,
            InvoiceNumber: string.IsNullOrWhiteSpace(InvoiceNumberTextBox.Text) ? null : InvoiceNumberTextBox.Text.Trim(),
            Items: DraftItems.Select(x => new StockReceiptLineDto(
                ItemId: x.ItemId,
                Quantity: x.Quantity,
                UnitPrice: x.UnitPrice,
                UnitOfMeasureId: _uomIdsByCode.GetValueOrDefault(x.UnitOfMeasure, Guid.Empty),
                BatchNumber: string.IsNullOrWhiteSpace(x.BatchNumber) ? null : x.BatchNumber,
                ExpirationDate: x.ExpirationDate,
                StorageLocationIds: x.StorageLocationIds.Count > 0 ? x.StorageLocationIds : null
            )).ToList()
        );

        SubmitReceiptBatchButton.IsEnabled = false;
        try
        {
            var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Inventory.STOCK_LOTS_BATCH, request);

            if (isSuccess)
            {
                DialogResult = true;
            }
            else
            {
                AlertWindow.ShowError(this, contentOrError);
            }
        }
        finally
        {
            UpdateDraftSummary();
        }
    }
}