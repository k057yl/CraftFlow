using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Fermentation.Windows;

public partial class CompleteFermentationWindow : Window
{
    public ObservableCollection<PackagingUnitRow> PackagingUnits { get; } = [];

    private readonly Guid _batchId;
    private readonly decimal _rawCost;
    private bool _isSyncingWeights;

    public CompleteFermentationWindow(
        Guid batchId,
        string batchNumber,
        string recipeName,
        decimal initialWeightKg,
        decimal rawCost)
    {
        InitializeComponent();

        _batchId = batchId;
        _rawCost = rawCost;

        BatchHeaderTextBlock.Text = batchNumber;
        RecipeInfoTextBlock.Text = recipeName;

        PackagingUnitsItemsControl.ItemsSource = PackagingUnits;

        _isSyncingWeights = true;
        CompleteBatchNameTextBox.Text = $"{batchNumber} ({Get("FERM_LABEL_FINISHED_PRODUCTS")})";
        ActualOutputQuantityTextBox.Text = initialWeightKg.ToString("0.##", CultureInfo.InvariantCulture);
        ActualUnitsCountTextBox.Text = "1";
        _isSyncingWeights = false;

        RebuildPackagingUnits(1, initialWeightKg);
        RecalculateCompletionCostUI();
    }

    private static bool TryParseDecimal(string text, out decimal result)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            result = 0;
            return false;
        }

        var normalized = text.Trim().Replace('.', ',');
        if (decimal.TryParse(normalized, out result)) return true;

        normalized = text.Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out result);
    }

    private void RebuildPackagingUnits(int count, decimal totalWeight)
    {
        if (PackagingUnits == null) return;
        _isSyncingWeights = true;
        try
        {
            PackagingUnits.Clear();
            if (count <= 0) return;

            decimal avg = count > 0 ? Math.Round(totalWeight / count, 3) : 0m;
            decimal distributed = 0m;

            for (int i = 1; i <= count; i++)
            {
                decimal w = (i == count) ? Math.Max(0m, Math.Round(totalWeight - distributed, 3)) : avg;
                distributed += w;

                PackagingUnits.Add(new PackagingUnitRow
                {
                    Index = i,
                    WeightText = w > 0 ? w.ToString("0.###", CultureInfo.InvariantCulture) : string.Empty
                });
            }
        }
        finally
        {
            _isSyncingWeights = false;
        }
    }

    private void UnitsCount_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isSyncingWeights || ActualUnitsCountTextBox == null) return;
        if (int.TryParse(ActualUnitsCountTextBox.Text.Trim(), out var count) && count > 0 && count <= 200)
        {
            TryParseDecimal(ActualOutputQuantityTextBox?.Text ?? string.Empty, out var totalWeight);
            RebuildPackagingUnits(count, totalWeight);
            RecalculateCompletionCostUI();
        }
    }

    private void TotalWeightManual_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isSyncingWeights || ActualOutputQuantityTextBox == null) return;
        if (TryParseDecimal(ActualOutputQuantityTextBox.Text, out var totalWeight) && totalWeight >= 0)
        {
            int count = PackagingUnits.Count > 0 ? PackagingUnits.Count : 1;
            RebuildPackagingUnits(count, totalWeight);
        }
        RecalculateCompletionCostUI();
    }

    private void DistributeWeightEvenly_Click(object sender, RoutedEventArgs e)
    {
        if (TryParseDecimal(ActualOutputQuantityTextBox.Text, out var totalWeight) && totalWeight > 0 && PackagingUnits.Count > 0)
        {
            RebuildPackagingUnits(PackagingUnits.Count, totalWeight);
            RecalculateCompletionCostUI();
        }
    }

    private void UnitItemWeight_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isSyncingWeights || ActualOutputQuantityTextBox == null) return;

        decimal sum = 0m;
        foreach (var unit in PackagingUnits)
        {
            if (TryParseDecimal(unit.WeightText, out var w) && w > 0)
                sum += w;
        }

        _isSyncingWeights = true;
        ActualOutputQuantityTextBox.Text = sum.ToString("0.###", CultureInfo.InvariantCulture);
        _isSyncingWeights = false;

        RecalculateCompletionCostUI();
    }

    private void CostInputs_Changed(object sender, RoutedEventArgs e)
    {
        RecalculateCompletionCostUI();
    }

    private void RecalculateCompletionCostUI()
    {
        if (TotalBatchCostTextBlock == null || UnitCostTextBlock == null) return;

        decimal overheadPercent = 0m;
        if (UseOverheadCheckBox?.IsChecked == true && TryParseDecimal(OverheadPercentageTextBox.Text, out var parsedOverhead))
            overheadPercent = parsedOverhead;

        decimal totalBatchCost = _rawCost + (_rawCost * (overheadPercent / 100m));

        if (!TryParseDecimal(ActualOutputQuantityTextBox?.Text ?? string.Empty, out var actualWeight) || actualWeight <= 0)
            actualWeight = 1m;

        decimal unitCostPerKg = totalBatchCost / actualWeight;

        TotalBatchCostTextBlock.Text = $"${totalBatchCost:F2}";
        UnitCostTextBlock.Text = $"(${unitCostPerKg:F2} / {Get("UI_UNIT_KG")})";
    }

    private async void CompleteFermentation_Click(object sender, RoutedEventArgs e)
    {
        var itemWeights = new List<decimal>();
        foreach (var unit in PackagingUnits)
        {
            if (!TryParseDecimal(unit.WeightText, out var w) || w <= 0)
            {
                SetStatus(string.Format(Get("FERM_ERR_INVALID_UNIT_WEIGHT_FMT"), unit.Label), Brushes.Red);
                return;
            }
            itemWeights.Add(w);
        }

        if (itemWeights.Count == 0)
        {
            SetStatus(Get("UI_ERR_INVALID_INPUT_FIELDS"), Brushes.Red);
            return;
        }

        decimal? overheadPercentage = null;
        if (UseOverheadCheckBox.IsChecked == true)
        {
            if (TryParseDecimal(OverheadPercentageTextBox.Text, out var parsedOverhead) && parsedOverhead >= 0)
            {
                overheadPercentage = parsedOverhead;
            }
            else
            {
                SetStatus(Get("UI_ERR_INVALID_INPUT_FIELDS"), Brushes.Red);
                return;
            }
        }

        decimal totalActualOutput = itemWeights.Sum();
        var customBatchName = CompleteBatchNameTextBox.Text?.Trim();
        var url = $"{FermentationConstants.BATCHES}/{_batchId}/{FermentationConstants.COMPLETE}";

        CompleteButton.IsEnabled = false;
        try
        {
            var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new
            {
                ActualOutputQuantity = totalActualOutput,
                UnitsCount = itemWeights.Count,
                OverheadPercentage = overheadPercentage,
                BatchNumber = string.IsNullOrWhiteSpace(customBatchName) ? null : customBatchName,
                ItemWeights = itemWeights
            });

            if (isSuccess)
            {
                DialogResult = true;
            }
            else
            {
                SetStatus(error, Brushes.Red);
            }
        }
        finally
        {
            CompleteButton.IsEnabled = true;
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