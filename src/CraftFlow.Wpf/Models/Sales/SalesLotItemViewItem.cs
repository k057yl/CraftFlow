using System.ComponentModel;

namespace CraftFlow.Wpf.Models.Sales;

public sealed class SalesLotItemViewItem : INotifyPropertyChanged
{
    public Guid Id { get; set; }
    public string ItemNumber { get; set; } = string.Empty;
    public decimal CurrentWeight { get; set; }

    private bool _isInInvoice;
    public bool IsInInvoice
    {
        get => _isInInvoice;
        set
        {
            if (_isInInvoice == value) return;
            _isInInvoice = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsInInvoice)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}