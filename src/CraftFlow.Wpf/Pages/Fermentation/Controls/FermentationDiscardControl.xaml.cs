using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Fermentation.Controls;

public partial class FermentationDiscardControl : UserControl
{
    private const string KEY_ERR_INVALID_INPUT = "UI_MSG_INVALID_INPUT_FIELDS";
    private const string KEY_MSG_BATCH_DISCARDED = "FERM_DISCARD_MSG_SUCCESS";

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

    public TextBlock? StatusTextBlock { get; set; }
    public Func<Task>? OnDataChangedAsync { get; set; }

    public FermentationDiscardControl()
    {
        InitializeComponent();
        DiscardBatchComboBox.ItemsSource = ActiveBatches;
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

        var url = $"{ApiEndpoints.Fermentation.BATCHES}/{batchId}/{ApiEndpoints.Fermentation.DISCARD}";
        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(url, new
        {
            FermentationBatchId = batchId,
            Reason = DiscardReasonTextBox.Text.Trim()
        });

        if (isSuccess)
        {
            SetStatus(KEY_MSG_BATCH_DISCARDED, Brushes.OrangeRed);

            DiscardBatchComboBox.SelectedValue = null;
            DiscardReasonTextBox.Clear();

            if (OnDataChangedAsync != null)
            {
                await OnDataChangedAsync();
            }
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

    private void SetStatusRaw(string rawText, Brush color)
    {
        if (StatusTextBlock == null) return;
        StatusTextBlock.Foreground = color;
        StatusTextBlock.Text = rawText;
    }
}