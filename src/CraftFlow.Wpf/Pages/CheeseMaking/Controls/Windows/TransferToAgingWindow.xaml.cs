using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.CheeseMaking;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.CheeseMaking.Controls.Windows;

public partial class TransferToAgingWindow : Window
{
    private const int MAX_BATCH_NAME_LENGTH = 85;
    private const string KEY_ERR_INVALID_INPUT = "UI_MSG_INVALID_INPUT_FIELDS";
    private const string KEY_ERR_MAX_NAME_FMT = "CHEESE_AGING_ERR_MAX_NAME_LENGTH_FMT";

    public TransferToAgingWindow(
        IEnumerable<BatchReadyForAgingDto> completedBatches,
        IEnumerable<LookupItem> agingChambers,
        Guid? preselectedBatchId = null)
    {
        InitializeComponent();

        var batchesList = completedBatches.ToList();
        var chambersList = agingChambers.ToList();

        CompletedBatchesComboBox.ItemsSource = batchesList;
        AgingChambersComboBox.ItemsSource = chambersList;

        if (preselectedBatchId.HasValue && batchesList.Any(b => b.Id == preselectedBatchId.Value))
            CompletedBatchesComboBox.SelectedValue = preselectedBatchId.Value;
        else if (batchesList.Count > 0)
            CompletedBatchesComboBox.SelectedIndex = 0;

        if (chambersList.Count > 0)
            AgingChambersComboBox.SelectedIndex = 0;
    }

    private void CompletedBatchesComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CompletedBatchesComboBox.SelectedItem is BatchReadyForAgingDto selectedBatch)
        {
            MinAgingDaysTextBox.Text = selectedBatch.DefaultAgingDays.ToString();
            AgingLotNameTextBox.Text = selectedBatch.Name;
        }
        else
        {
            MinAgingDaysTextBox.Clear();
            AgingLotNameTextBox.Clear();
        }
    }

    private async void Transfer_Click(object sender, RoutedEventArgs e)
    {
        if (CompletedBatchesComboBox.SelectedItem is not BatchReadyForAgingDto selectedBatch ||
            AgingChambersComboBox.SelectedValue is not Guid chamberId ||
            !int.TryParse(MinAgingDaysTextBox.Text.Trim(), out var minDays) ||
            minDays < 0)
        {
            SetStatus(Get(KEY_ERR_INVALID_INPUT), Brushes.Red);
            return;
        }

        var customLotName = AgingLotNameTextBox.Text?.Trim();
        if (!string.IsNullOrEmpty(customLotName) && customLotName.Length > MAX_BATCH_NAME_LENGTH)
        {
            SetStatus(string.Format(Get(KEY_ERR_MAX_NAME_FMT), MAX_BATCH_NAME_LENGTH), Brushes.Red);
            return;
        }

        TransferButton.IsEnabled = false;
        try
        {
            var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.CheeseMaking.AGING_LOTS_TRANSFER, new
            {
                ProductionBatchId = selectedBatch.Id,
                AgingChamberId = chamberId,
                MinAgingDays = minDays,
                UnitsCount = selectedBatch.UnitsCount,
                CustomBatchNumber = string.IsNullOrWhiteSpace(customLotName) ? null : customLotName,
                StorageLocationId = (Guid?)null
            });

            if (isSuccess)
            {
                DialogResult = true;
            }
            else
            {
                SetStatus(contentOrError, Brushes.Red);
            }
        }
        finally
        {
            TransferButton.IsEnabled = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void SetStatus(string text, Brush color)
    {
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = text;
    }
}