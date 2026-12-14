using System.Collections.ObjectModel;
using System.ComponentModel;

namespace CraftFlow.Wpf.Models.Sales;

public sealed class SalesStockLotViewItem : INotifyPropertyChanged
{
    public Guid Id { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public int UnitsCount { get; set; }

    public ObservableCollection<SalesLotItemViewItem> Items { get; set; } = [];

    public decimal RemainingQuantity => Items.Count > 0
        ? Items.Where(i => !i.IsInInvoice).Sum(i => i.CurrentWeight)
        : Quantity;

    public int RemainingUnitsCount => Items.Count > 0
        ? Items.Count(i => !i.IsInInvoice)
        : UnitsCount;

    public void NotifyRemainingChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RemainingQuantity)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RemainingUnitsCount)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}