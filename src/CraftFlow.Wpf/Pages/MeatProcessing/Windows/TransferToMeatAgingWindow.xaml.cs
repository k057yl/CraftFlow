using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.MeatProcessing.Aging;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Windows;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.MeatProcessing.Windows;

public partial class TransferToMeatAgingWindow : Window
{
    private const string DEFAULT_UNITS_TEXT = "1";
    private const string KEY_ERR_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";

    public TransferToMeatAgingWindow(
        IEnumerable<LookupItem> batches,
        IEnumerable<LookupItem> agingChambers,
        Guid? preselectedBatchId = null)
    {
        InitializeComponent();

        var batchesList = batches.ToList();
        var chambersList = agingChambers.ToList();

        BatchesComboBox.ItemsSource = batchesList;
        AgingChambersComboBox.ItemsSource = chambersList;
        UnitsCountTextBox.Text = DEFAULT_UNITS_TEXT;

        if (preselectedBatchId.HasValue && batchesList.Any(b => b.Id == preselectedBatchId.Value))
            BatchesComboBox.SelectedValue = preselectedBatchId.Value;
        else if (batchesList.Count > 0)
            BatchesComboBox.SelectedIndex = 0;

        if (chambersList.Count > 0)
            AgingChambersComboBox.SelectedIndex = 0;
    }

    private async void Transfer_Click(object sender, RoutedEventArgs e)
    {
        if (BatchesComboBox.SelectedValue is not Guid batchId || batchId == Guid.Empty ||
            AgingChambersComboBox.SelectedValue is not Guid chamberId || chamberId == Guid.Empty ||
            !int.TryParse(UnitsCountTextBox.Text.Trim(), out var unitsCount) || unitsCount <= 0)
        {
            SetStatus(Get(KEY_ERR_INVALID_INPUT), Brushes.Red);
            return;
        }

        var url = ApiEndpoints.MeatProcessing.TransferToAging(batchId);

        TransferButton.IsEnabled = false;
        try
        {
            var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(
                url,
                new TransferMeatBatchToAgingRequest(chamberId, unitsCount, null, null));

            if (isSuccess)
                DialogResult = true;
            else
                SetStatus(error, Brushes.Red);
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