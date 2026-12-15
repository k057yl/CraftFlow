using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.SharedKernel.Dtos.CheeseMaking.Aging;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Pages.CheeseMaking.Controls.Windows;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.CheeseMaking.Controls;

public partial class AgingControl : UserControl
{
    private const string SEGMENT_ITEMS = "items";
    private const string KEY_MSG_TRANSFER_SUCCESS = "CHEESE_AGING_MSG_TRANSFER_SUCCESS";
    private const string KEY_ERR_SELECT_LOT = "CHEESE_AGING_ERR_SELECT_LOT";
    private const string KEY_MSG_RELEASE_SUCCESS = "CHEESE_AGING_MSG_RELEASE_SUCCESS";
    private const string KEY_ERR_DATA_LOAD_FMT = "UI_ERR_DATA_LOAD_FMT";

    public ObservableCollection<LookupItem> Warehouses { get; set; } = [];
    public ObservableCollection<BatchReadyForAgingDto> CompletedBatches { get; set; } = [];
    public ObservableCollection<LookupItem> AgingChambers { get; set; } = [];

    private ObservableCollection<LookupItem> _activeAgingLots = [];
    public ObservableCollection<LookupItem> ActiveAgingLots
    {
        get => _activeAgingLots;
        set { _activeAgingLots = value; ActiveAgingLotsComboBox.ItemsSource = _activeAgingLots; }
    }

    private ObservableCollection<AgingLotSummaryDto> _agingLotsSummary = [];
    public ObservableCollection<AgingLotSummaryDto> AgingLotsSummary
    {
        get => _agingLotsSummary;
        set { _agingLotsSummary = value; AgingLotsDataGrid.ItemsSource = _agingLotsSummary; }
    }

    public TextBlock? StatusTextBlock { get; set; }
    public CheeseMakingPage? ParentPage { get; set; }

    public AgingControl()
    {
        InitializeComponent();

        AgingLotsDataGrid.ItemsSource = AgingLotsSummary;
        ActiveAgingLotsComboBox.ItemsSource = ActiveAgingLots;
    }

    private async void OpenTransferWindow_Click(object sender, RoutedEventArgs e)
    {
        await OpenTransferWindowAsync();
    }

    public async Task OpenTransferWindowAsync(Guid? preselectedBatchId = null)
    {
        var window = new TransferToAgingWindow(CompletedBatches, AgingChambers, preselectedBatchId)
        {
            Owner = Window.GetWindow(this)
        };

        if (window.ShowDialog() == true)
        {
            SetStatus(KEY_MSG_TRANSFER_SUCCESS, Brushes.Green);

            if (ParentPage != null)
            {
                await ParentPage.LoadDataExternalAsync();
            }
        }
    }

    private void AgingLotsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AgingLotsDataGrid.SelectedItem is AgingLotSummaryDto selectedLot)
        {
            ActiveAgingLotsComboBox.SelectedValue = selectedLot.LotId;
        }
    }

    private async void ReleaseFromAging_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveAgingLotsComboBox.SelectedValue is not Guid lotId)
        {
            SetStatus(KEY_ERR_SELECT_LOT, Brushes.Red);
            return;
        }

        var details = await ApiService.Instance.GetAsync<GetAgingLotDetailsDto>($"{ApiEndpoints.Aging.LOTS_ACTIVE}/{lotId}");
        if (details == null) return;

        var items = await ApiService.Instance.GetAsync<List<GetAgingLotItemDto>>($"{ApiEndpoints.Aging.LOTS_ACTIVE}/{lotId}/{SEGMENT_ITEMS}");

        var selectedLotName = (ActiveAgingLotsComboBox.SelectedItem as LookupItem)?.Name ?? string.Empty;
        var selectedChamberName = AgingLotsSummary.FirstOrDefault(l => l.LotId == lotId)?.ChamberName ?? string.Empty;

        var weighWindow = new LotReleaseWeighingWindow(
            selectedLotName,
            selectedChamberName,
            details.TotalBatchCost,
            details.UnitsCount,
            Warehouses,
            items
        )
        {
            Owner = Window.GetWindow(this)
        };

        if (weighWindow.ShowDialog() == true)
        {
            var response = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Aging.LOTS_RELEASE, new
            {
                AgingLotId = lotId,
                TargetWarehouseId = weighWindow.TargetWarehouseId,
                ActualFinalQuantity = weighWindow.TotalWeight,
                UnitsCount = weighWindow.ValidUnitsCount,
                UnitPrice = weighWindow.UnitPrice,
                CustomBatchNumber = weighWindow.CustomBatchNumber,
                StorageLocationIds = weighWindow.SelectedStorageLocationIds.Count > 0 ? weighWindow.SelectedStorageLocationIds : null,
                HeadWeights = weighWindow.ValidHeadWeights,
                DiscardedItemIds = weighWindow.DiscardedItemIds.Count > 0 ? weighWindow.DiscardedItemIds : null,
                ExpirationDate = weighWindow.ExpirationDate
            });

            if (response.IsSuccess)
            {
                SetStatus(KEY_MSG_RELEASE_SUCCESS, Brushes.Green);

                if (ParentPage != null)
                {
                    await ParentPage.LoadDataExternalAsync();
                }
            }
            else
            {
                SetStatusFormatted(KEY_ERR_DATA_LOAD_FMT, Brushes.Red, response.ContentOrError);
            }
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
        var format = Get(resourceKey);
        StatusTextBlock.Text = string.Format(format, args);
    }
}