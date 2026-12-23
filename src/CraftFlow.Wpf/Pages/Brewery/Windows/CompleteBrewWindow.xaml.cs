using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Brewery.Windows;

public partial class CompleteBrewWindow : Window
{
    private const string DEFAULT_UNITS_TEXT = "1";
    private const string PRICE_FORMAT = "F2";
    private const string VOLUME_FORMAT = "0.###";
    private const string INITIAL_VOLUME_FORMAT = "0.##";
    private const string DEFAULT_MIN_AGING_DAYS = "14";
    private const string BATCH_NAME_FMT = "{0} ({1})";
    private const string COST_DISPLAY_FMT = "${0}";
    private const string OVERHEAD_FORMAT = "0.##";
    private const string UNIT_COST_DISPLAY_FMT = "(${0} / {1})";
    private const int MAX_UNITS_COUNT = 200;

    private const string KEY_UNIT_LITERS = "UI_UNIT_LITERS";
    private const string KEY_FINISHED_PRODUCTS = "BREW_LABEL_FINISHED_PRODUCTS";
    private const string KEY_ERR_UNIT_VOLUME_FMT = "BREW_ERR_INVALID_UNIT_VOLUME_FMT";
    private const string KEY_ERR_INVALID_INPUT = "UI_ERR_INVALID_INPUT_FIELDS";

    public ObservableCollection<BrewPackagingUnitRow> PackagingUnits { get; } = [];
    public bool WasSentToAging { get; private set; }

    private readonly Guid _batchId;
    private readonly decimal _rawCost;
    private bool _isSyncingWeights;
    private bool _isSyncingPrice;
    private bool _isPriceManuallyEdited;

    public CompleteBrewWindow(
        Guid batchId,
        string batchNumber,
        string recipeName,
        decimal plannedVolumeLiters,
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
        ActualOutputQuantityTextBox.Text = plannedVolumeLiters.ToString(INITIAL_VOLUME_FORMAT, CultureInfo.InvariantCulture);
        ActualUnitsCountTextBox.Text = DEFAULT_UNITS_TEXT;
        _isSyncingWeights = false;

        RebuildPackagingUnits(1, plannedVolumeLiters);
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

    private void RebuildPackagingUnits(int count, decimal totalVolume)
    {
        if (PackagingUnits == null) return;
        _isSyncingWeights = true;
        try
        {
            PackagingUnits.Clear();
            if (count <= 0) return;

            decimal avg = count > 0 ? Math.Round(totalVolume / count, 3) : 0m;
            decimal distributed = 0m;

            for (int i = 1; i <= count; i++)
            {
                decimal v = (i == count) ? Math.Max(0m, Math.Round(totalVolume - distributed, 3)) : avg;
                distributed += v;

                PackagingUnits.Add(new BrewPackagingUnitRow
                {
                    Index = i,
                    WeightText = v > 0 ? v.ToString(VOLUME_FORMAT, CultureInfo.InvariantCulture) : string.Empty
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
            TryParseDecimal(ActualOutputQuantityTextBox?.Text ?? string.Empty, out var totalVolume);
            RebuildPackagingUnits(count, totalVolume);
            RecalculateCompletionCostUI();
        }
    }

    private void TotalVolumeManual_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isSyncingWeights || ActualOutputQuantityTextBox == null) return;
        if (TryParseDecimal(ActualOutputQuantityTextBox.Text, out var totalVolume) && totalVolume >= 0)
        {
            int count = PackagingUnits.Count > 0 ? PackagingUnits.Count : 1;
            RebuildPackagingUnits(count, totalVolume);
        }
        RecalculateCompletionCostUI();
    }

    private void DistributeVolumeEvenly_Click(object sender, RoutedEventArgs e)
    {
        if (TryParseDecimal(ActualOutputQuantityTextBox.Text, out var totalVolume) && totalVolume > 0 && PackagingUnits.Count > 0)
        {
            RebuildPackagingUnits(PackagingUnits.Count, totalVolume);
            RecalculateCompletionCostUI();
        }
    }

    private void UnitItemVolume_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isSyncingWeights || ActualOutputQuantityTextBox == null) return;

        decimal sum = 0m;
        foreach (var unit in PackagingUnits)
        {
            if (TryParseDecimal(unit.WeightText, out var v) && v > 0)
                sum += v;
        }

        _isSyncingWeights = true;
        ActualOutputQuantityTextBox.Text = sum.ToString(VOLUME_FORMAT, CultureInfo.InvariantCulture);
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

        if (!TryParseDecimal(ActualOutputQuantityTextBox?.Text ?? string.Empty, out var actualVolume) || actualVolume <= 0)
            actualVolume = 1m;

        decimal unitCostPerLiter = totalBatchCost / actualVolume;

        TotalBatchCostTextBlock.Text = string.Format(COST_DISPLAY_FMT, totalBatchCost.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture));
        UnitCostTextBlock.Text = string.Format(UNIT_COST_DISPLAY_FMT, unitCostPerLiter.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture), Get(KEY_UNIT_LITERS));

        if (UnitPriceTextBox != null && !_isPriceManuallyEdited)
        {
            _isSyncingPrice = true;
            UnitPriceTextBox.Text = unitCostPerLiter.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture);
            _isSyncingPrice = false;
        }
    }

    private async void CompleteBrew_Click(object sender, RoutedEventArgs e)
    {
        var itemWeights = new List<decimal>();
        foreach (var unit in PackagingUnits)
        {
            if (!TryParseDecimal(unit.WeightText, out var v) || v <= 0)
            {
                SetStatus(string.Format(Get(KEY_ERR_UNIT_VOLUME_FMT), unit.Label), Brushes.Red);
                return;
            }
            itemWeights.Add(v);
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
        var url = $"{ApiEndpoints.Brewery.BATCHES}/{_batchId}/{ApiEndpoints.Brewery.COMPLETE}";

        CompleteButton.IsEnabled = false;
        try
        {
            var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(url, new
            {
                BrewBatchId = _batchId,
                ActualOutputQuantity = totalActualOutput,
                UnitsCount = itemWeights.Count,
                OverheadPercentage = overheadPercentage,
                BatchNumber = string.IsNullOrWhiteSpace(customBatchName) ? null : customBatchName,
                ItemWeights = itemWeights,
                UnitPrice = unitPrice,
                RequiresAging = requiresAging,
                AgingChamberId = agingChamberId,
                MinAgingDays = minAgingDays,
                ExpirationDate = requiresAging ? null : ExpirationDatePicker.SelectedDate
            });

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