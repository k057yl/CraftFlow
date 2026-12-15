using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Purchasing;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace CraftFlow.Wpf.Pages.WarehouseAndSuppliers.Controls;

public sealed class EditablePurchaseOrderItemModel : INotifyPropertyChanged
{
    private decimal _quantity;
    private decimal _unitPrice;

    public Guid RawMaterialId { get; init; }
    public string RawMaterialName { get; init; } = string.Empty;
    public string UnitOfMeasure { get; init; } = string.Empty;

    public decimal Quantity
    {
        get => _quantity;
        set
        {
            if (_quantity == value) return;
            _quantity = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LineTotal));
        }
    }

    public decimal UnitPrice
    {
        get => _unitPrice;
        set
        {
            if (_unitPrice == value) return;
            _unitPrice = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LineTotal));
        }
    }

    public decimal LineTotal => Math.Round(Quantity * UnitPrice, 2);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public partial class PurchaseOrdersControl : UserControl
{
    private const string STATUS_DRAFT = "DRAFT";
    private const string STATUS_SUBMITTED = "SUBMITTED";

    private const string ENDPOINT_UPDATE_FMT = $"{ApiEndpoints.Purchasing.PURCHASE_ORDERS}/{{0}}";
    private const string ENDPOINT_SUBMIT_FMT = $"{ApiEndpoints.Purchasing.PURCHASE_ORDERS}/{{0}}/submit";
    private const string ENDPOINT_CANCEL_FMT = $"{ApiEndpoints.Purchasing.PURCHASE_ORDERS}/{{0}}/cancel";

    private const string RES_SUCCESS_BRUSH = "SuccessBrush";
    private const string RES_DANGER_BRUSH = "DangerBrush";
    private const string RES_WARNING_BRUSH = "WarningBrush";

    private ObservableCollection<PurchaseOrderDto> _orders = [];
    private readonly ObservableCollection<EditablePurchaseOrderItemModel> _currentItems = [];

    public event Action<string, Brush>? StatusUpdated;
    public event Func<Task>? OrdersChanged;
    public event Func<Task>? StockReceived;

    public PurchaseOrdersControl()
    {
        InitializeComponent();
        OrderItemsDataGrid.ItemsSource = _currentItems;
        UpdateEditorState(null);
    }

    public void BindSources(
        ObservableCollection<LookupItem> formSuppliers,
        ObservableCollection<LookupItem> formWarehouses,
        ObservableCollection<PurchaseOrderDto> purchaseOrders)
    {
        _orders = purchaseOrders;

        OrderSupplierComboBox.ItemsSource = formSuppliers;
        OrderWarehouseComboBox.ItemsSource = formWarehouses;
        PurchaseOrdersDataGrid.ItemsSource = _orders;

        CollectionViewSource.GetDefaultView(_orders).Filter = FilterOrder;
    }

    public void RefreshView()
    {
        if (PurchaseOrdersDataGrid.ItemsSource != null)
        {
            CollectionViewSource.GetDefaultView(_orders).Refresh();
        }

        if (PurchaseOrdersDataGrid.SelectedItem is not PurchaseOrderDto && _orders.Count > 0)
        {
            var firstVisible = CollectionViewSource.GetDefaultView(_orders).Cast<PurchaseOrderDto>().FirstOrDefault();
            if (firstVisible != null)
            {
                PurchaseOrdersDataGrid.SelectedItem = firstVisible;
            }
        }
    }

    private bool FilterOrder(object item)
    {
        if (item is not PurchaseOrderDto order) return true;
        if (OnlyActiveCheckBox.IsChecked != true) return true;

        return string.Equals(order.Status, STATUS_DRAFT, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(order.Status, STATUS_SUBMITTED, StringComparison.OrdinalIgnoreCase);
    }

    private static Brush GetThemeBrush(string key, Brush fallback) =>
        Application.Current.TryFindResource(key) as Brush ?? fallback;

    private void FilterOrders_Changed(object sender, RoutedEventArgs e)
    {
        if (PurchaseOrdersDataGrid.ItemsSource != null)
        {
            CollectionViewSource.GetDefaultView(_orders).Refresh();
        }
    }

    private async void RefreshOrders_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersChanged != null)
        {
            await OrdersChanged.Invoke();
        }
    }

    private void PurchaseOrdersDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var selected = PurchaseOrdersDataGrid.SelectedItem as PurchaseOrderDto;
        LoadOrderDetails(selected);
    }

    private void LoadOrderDetails(PurchaseOrderDto? order)
    {
        _currentItems.Clear();

        if (order == null)
        {
            OrderSupplierComboBox.SelectedValue = null;
            OrderWarehouseComboBox.SelectedValue = null;
            UpdateEditorState(null);
            return;
        }

        OrderSupplierComboBox.SelectedValue = order.SupplierId;
        OrderWarehouseComboBox.SelectedValue = order.WarehouseId;

        foreach (var item in order.Items)
        {
            _currentItems.Add(new EditablePurchaseOrderItemModel
            {
                RawMaterialId = item.RawMaterialId,
                RawMaterialName = item.RawMaterialName,
                UnitOfMeasure = item.UnitOfMeasure,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            });
        }

        UpdateEditorState(order);
    }

    private void UpdateEditorState(PurchaseOrderDto? order)
    {
        var isDraft = order != null && string.Equals(order.Status, STATUS_DRAFT, StringComparison.OrdinalIgnoreCase);
        var isSubmitted = order != null && string.Equals(order.Status, STATUS_SUBMITTED, StringComparison.OrdinalIgnoreCase);

        OrderSupplierComboBox.IsEnabled = isDraft;
        OrderWarehouseComboBox.IsEnabled = isDraft;
        OrderItemsDataGrid.IsReadOnly = !isDraft;

        SaveDraftButton.IsEnabled = isDraft;
        SubmitOrderButton.IsEnabled = isDraft;
        ReceiveOrderButton.IsEnabled = isSubmitted;
        CancelOrderButton.IsEnabled = isDraft || isSubmitted;
    }

    private void OrderItemsDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        Dispatcher.BeginInvoke(() => OrderItemsDataGrid.Items.Refresh());
    }

    private async void SaveDraft_Click(object sender, RoutedEventArgs e)
    {
        if (PurchaseOrdersDataGrid.SelectedItem is not PurchaseOrderDto order) return;

        if (OrderSupplierComboBox.SelectedValue is not Guid supplierId || supplierId == Guid.Empty ||
            OrderWarehouseComboBox.SelectedValue is not Guid warehouseId || warehouseId == Guid.Empty)
        {
            NotifyError(LocalizationService.Get("UI_ERR_INVALID_INPUT_FIELDS"));
            return;
        }

        var itemsPayload = _currentItems
            .Where(i => i.Quantity > 0)
            .Select(i => new UpdatePurchaseOrderItemRequest(i.RawMaterialId, i.Quantity, Math.Max(0m, i.UnitPrice)))
            .ToList();

        if (itemsPayload.Count == 0)
        {
            NotifyError(LocalizationService.Get("UI_ERR_INVALID_INPUT_FIELDS"));
            return;
        }

        var url = string.Format(CultureInfo.InvariantCulture, ENDPOINT_UPDATE_FMT, order.Id);
        var request = new UpdatePurchaseOrderRequest(supplierId, warehouseId, itemsPayload);

        var (isSuccess, error) = await ApiService.Instance.PutAndReadAsync(url, request);
        if (isSuccess)
        {
            NotifySuccess(LocalizationService.Get("WH_MSG_PO_SAVED"));
            if (OrdersChanged != null) await OrdersChanged.Invoke();
        }
        else
        {
            NotifyError(error);
        }
    }

    private async void SubmitOrder_Click(object sender, RoutedEventArgs e)
    {
        if (PurchaseOrdersDataGrid.SelectedItem is not PurchaseOrderDto order) return;

        var url = string.Format(CultureInfo.InvariantCulture, ENDPOINT_SUBMIT_FMT, order.Id);
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new { });

        if (isSuccess)
        {
            NotifySuccess(LocalizationService.Get("WH_MSG_PO_SUBMITTED"));
            if (OrdersChanged != null) await OrdersChanged.Invoke();
        }
        else
        {
            NotifyError(error);
        }
    }

    private async void ReceiveOrder_Click(object sender, RoutedEventArgs e)
    {
        if (PurchaseOrdersDataGrid.SelectedItem is not PurchaseOrderDto order) return;

        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(
            ApiEndpoints.Purchasing.PURCHASE_ORDERS_RECEIVE,
            new { PurchaseOrderId = order.Id });

        if (isSuccess)
        {
            NotifySuccess(LocalizationService.Get("WH_MSG_PO_RECEIVED"));
            if (OrdersChanged != null) await OrdersChanged.Invoke();
            if (StockReceived != null) await StockReceived.Invoke();
        }
        else
        {
            NotifyError(error);
        }
    }

    private async void CancelOrder_Click(object sender, RoutedEventArgs e)
    {
        if (PurchaseOrdersDataGrid.SelectedItem is not PurchaseOrderDto order) return;

        var url = string.Format(CultureInfo.InvariantCulture, ENDPOINT_CANCEL_FMT, order.Id);
        var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new { });

        if (isSuccess)
        {
            var msg = LocalizationService.Get("WH_MSG_PO_CANCELLED");
            StatusUpdated?.Invoke(msg, GetThemeBrush(RES_WARNING_BRUSH, Brushes.Orange));
            if (OrdersChanged != null) await OrdersChanged.Invoke();
        }
        else
        {
            NotifyError(error);
        }
    }

    private void NotifySuccess(string message)
    {
        StatusUpdated?.Invoke(message, GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
        AlertWindow.ShowSuccess(Window.GetWindow(this), message);
    }

    private void NotifyError(string message)
    {
        StatusUpdated?.Invoke(message, GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red));
        AlertWindow.ShowError(Window.GetWindow(this), message);
    }
}