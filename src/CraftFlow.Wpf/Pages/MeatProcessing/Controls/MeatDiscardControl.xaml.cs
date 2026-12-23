using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.SharedKernel.Enums.MeatProcessing;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.MeatProcessing.Controls;

public sealed class MeatDiscardAgingItemUiModel : INotifyPropertyChanged
{
    private const string DISPLAY_FMT = "{0} ({1:0.###} kg)";
    private bool _isSelected;

    public Guid ItemId { get; init; }
    public string ItemNumber { get; init; } = string.Empty;
    public decimal CurrentWeightKg { get; init; }
    public string DisplayName => string.Format(DISPLAY_FMT, ItemNumber, CurrentWeightKg);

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

public sealed class MeatDiscardAgingLotUiModel
{
    private const string WEIGHT_UNIT = "kg";
    private const string DATE_FMT = "dd.MM.yyyy";

    public Guid LotId { get; init; }
    public string BatchNumber { get; init; } = string.Empty;
    public int UnitsCount { get; init; }
    public decimal CurrentQuantityKg { get; init; }
    public DateTime TargetReleaseDate { get; init; }
    public IReadOnlyList<MeatAgingLotItemDto> Items { get; init; } = [];

    public string CurrentWeightDisplay => $"{CurrentQuantityKg:0.##} {WEIGHT_UNIT}";
    public string TargetReleaseDisplay => TargetReleaseDate.ToLocalTime().ToString(DATE_FMT);
}

public partial class MeatDiscardControl : UserControl
{
    private const string KEY_ERR_INVALID_INPUT = "UI_MSG_INVALID_INPUT_FIELDS";
    private const string KEY_MSG_BATCH_DISCARDED = "MEAT_DISCARD_MSG_SUCCESS";
    private const string KEY_MSG_LOT_DISCARDED = "MEAT_AGING_MSG_DISCARDED";
    private const string KEY_DATA_LOAD_ERR = "UI_ERR_DATA_LOAD_FMT";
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

    public ObservableCollection<MeatDiscardAgingLotUiModel> AgingLots { get; } = [];
    public ObservableCollection<MeatDiscardAgingItemUiModel> SelectedLotItems { get; } = [];

    public TextBlock? StatusTextBlock { get; set; }
    public Func<Task>? OnDataChangedAsync { get; set; }

    public MeatDiscardControl()
    {
        InitializeComponent();
        DiscardBatchComboBox.ItemsSource = ActiveBatches;
        DiscardAgingLotsDataGrid.ItemsSource = AgingLots;
        LotItemsListBox.ItemsSource = SelectedLotItems;

        Loaded += async (_, _) => await LoadAgingLotsAsync();
    }

    public async Task LoadAgingLotsAsync()
    {
        try
        {
            var selectedLotId = (DiscardAgingLotsDataGrid.SelectedItem as MeatDiscardAgingLotUiModel)?.LotId;
            var lots = await ApiService.Instance.GetAsync<List<MeatAgingLotDto>>(ApiEndpoints.MeatProcessing.AGING_LOTS_ACTIVE) ?? [];

            AgingLots.Clear();
            foreach (var l in lots)
            {
                AgingLots.Add(new MeatDiscardAgingLotUiModel
                {
                    LotId = l.Id,
                    BatchNumber = l.BatchNumber,
                    UnitsCount = l.UnitsCount,
                    CurrentQuantityKg = l.CurrentQuantityKg,
                    TargetReleaseDate = l.TargetReleaseDate,
                    Items = l.Items
                });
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
        UpdateSelectedLotItems(DiscardAgingLotsDataGrid.SelectedItem as MeatDiscardAgingLotUiModel);
    }

    private void UpdateSelectedLotItems(MeatDiscardAgingLotUiModel? lot)
    {
        SelectedLotItems.Clear();
        if (lot is null)
        {
            LotItemsDiscardPanel.Visibility = Visibility.Collapsed;
            return;
        }

        foreach (var item in lot.Items.Where(i => i.State == MeatAgingItemState.IN_CHAMBER))
        {
            SelectedLotItems.Add(new MeatDiscardAgingItemUiModel
            {
                ItemId = item.Id,
                ItemNumber = item.ItemNumber,
                CurrentWeightKg = item.CurrentWeightKg
            });
        }

        LotItemsDiscardPanel.Visibility = SelectedLotItems.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void DiscardBatch_Click(object sender, RoutedEventArgs e)
    {
        if (DiscardBatchComboBox.SelectedValue is not Guid batchId ||
            batchId == Guid.Empty ||
            string.IsNullOrWhiteSpace(DiscardReasonTextBox.Text))
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        var url = $"{ApiEndpoints.MeatProcessing.BATCHES}/{batchId}/{ApiEndpoints.MeatProcessing.DISCARD}";
        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(url, new
        {
            Reason = DiscardReasonTextBox.Text.Trim()
        });

        if (isSuccess)
        {
            SetStatus(KEY_MSG_BATCH_DISCARDED, Brushes.OrangeRed);
            DiscardBatchComboBox.SelectedValue = null;
            DiscardReasonTextBox.Clear();

            if (OnDataChangedAsync != null)
                await OnDataChangedAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, Brushes.Red);
        }
    }

    private async void DiscardAgingLotRow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Guid lotId } || lotId == Guid.Empty)
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        var reason = string.IsNullOrWhiteSpace(DiscardReasonTextBox.Text)
            ? DEFAULT_DISCARD_REASON
            : DiscardReasonTextBox.Text.Trim();

        var url = ApiEndpoints.MeatProcessing.DiscardAgingLot(lotId);
        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(
            url,
            new DiscardMeatAgingLotRequest(null, reason));

        if (isSuccess)
        {
            DiscardReasonTextBox.Clear();
            await LoadAgingLotsAsync();
            SetStatus(KEY_MSG_LOT_DISCARDED, Brushes.OrangeRed);

            if (OnDataChangedAsync != null)
                await OnDataChangedAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, Brushes.Red);
        }
    }

    private async void DiscardSelectedItems_Click(object sender, RoutedEventArgs e)
    {
        if (DiscardAgingLotsDataGrid.SelectedItem is not MeatDiscardAgingLotUiModel selectedLot)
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

        var reason = string.IsNullOrWhiteSpace(DiscardReasonTextBox.Text)
            ? DEFAULT_DISCARD_REASON
            : DiscardReasonTextBox.Text.Trim();

        var url = ApiEndpoints.MeatProcessing.DiscardAgingLotItems(selectedLot.LotId);
        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(
            url,
            new DiscardMeatAgingItemsRequest(selectedIds, reason));

        if (isSuccess)
        {
            DiscardReasonTextBox.Clear();
            await LoadAgingLotsAsync();
            SetStatus(KEY_MSG_LOT_DISCARDED, Brushes.OrangeRed);

            if (OnDataChangedAsync != null)
                await OnDataChangedAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, Brushes.Red);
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