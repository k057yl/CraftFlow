using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Windows;

public sealed class DiscardAgingItemUiModel : INotifyPropertyChanged
{
    private const string DISPLAY_FMT = "{0} ({1:0.###} {2})";
    private const string DEFAULT_UNIT_LABEL = "kg";
    private bool _isSelected;

    public Guid ItemId { get; init; }
    public string ItemNumber { get; init; } = string.Empty;
    public decimal CurrentQuantity { get; init; }
    public string UnitLabel { get; init; } = DEFAULT_UNIT_LABEL;
    public string DisplayName => string.Format(DISPLAY_FMT, ItemNumber, CurrentQuantity, UnitLabel);

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class DiscardAgingLotUiModel
{
    private const string DATE_FMT = "dd.MM.yyyy";
    private const string DEFAULT_UNIT_LABEL = "kg";

    public Guid LotId { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public int UnitsCount { get; init; }
    public decimal CurrentQuantity { get; init; }
    public string UnitLabel { get; init; } = DEFAULT_UNIT_LABEL;
    public DateTime TargetReleaseDate { get; init; }
    public IReadOnlyList<DiscardAgingItemUiModel> Items { get; init; } = [];

    public string CurrentVolumeDisplay => $"{CurrentQuantity:0.##} {UnitLabel}";
    public string TargetReleaseDisplay => TargetReleaseDate.ToLocalTime().ToString(DATE_FMT);
}

public partial class BatchDiscardControl : UserControl
{
    private const string KEY_ERR_INVALID_INPUT = "UI_MSG_INVALID_INPUT_FIELDS";
    private const string KEY_DATA_LOAD_ERR = "UI_ERR_DATA_LOAD_FMT";
    private const string KEY_TITLE_CONFIRM = "UI_TITLE_CONFIRM_ACTION";
    private const string KEY_CONFIRM_BATCH = "DISCARD_CONFIRM_BATCH";
    private const string KEY_CONFIRM_LOT = "DISCARD_CONFIRM_LOT";
    private const string KEY_CONFIRM_ITEMS_FMT = "DISCARD_CONFIRM_ITEMS_FMT";
    private const string KEY_MSG_BATCH_SUCCESS = "DISCARD_MSG_BATCH_SUCCESS";
    private const string KEY_MSG_LOT_SUCCESS = "DISCARD_MSG_LOT_SUCCESS";
    private const string DEFAULT_DISCARD_REASON = "Manual discard";

    private ObservableCollection<LookupItem> _activeBatches = [];
    public ObservableCollection<LookupItem> ActiveBatches
    {
        get => _activeBatches;
        set
        {
            _activeBatches = value;
            DiscardBatchComboBox.ItemsSource = _activeBatches;
        }
    }

    public ObservableCollection<DiscardAgingLotUiModel> AgingLots { get; } = [];
    public ObservableCollection<DiscardAgingItemUiModel> SelectedLotItems { get; } = [];

    public TextBlock? StatusTextBlock { get; set; }
    public Func<Task>? OnDataChangedAsync { get; set; }

    public Func<Guid, string, Task<(bool IsSuccess, string Error)>>? DiscardBatchAsync { get; set; }

    private Func<Task<List<DiscardAgingLotUiModel>>>? _loadAgingLotsAsync;
    public Func<Task<List<DiscardAgingLotUiModel>>>? LoadAgingLotsAsync
    {
        get => _loadAgingLotsAsync;
        set
        {
            _loadAgingLotsAsync = value;
            AgingLotsGroupBox.Visibility = value != null ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    public Func<Guid, string, Task<(bool IsSuccess, string Error)>>? DiscardAgingLotAsync { get; set; }
    public Func<Guid, List<Guid>, string, Task<(bool IsSuccess, string Error)>>? DiscardAgingItemsAsync { get; set; }

    public BatchDiscardControl()
    {
        InitializeComponent();
        DiscardBatchComboBox.ItemsSource = ActiveBatches;
        DiscardAgingLotsDataGrid.ItemsSource = AgingLots;
        LotItemsListBox.ItemsSource = SelectedLotItems;

        Loaded += async (_, _) => await RefreshAgingLotsAsync();
    }

    public async Task RefreshAgingLotsAsync()
    {
        if (LoadAgingLotsAsync is null)
            return;

        try
        {
            var selectedLotId = (DiscardAgingLotsDataGrid.SelectedItem as DiscardAgingLotUiModel)?.LotId;
            var lots = await LoadAgingLotsAsync() ?? [];

            AgingLots.Clear();
            foreach (var lot in lots)
            {
                AgingLots.Add(lot);
            }

            if (selectedLotId.HasValue)
                DiscardAgingLotsDataGrid.SelectedItem = AgingLots.FirstOrDefault(x => x.LotId == selectedLotId.Value);
            else if (AgingLots.Count > 0)
                DiscardAgingLotsDataGrid.SelectedIndex = 0;
            else
                UpdateSelectedLotItems(null);
        }
        catch (Exception ex)
        {
            SetStatusFormatted(KEY_DATA_LOAD_ERR, Brushes.Red, ex.Message);
        }
    }

    private void DiscardAgingLotsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateSelectedLotItems(DiscardAgingLotsDataGrid.SelectedItem as DiscardAgingLotUiModel);
    }

    private void UpdateSelectedLotItems(DiscardAgingLotUiModel? lot)
    {
        SelectedLotItems.Clear();
        if (lot is null || lot.Items.Count == 0)
        {
            LotItemsDiscardPanel.Visibility = Visibility.Collapsed;
            return;
        }

        foreach (var item in lot.Items)
        {
            SelectedLotItems.Add(item);
        }

        LotItemsDiscardPanel.Visibility = SelectedLotItems.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void DiscardBatch_Click(object sender, RoutedEventArgs e)
    {
        if (DiscardBatchAsync is null ||
            DiscardBatchComboBox.SelectedValue is not Guid batchId ||
            batchId == Guid.Empty ||
            string.IsNullOrWhiteSpace(DiscardReasonTextBox.Text))
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        if (!ConfirmWindow.Show(Window.GetWindow(this), KEY_CONFIRM_BATCH))
            return;

        var (isSuccess, error) = await DiscardBatchAsync(batchId, DiscardReasonTextBox.Text.Trim());

        if (isSuccess)
        {
            SetStatus(KEY_MSG_BATCH_SUCCESS, Brushes.OrangeRed);
            DiscardBatchComboBox.SelectedValue = null;
            DiscardReasonTextBox.Clear();

            if (OnDataChangedAsync != null)
                await OnDataChangedAsync();
        }
        else
        {
            SetStatusRaw(error, Brushes.Red);
        }
    }

    private async void DiscardAgingLotRow_Click(object sender, RoutedEventArgs e)
    {
        if (DiscardAgingLotAsync is null || sender is not Button { Tag: Guid lotId } || lotId == Guid.Empty)
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        if (!ConfirmWindow.Show(Window.GetWindow(this), KEY_CONFIRM_LOT))
            return;

        var reason = string.IsNullOrWhiteSpace(DiscardReasonTextBox.Text)
            ? DEFAULT_DISCARD_REASON
            : DiscardReasonTextBox.Text.Trim();

        var (isSuccess, error) = await DiscardAgingLotAsync(lotId, reason);

        if (isSuccess)
        {
            DiscardReasonTextBox.Clear();
            await RefreshAgingLotsAsync();
            SetStatus(KEY_MSG_LOT_SUCCESS, Brushes.OrangeRed);

            if (OnDataChangedAsync != null)
                await OnDataChangedAsync();
        }
        else
        {
            SetStatusRaw(error, Brushes.Red);
        }
    }

    private async void DiscardSelectedItems_Click(object sender, RoutedEventArgs e)
    {
        if (DiscardAgingItemsAsync is null || DiscardAgingLotsDataGrid.SelectedItem is not DiscardAgingLotUiModel selectedLot)
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        var selectedIds = SelectedLotItems
            .Where(i => i.IsSelected && i.ItemId != Guid.Empty)
            .Select(i => i.ItemId)
            .ToList();

        if (selectedIds.Count == 0)
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        var confirmMsg = string.Format(Get(KEY_CONFIRM_ITEMS_FMT), selectedIds.Count);
        var confirmWin = new ConfirmWindow(Get(KEY_TITLE_CONFIRM), confirmMsg)
        {
            Owner = Window.GetWindow(this)
        };
        if (confirmWin.ShowDialog() != true)
            return;

        var reason = string.IsNullOrWhiteSpace(DiscardReasonTextBox.Text)
            ? DEFAULT_DISCARD_REASON
            : DiscardReasonTextBox.Text.Trim();

        var (isSuccess, error) = await DiscardAgingItemsAsync(selectedLot.LotId, selectedIds, reason);

        if (isSuccess)
        {
            DiscardReasonTextBox.Clear();
            await RefreshAgingLotsAsync();
            SetStatus(KEY_MSG_LOT_SUCCESS, Brushes.OrangeRed);

            if (OnDataChangedAsync != null)
                await OnDataChangedAsync();
        }
        else
        {
            SetStatusRaw(error, Brushes.Red);
        }
    }

    private void SetStatus(string resourceKey, Brush color)
    {
        if (StatusTextBlock == null) return;
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = Get(resourceKey);
    }

    private void SetStatusFormatted(string resourceKey, Brush color, params object[] args)
    {
        if (StatusTextBlock == null) return;
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = string.Format(Get(resourceKey), args);
    }

    private void SetStatusRaw(string rawText, Brush color)
    {
        if (StatusTextBlock == null) return;
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = rawText;
    }
}