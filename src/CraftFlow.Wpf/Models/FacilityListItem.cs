using System.Windows;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;

namespace CraftFlow.Wpf.Models;

public class FacilityListItem
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool HasRule { get; init; }
    public bool IsUnderSanitation { get; init; }
    public string SanitationBadgeText { get; init; } = string.Empty;
    public string SanitationTooltip { get; init; } = string.Empty;
    public Brush BadgeForeground { get; init; } = Brushes.Gray;
    public Brush BadgeBackground { get; init; } = Brushes.Transparent;
    public Brush BadgeBorderBrush { get; init; } = Brushes.Transparent;
    public Visibility BadgeVisibility { get; init; } = Visibility.Visible;
}