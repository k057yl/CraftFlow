using CraftFlow.SharedKernel.Enums.Inventory;
using System.Windows.Media;

namespace CraftFlow.Wpf.Models;

public class StorageLocationViewItem
{
    public Guid Id { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? ChamberId { get; set; }
    public string Name { get; set; } = string.Empty;
    public StorageLocationType LocationType { get; set; }
    public StorageLocationStatus LocationStatus { get; set; }
    public bool IsOccupied { get; set; }
    public string LocationTypeDisplay { get; set; } = string.Empty;
    public string ParentName { get; set; } = string.Empty;
    public decimal? Capacity { get; set; }
    public string? UnitOfMeasure { get; set; }
    public decimal CurrentVolume { get; set; }
    public string VolumeInfo { get; set; } = string.Empty;
    public string LastWashedText { get; set; } = string.Empty;
    public string NextWashText { get; set; } = string.Empty;
    public string SanitationStatusCode { get; set; } = "OK";
    public string SanitationStatusText { get; set; } = "ОК";
    public Brush StatusForeground { get; set; } = Brushes.Green;
    public Brush StatusBackground { get; set; } = Brushes.LightGreen;
    public Brush StatusBorderBrush { get; set; } = Brushes.Transparent;
}