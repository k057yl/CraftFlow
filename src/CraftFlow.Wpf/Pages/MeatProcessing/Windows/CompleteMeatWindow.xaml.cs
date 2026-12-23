using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.MeatProcessing;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.MeatProcessing.Windows;

public partial class CompleteMeatWindow : Window
{
    private const string DEFAULT_UNITS_TEXT = "1";
    private const string PRICE_FORMAT = "F2";
    private const string WEIGHT_FORMAT = "0.###";
    private const string INITIAL_WEIGHT_FORMAT = "0.##";
    private const string DEFAULT_MIN_AGING_DAYS = "14";
    private const string BATCH_NAME_FMT = "{0} ({1})";
    private const string COST_DISPLAY_FMT = "${0}";
    private const string OVERHEAD_FORMAT = "0.##";
    private const string UNIT_COST_DISPLAY_FMT = "(${0} / {1})";
    private const int MAX_UNITS_COUNT = 200;

    private const string KEY_UNIT_KG = "UI_UNIT_KG";
    private const string KEY_FINISHED_PRODUCTS = "MEAT_LABEL_FINISHED_PRODUCTS";
    private const string KEY_ERR_UNIT_WEIGHT_FMT = "MEAT_ERR_INVALID_UNIT_WEIGHT_FMT";
    private const string KEY_ERR_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";

    public ObservableCollection<MeatPackagingUnitRow> PackagingUnits { get; } = [];
    public bool WasSentToAging { get; private set; }

    private readonly Guid _batchId;
    private readonly decimal _rawCost;
    private bool _isSyncingWeights;
    private bool _isSyncingPrice;
    private bool _isPriceManuallyEdited;

    public CompleteMeatWindow(
        Guid batchId,
        string batchNumber,
        string recipeName,
        decimal initialWeightKg,
        decimal rawCost,
        IEnumerable<LookupItem>? agingChambers = null,
        bool defaultRequiresAging = false,
        int? defaultMinAgingDays = null,
        int? defaultShelfLifeDays = null,
        decimal? defaultOverheadPercentage = null)
    {
        InitializeComponent();

        _batchId = batchId;
        _rawCost = rawCost;

        BatchHeaderTextBlock.Text = batchNumber;
        RecipeInfoTextBlock.Text = recipeName;

        PackagingUnitsItemsControl.ItemsSource = PackagingUnits;

        var chambersList = agingChambers?.ToList() ?? [];
        AgingChamberComboBox.ItemsSource = chambersList;
        if (chambersList.Count > 0)
            AgingChamberComboBox.SelectedIndex = 0;

        MinAgingDaysTextBox.Text = defaultMinAgingDays is > 0
            ? defaultMinAgingDays.Value.ToString(CultureInfo.InvariantCulture)
            : DEFAULT_MIN_AGING_DAYS;

        if (defaultOverheadPercentage.HasValue)
        {
            UseOverheadCheckBox.IsChecked = true;
            OverheadPercentageTextBox.Text = defaultOverheadPercentage.Value.ToString(OVERHEAD_FORMAT, CultureInfo.InvariantCulture);
        }

        if (defaultShelfLifeDays is > 0)
        {
            ExpirationDatePicker.SelectedDate = DateTime.Today.AddDays(defaultShelfLifeDays.Value);
        }

        RequiresAgingCheckBox.IsChecked = defaultRequiresAging;

        _isSyncingWeights = true;
        CompleteBatchNameTextBox.Text = string.Format(BATCH_NAME_FMT, batchNumber, Get(KEY_FINISHED_PRODUCTS));
        ActualOutputQuantityTextBox.Text = initialWeightKg.ToString(INITIAL_WEIGHT_FORMAT, CultureInfo.InvariantCulture);
        ActualUnitsCountTextBox.Text = DEFAULT_UNITS_TEXT;
        _isSyncingWeights = false;

        RebuildPackagingUnits(1, initialWeightKg);
        RecalculateCompletionCostUI();
    }

    private void RequiresAgingCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (AgingOptionsPanel == null || WarehouseOptionsPanel == null) return;

        bool requiresAging = RequiresAgingCheckBox.IsChecked == true;
        AgingOptionsPanel.Visibility = requiresAging ? Visibility.Visible : Visibility.Collapsed;
        WarehouseOptionsPanel.Visibility = requiresAging ? Visibility.Collapsed : Visibility.Visible;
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

            decimal avg = Math.Round(totalWeight / count, 3);
            decimal distributed = 0m;

            for (int i = 1; i <= count; i++)
            {
                decimal w = (i == count) ? Math.Max(0m, Math.Round(totalWeight - distributed, 3)) : avg;
                distributed += w;

                PackagingUnits.Add(new MeatPackagingUnitRow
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

        TotalBatchCostTextBlock.Text = string.Format(COST_DISPLAY_FMT, totalBatchCost.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture));
        UnitCostTextBlock.Text = string.Format(UNIT_COST_DISPLAY_FMT, unitCostPerKg.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture), Get(KEY_UNIT_KG));

        if (UnitPriceTextBox != null && !_isPriceManuallyEdited)
        {
            _isSyncingPrice = true;
            UnitPriceTextBox.Text = unitCostPerKg.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture);
            _isSyncingPrice = false;
        }
    }

    private async void CompleteMeat_Click(object sender, RoutedEventArgs e)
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

        bool requiresAging = RequiresAgingCheckBox.IsChecked == true;
        Guid? agingChamberId = null;
        int? minAgingDays = null;

        if (requiresAging)
        {
            if (AgingChamberComboBox.SelectedValue is not Guid chamberId || chamberId == Guid.Empty ||
                !int.TryParse(MinAgingDaysTextBox.Text.Trim(), out var parsedDays) || parsedDays < 0)
            {
                SetStatus(Get(KEY_ERR_INVALID_INPUT), Brushes.Red);
                return;
            }
            agingChamberId = chamberId;
            minAgingDays = parsedDays;
        }

        decimal totalActualOutput = itemWeights.Sum();
        var customBatchName = CompleteBatchNameTextBox.Text?.Trim();
        var url = $"{ApiEndpoints.MeatProcessing.BATCHES}/{_batchId}/{ApiEndpoints.MeatProcessing.COMPLETE}";

        CompleteButton.IsEnabled = false;
        try
        {
            var request = new CompleteMeatBatchRequest(
                ActualOutputQuantity: totalActualOutput,
                UnitsCount: itemWeights.Count,
                OverheadPercentage: overheadPercentage,
                BatchNumber: string.IsNullOrWhiteSpace(customBatchName) ? null : customBatchName,
                ItemWeights: itemWeights,
                UnitPrice: unitPrice,
                RequiresAging: requiresAging,
                MeatAgingChamberId: agingChamberId,
                MinAgingDays: minAgingDays,
                StorageLocationId: null,
                ExpirationDate: requiresAging ? null : ExpirationDatePicker.SelectedDate);

            var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, request);

            if (isSuccess)
            {
                WasSentToAging = requiresAging;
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