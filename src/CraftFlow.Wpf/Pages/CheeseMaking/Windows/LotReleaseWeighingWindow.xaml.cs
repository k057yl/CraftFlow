using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.CheeseMaking.Controls.Windows;

public partial class LotReleaseWeighingWindow : Window
{
    private const int MAX_BATCH_NAME_LENGTH = 85;
    private const string ZERO_COST_DISPLAY = " 0.00";
    private const string SEGMENT_LOCATIONS = "locations";

    private const string KEY_LOT_FMT = "CHEESE_WEIGH_WIN_LOT_FMT";
    private const string KEY_CHAMBER_FMT = "CHEESE_WEIGH_WIN_CHAMBER_FMT";
    private const string KEY_UNIT_KG = "UI_UNIT_KG";
    private const string KEY_UNIT_PCS = "UI_UNIT_PCS";
    private const string KEY_SHRINKAGE_FMT = "CHEESE_WEIGH_WIN_SHRINKAGE_FMT";
    private const string KEY_SHRINKAGE_EMPTY = "CHEESE_WEIGH_WIN_SHRINKAGE_EMPTY";
    private const string KEY_ERR_SELECT_WAREHOUSE = "CHEESE_AGING_ERR_SELECT_WAREHOUSE";
    private const string KEY_ERR_MAX_NAME_FMT = "CHEESE_AGING_ERR_MAX_NAME_LENGTH_FMT";
    private const string KEY_ERR_NO_VALID_HEADS = "CHEESE_WEIGH_WIN_ERR_NO_VALID_HEADS";
    private const string KEY_ERR_TITLE = "CHEESE_WEIGH_WIN_ERR_TITLE";

    public ObservableCollection<CheeseHeadItemModel> CheeseHeads { get; } = [];
    public ObservableCollection<StorageLocationDto> TargetStorageLocations { get; } = [];

    public decimal TotalWeight => CheeseHeads.Where(h => !h.IsDiscarded && h.Weight > 0).Sum(h => h.Weight);
    public int ValidUnitsCount => CheeseHeads.Count(h => !h.IsDiscarded && h.Weight > 0);
    public List<decimal> ValidHeadWeights => CheeseHeads.Where(h => !h.IsDiscarded && h.Weight > 0).Select(h => h.Weight).ToList();
    public List<Guid> DiscardedItemIds => CheeseHeads.Where(h => h.IsDiscarded && h.ItemId != Guid.Empty).Select(h => h.ItemId).ToList();
    public decimal UnitPrice { get; private set; }
    public DateTime? ExpirationDate => ExpirationDatePicker.SelectedDate;
    public Guid TargetWarehouseId => TargetWarehousesComboBox.SelectedValue is Guid id ? id : Guid.Empty;
    public string? CustomBatchNumber => string.IsNullOrWhiteSpace(ReleaseLotNameTextBox.Text) ? null : ReleaseLotNameTextBox.Text.Trim();
    public List<Guid> SelectedStorageLocationIds => TargetStorageLocationsListBox.SelectedItems
        .OfType<StorageLocationDto>()
        .Select(l => l.Id)
        .ToList();

    private readonly decimal _totalBatchCost;

    public LotReleaseWeighingWindow(
        string lotName,
        string chamberName,
        decimal totalBatchCost,
        int initialUnitsCount,
        IEnumerable<LookupItem> warehouses,
        IReadOnlyList<GetAgingLotItemDto>? items = null)
    {
        InitializeComponent();

        _totalBatchCost = totalBatchCost;

        LotNameTextBlock.Text = string.Format(Get(KEY_LOT_FMT), lotName);
        ChamberInfoTextBlock.Text = string.Format(Get(KEY_CHAMBER_FMT), chamberName);
        ReleaseLotNameTextBox.Text = lotName;

        var warehousesList = warehouses.ToList();
        TargetWarehousesComboBox.ItemsSource = warehousesList;
        TargetStorageLocationsListBox.ItemsSource = TargetStorageLocations;
        ItemsDataGrid.ItemsSource = CheeseHeads;

        if (warehousesList.Count > 0)
            TargetWarehousesComboBox.SelectedIndex = 0;

        var activeItems = items?.Where(i => i.State == (int)AgingItemState.IN_CHAMBER).ToList();

        if (activeItems != null && activeItems.Count > 0)
        {
            foreach (var item in activeItems)
            {
                CheeseHeads.Add(new CheeseHeadItemModel
                {
                    ItemId = item.Id,
                    ItemCode = item.ItemNumber,
                    InitialWeight = item.InitialWeight,
                    Weight = item.CurrentWeight > 0 ? item.CurrentWeight : item.InitialWeight
                });
            }
        }
        else
        {
            for (int i = 1; i <= Math.Max(1, initialUnitsCount); i++)
            {
                CheeseHeads.Add(new CheeseHeadItemModel
                {
                    ItemCode = $"{lotName}-#{i:D2}",
                    InitialWeight = 0m,
                    Weight = 0m
                });
            }
        }

        RecalculateSummary();
    }

    private async void TargetWarehousesComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        TargetStorageLocations.Clear();
        if (TargetWarehousesComboBox.SelectedValue is Guid warehouseId && warehouseId != Guid.Empty)
        {
            try
            {
                var locations = await ApiService.Instance.GetAsync<List<StorageLocationDto>>(
                    $"{ApiEndpoints.Inventory.WAREHOUSES}/{SEGMENT_LOCATIONS}?warehouseId={warehouseId}");
                locations?.ForEach(TargetStorageLocations.Add);
            }
            catch { }
        }
    }

    private void ItemsDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(RecalculateSummary), System.Windows.Threading.DispatcherPriority.Background);
    }

    private void CheckBox_Click(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(RecalculateSummary), System.Windows.Threading.DispatcherPriority.Background);
    }

    private void RecalculateSummary()
    {
        var validHeads = CheeseHeads.Where(h => !h.IsDiscarded && h.Weight > 0).ToList();
        var totalWeight = validHeads.Sum(h => h.Weight);
        var initialWeight = validHeads.Sum(h => h.InitialWeight);
        var validCount = validHeads.Count;
        var kgUnit = Get(KEY_UNIT_KG);
        var pcsUnit = Get(KEY_UNIT_PCS);

        TotalUnitsTextBlock.Text = $"{validCount} {pcsUnit}";
        InitialTotalWeightTextBlock.Text = $"{initialWeight:N3} {kgUnit}";
        TotalWeightTextBlock.Text = $"{totalWeight:N3} {kgUnit}";

        if (initialWeight > 0 && totalWeight > 0)
        {
            var shrinkagePct = ((initialWeight - totalWeight) / initialWeight) * 100m;
            var lossKg = Math.Max(0, initialWeight - totalWeight);
            TotalShrinkageTextBlock.Text = string.Format(Get(KEY_SHRINKAGE_FMT), shrinkagePct, lossKg, kgUnit);
        }
        else
        {
            TotalShrinkageTextBlock.Text = Get(KEY_SHRINKAGE_EMPTY);
        }

        if (totalWeight > 0)
        {
            var calculatedCost = _totalBatchCost > 0 ? _totalBatchCost / totalWeight : 0m;
            CalculatedCostTextBlock.Text = $"${calculatedCost:F2}";

            if (string.IsNullOrWhiteSpace(UnitPriceTextBox.Text))
            {
                UnitPriceTextBox.Text = calculatedCost.ToString("F2", CultureInfo.InvariantCulture);
            }
        }
        else
        {
            CalculatedCostTextBlock.Text = ZERO_COST_DISPLAY;
        }
    }

    private void AddDays_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int days))
        {
            ExpirationDatePicker.SelectedDate = DateTime.Today.AddDays(days);
        }
    }

    private void ClearDate_Click(object sender, RoutedEventArgs e)
    {
        ExpirationDatePicker.SelectedDate = null;
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (TargetWarehouseId == Guid.Empty)
        {
            MessageBox.Show(
                Get(KEY_ERR_SELECT_WAREHOUSE),
                Get(KEY_ERR_TITLE),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (!string.IsNullOrEmpty(CustomBatchNumber) && CustomBatchNumber.Length > MAX_BATCH_NAME_LENGTH)
        {
            MessageBox.Show(
                string.Format(Get(KEY_ERR_MAX_NAME_FMT), MAX_BATCH_NAME_LENGTH),
                Get(KEY_ERR_TITLE),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (ValidUnitsCount == 0 || TotalWeight <= 0)
        {
            MessageBox.Show(
                Get(KEY_ERR_NO_VALID_HEADS),
                Get(KEY_ERR_TITLE),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        decimal.TryParse(UnitPriceTextBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var price);
        UnitPrice = price;

        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}