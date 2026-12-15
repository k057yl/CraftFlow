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
    private const string DEFAULT_UNITS_TEXT = "1";
    private const string PRICE_FORMAT = "F2";
    private const string WEIGHT_FORMAT = "0.###";
    private const string INITIAL_WEIGHT_FORMAT = "0.##";
    private const int MAX_UNITS_COUNT = 200;

    private const string KEY_UNIT_KG = "UI_UNIT_KG";
    private const string KEY_FINISHED_PRODUCTS = "FERM_LABEL_FINISHED_PRODUCTS";
    private const string KEY_ERR_UNIT_WEIGHT_FMT = "FERM_ERR_INVALID_UNIT_WEIGHT_FMT";
    private const string KEY_ERR_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";

    public ObservableCollection<PackagingUnitRow> PackagingUnits { get; } = [];

    private readonly Guid _batchId;
    private readonly decimal _rawCost;
    private bool _isSyncingWeights;
    private bool _isSyncingPrice;
    private bool _isPriceManuallyEdited;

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
        CompleteBatchNameTextBox.Text = $"{batchNumber} ({Get(KEY_FINISHED_PRODUCTS)})";
        ActualOutputQuantityTextBox.Text = initialWeightKg.ToString(INITIAL_WEIGHT_FORMAT, CultureInfo.InvariantCulture);
        ActualUnitsCountTextBox.Text = DEFAULT_UNITS_TEXT;
        _isSyncingWeights = false;

        RebuildPackagingUnits(1, initialWeightKg);
        RecalculateCompletionCostUI();
    }

    private static bool TryParseDecimal(string text, out decimal result)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            result = 0m;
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
                    WeightText = w > 0 ? w.ToString(WEIGHT_FORMAT, CultureInfo.InvariantCulture) : string.Empty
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
        if (int.TryParse(ActualUnitsCountTextBox.Text.Trim(), out var count) && count > 0 && count <= MAX_UNITS_COUNT)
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
        ActualOutputQuantityTextBox.Text = sum.ToString(WEIGHT_FORMAT, CultureInfo.InvariantCulture);
        _isSyncingWeights = false;

        RecalculateCompletionCostUI();
    }

    private void CostInputs_Changed(object sender, RoutedEventArgs e)
    {
        RecalculateCompletionCostUI();
    }

    private void UnitPriceTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isSyncingPrice)
            _isPriceManuallyEdited = true;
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

        TotalBatchCostTextBlock.Text = $"${totalBatchCost.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture)}";
        UnitCostTextBlock.Text = $"(${unitCostPerKg.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture)} / {Get(KEY_UNIT_KG)})";

        if (UnitPriceTextBox != null && !_isPriceManuallyEdited)
        {
            _isSyncingPrice = true;
            UnitPriceTextBox.Text = unitCostPerKg.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture);
            _isSyncingPrice = false;
        }
    }

    private async void CompleteFermentation_Click(object sender, RoutedEventArgs e)
    {
        var itemWeights = new List<decimal>();
        foreach (var unit in PackagingUnits)
        {
            if (!TryParseDecimal(unit.WeightText, out var w) || w <= 0)
            {
                SetStatus(string.Format(Get(KEY_ERR_UNIT_WEIGHT_FMT), unit.Label), Brushes.Red);
                return;
            }
            itemWeights.Add(w);
        }

        if (itemWeights.Count == 0)
        {
            SetStatus(Get(KEY_ERR_INVALID_INPUT), Brushes.Red);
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
                SetStatus(Get(KEY_ERR_INVALID_INPUT), Brushes.Red);
                return;
            }
        }

        decimal? unitPrice = null;
        if (UnitPriceTextBox != null && !string.IsNullOrWhiteSpace(UnitPriceTextBox.Text))
        {
            if (TryParseDecimal(UnitPriceTextBox.Text, out var parsedPrice) && parsedPrice > 0)
            {
                unitPrice = parsedPrice;
            }
            else
            {
                SetStatus(Get(KEY_ERR_INVALID_INPUT), Brushes.Red);
                return;
            }
        }

        decimal totalActualOutput = itemWeights.Sum();
        var customBatchName = CompleteBatchNameTextBox.Text?.Trim();
        var url = $"{ApiEndpoints.Fermentation.BATCHES}/{_batchId}/{ApiEndpoints.Fermentation.COMPLETE}";

        CompleteButton.IsEnabled = false;
        try
        {
            var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new
            {
                ActualOutputQuantity = totalActualOutput,
                UnitsCount = itemWeights.Count,
                OverheadPercentage = overheadPercentage,
                BatchNumber = string.IsNullOrWhiteSpace(customBatchName) ? null : customBatchName,
                ItemWeights = itemWeights,
                UnitPrice = unitPrice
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