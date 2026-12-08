using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CraftFlow.Wpf.Pages.ProductionSettings;

public partial class ProductionSettingsPage : Page
{
    private bool _isStorageGuideExpanded;

    public ProductionSettingsPage() : this(null)
    {
    }

    public ProductionSettingsPage(object? dummy = null)
    {
        InitializeComponent();
    }

    private void OnStatusUpdated(string message, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = message;
    }

    private void ToggleGuideBanner_Click(object sender, RoutedEventArgs e)
    {
        StorageView.IsGuideManuallyToggled = true;
        _isStorageGuideExpanded = !_isStorageGuideExpanded;
        UpdateGuideVisibility();
    }

    private void StorageView_GuideBannerVisibilityChanged(bool isBannerVisible)
    {
        _isStorageGuideExpanded = isBannerVisible;
        UpdateGuideVisibility();
    }

    private void SettingsTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.Source == SettingsTabControl)
            UpdateGuideVisibility();
    }

    private void UpdateGuideVisibility()
    {
        if (GuideBannerBorder == null || ShowGuideButton == null || InfrastructureTabItem == null)
            return;

        if (!InfrastructureTabItem.IsSelected)
        {
            GuideBannerBorder.Visibility = Visibility.Collapsed;
            ShowGuideButton.Visibility = Visibility.Collapsed;
            return;
        }

        GuideBannerBorder.Visibility = _isStorageGuideExpanded ? Visibility.Visible : Visibility.Collapsed;
        ShowGuideButton.Visibility = _isStorageGuideExpanded ? Visibility.Collapsed : Visibility.Visible;
    }
}