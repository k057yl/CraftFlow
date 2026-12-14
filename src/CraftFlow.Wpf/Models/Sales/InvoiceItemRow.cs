using System.ComponentModel;

namespace CraftFlow.Wpf.Models.Sales;

public sealed class InvoiceItemRow : INotifyPropertyChanged
{
    public Guid StockLotId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal AvailableQuantity { get; set; }
    public decimal CostPrice { get; set; }
    public List<Guid> SelectedItemIds { get; set; } = [];

    private decimal _quantity;
    public decimal Quantity
    {
        get => _quantity;
        set
        {
            _quantity = Math.Min(value, AvailableQuantity);
            if (_quantity < 0) _quantity = 0;
            NotifyFinancialChanged();
        }
    }

    private decimal _sellingPrice;
    public decimal SellingPrice
    {
        get => _sellingPrice;
        set
        {
            _sellingPrice = value < 0 ? 0 : value;
            NotifyFinancialChanged();
        }
    }

    private decimal _manualDiscountPercentage;
    public decimal ManualDiscountPercentage
    {
        get => _manualDiscountPercentage;
        set
        {
            _manualDiscountPercentage = Math.Clamp(value, 0m, 100m);
            NotifyFinancialChanged();
        }
    }

    public bool HasManualOverride => ManualDiscountPercentage > 0m;

    public decimal EffectiveUnitPrice => Math.Round(SellingPrice * (1m - ManualDiscountPercentage / 100m), 2);

    public bool IsBelowCost => CostPrice > 0m && EffectiveUnitPrice < CostPrice;

    public decimal TotalSum => Math.Round(Quantity * SellingPrice * (1m - ManualDiscountPercentage / 100m), 2);

    private void NotifyFinancialChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Quantity)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SellingPrice)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ManualDiscountPercentage)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasManualOverride)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EffectiveUnitPrice)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBelowCost)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalSum)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}