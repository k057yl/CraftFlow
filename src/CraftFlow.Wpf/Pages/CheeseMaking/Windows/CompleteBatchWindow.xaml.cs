using CraftFlow.Wpf.Models;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.CheeseMaking.Controls.Windows;

public partial class CompleteBatchWindow : Window
{
    private const string DEFAULT_HEAD_PREFIX = "HEAD";
    private const int MAX_HEADS_COUNT = 200;
    private const string PRICE_FORMAT = "F2";
    private const string WEIGHT_FORMAT = "0.###";
    private const string OVERHEAD_FORMAT = "0.##";
    private const string KEY_DEVIATION_FMT = "CHEESE_COMPLETE_WIN_DEVIATION_FMT";
    private const string SIGN_PLUS = "+";
    private const decimal CRITICAL_LOSS_PCT = -5m;
    private const string RES_SUCCESS_BRUSH = "SuccessBrush";
    private const string RES_WARNING_BRUSH = "WarningBrush";
    private const string RES_DANGER_BRUSH = "DangerBrush";

    private const string KEY_UNIT_KG = "UI_UNIT_KG";
    private const string KEY_RECIPE_FMT = "CHEESE_COMPLETE_WIN_RECIPE_FMT";
    private const string KEY_PLANNED_FMT = "CHEESE_COMPLETE_WIN_PLANNED_FMT";
    private const string KEY_ERR_INVALID_WEIGHT = "CHEESE_COMPLETE_WIN_ERR_INVALID_TOTAL_WEIGHT";
    private const string KEY_ERR_NO_WEIGHT = "CHEESE_COMPLETE_WIN_ERR_NO_WEIGHT";
    private const string KEY_ERR_INVALID_OVERHEAD = "CHEESE_COMPLETE_WIN_ERR_INVALID_OVERHEAD";
    private const string KEY_ERR_INVALID_PRICE = "UI_MSG_INVALID_INPUT_FIELDS";
    private const string KEY_ERR_TITLE = "CHEESE_WEIGH_WIN_ERR_TITLE";

    public ObservableCollection<CheeseHeadItemModel> CheeseHeads { get; } = [];

    public string CustomBatchNumber => BatchNumberTextBox.Text.Trim();
    public decimal TotalWeight => CheeseHeads.Where(h => h.Weight > 0).Sum(h => h.Weight);
    public int UnitsCount => CheeseHeads.Count(h => h.Weight > 0);
    public List<decimal> HeadWeights => CheeseHeads.Where(h => h.Weight > 0).Select(h => h.Weight).ToList();
    public decimal? OverheadPercentage { get; private set; }
    public decimal? UnitPrice { get; private set; }
    public DateTime? ExpirationDate => ExpirationDatePicker.SelectedDate;

    private readonly decimal _rawMaterialCost;
    private readonly decimal _plannedOutput;
    private bool _isRebuilding;
    private bool _isSyncingPrice;
    private bool _isPriceManuallyEdited;

    public CompleteBatchWindow(
        string batchName,
        string recipeName,
        decimal plannedOutput,
        decimal rawMaterialCost,
        decimal? existingOverheadPercentage = null,
        int? defaultShelfLifeDays = null)
    {
        InitializeComponent();

        _rawMaterialCost = rawMaterialCost;
        _plannedOutput = plannedOutput;

        var kgUnit = Get(KEY_UNIT_KG);
        RecipeTitleTextBlock.Text = string.Format(Get(KEY_RECIPE_FMT), recipeName);
        PlannedInfoTextBlock.Text = string.Format(Get(KEY_PLANNED_FMT), plannedOutput, kgUnit);
        BatchNumberTextBox.Text = batchName;

        if (existingOverheadPercentage.HasValue)
        {
            UseOverheadCheckBox.IsChecked = true;
            OverheadPercentageTextBox.Text = existingOverheadPercentage.Value.ToString(OVERHEAD_FORMAT, CultureInfo.InvariantCulture);
        }

        if (defaultShelfLifeDays is > 0)
        {
            ExpirationDatePicker.SelectedDate = DateTime.Today.AddDays(defaultShelfLifeDays.Value);
        }

        HeadsDataGrid.ItemsSource = CheeseHeads;

        TotalWeightInputTextBox.Text = plannedOutput > 0
            ? plannedOutput.ToString(WEIGHT_FORMAT, CultureInfo.InvariantCulture)
            : string.Empty;

        RebuildHeads(1, plannedOutput);
        RecalculateSummary();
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

    private void RebuildHeads(int count, decimal totalWeight)
    {
        if (CheeseHeads == null) return;
        _isRebuilding = true;
        try
        {
            CheeseHeads.Clear();
            if (count <= 0) return;

            decimal avg = Math.Round(totalWeight / count, 3);
            decimal distributed = 0m;
            var prefix = string.IsNullOrWhiteSpace(BatchNumberTextBox.Text) ? DEFAULT_HEAD_PREFIX : BatchNumberTextBox.Text.Trim();

            for (int i = 1; i <= count; i++)
            {
                decimal weight = (i == count)
                    ? Math.Max(0m, Math.Round(totalWeight - distributed, 3))
                    : avg;

                distributed += weight;

                CheeseHeads.Add(new CheeseHeadItemModel
                {
                    ItemCode = $"{prefix}-{i:D2}",
                    InitialWeight = weight,
                    Weight = weight
                });
            }
        }
        finally
        {
            _isRebuilding = false;
        }
    }

    private void UnitsCountTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isRebuilding || UnitsCountTextBox == null) return;

        if (int.TryParse(UnitsCountTextBox.Text.Trim(), out int count) && count > 0 && count <= MAX_HEADS_COUNT)
        {
            TryParseDecimal(TotalWeightInputTextBox?.Text ?? string.Empty, out decimal totalWeight);
            if (totalWeight <= 0) totalWeight = TotalWeight;

            RebuildHeads(count, totalWeight);
            RecalculateSummary();
        }
    }

    private void DistributeEvenly_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParseDecimal(TotalWeightInputTextBox.Text, out decimal totalWeight) || totalWeight <= 0)
        {
            MessageBox.Show(
                Get(KEY_ERR_INVALID_WEIGHT),
                Get(KEY_ERR_TITLE),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        int count = CheeseHeads.Count > 0 ? CheeseHeads.Count : 1;
        RebuildHeads(count, totalWeight);
        RecalculateSummary();
    }

    private void HeadsDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            TotalWeightInputTextBox.Text = TotalWeight.ToString(WEIGHT_FORMAT, CultureInfo.InvariantCulture);
            RecalculateSummary();
        }), System.Windows.Threading.DispatcherPriority.Background);
    }

    private void CostInputs_Changed(object sender, RoutedEventArgs e)
    {
        RecalculateSummary();
    }

    private void UnitPriceTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isSyncingPrice)
            _isPriceManuallyEdited = true;
    }

    private void RecalculateSummary()
    {
        if (TotalWeightTextBlock == null || RawCostTextBlock == null || UnitCostTextBlock == null) return;

        var kgUnit = Get(KEY_UNIT_KG);
        decimal totalWeight = TotalWeight;
        TotalWeightTextBlock.Text = $"{totalWeight:N3} {kgUnit}";

        decimal overheadPct = 0m;
        if (UseOverheadCheckBox.IsChecked == true && TryParseDecimal(OverheadPercentageTextBox.Text, out decimal parsedPct) && parsedPct >= 0)
        {
            overheadPct = parsedPct;
        }

        decimal overheadAmount = _rawMaterialCost * (overheadPct / 100m);
        decimal totalBatchCost = _rawMaterialCost + overheadAmount;
        decimal unitCost = totalWeight > 0 ? totalBatchCost / totalWeight : 0m;

        RawCostTextBlock.Text = $"$ {_rawMaterialCost.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture)}";
        OverheadCostTextBlock.Text = $"+$ {overheadAmount.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture)}";
        TotalCostTextBlock.Text = $"$ {totalBatchCost.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture)}";

        if (DeviationTextBlock != null)
        {
            if (_plannedOutput > 0)
            {
                decimal diff = totalWeight - _plannedOutput;
                decimal pct = (diff / _plannedOutput) * 100m;
                string sign = diff > 0 ? SIGN_PLUS : string.Empty;

                DeviationTextBlock.Text = string.Format(
                    CultureInfo.CurrentCulture,
                    Get(KEY_DEVIATION_FMT),
                    _plannedOutput,
                    kgUnit,
                    sign,
                    diff,
                    pct);

                var brushKey = diff >= 0
                    ? RES_SUCCESS_BRUSH
                    : (pct < CRITICAL_LOSS_PCT ? RES_DANGER_BRUSH : RES_WARNING_BRUSH);

                DeviationTextBlock.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
                DeviationTextBlock.Visibility = Visibility.Visible;
            }
            else
            {
                DeviationTextBlock.Visibility = Visibility.Collapsed;
            }
        }

        UnitCostTextBlock.Text = $"$ {unitCost.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture)}";

        if (UnitPriceTextBox != null && !_isPriceManuallyEdited)
        {
            _isSyncingPrice = true;
            UnitPriceTextBox.Text = unitCost.ToString(PRICE_FORMAT, CultureInfo.InvariantCulture);
            _isSyncingPrice = false;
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
        if (UnitsCount == 0 || TotalWeight <= 0)
        {
            MessageBox.Show(
                Get(KEY_ERR_NO_WEIGHT),
                Get(KEY_ERR_TITLE),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (UseOverheadCheckBox.IsChecked == true)
        {
            if (TryParseDecimal(OverheadPercentageTextBox.Text, out decimal pct) && pct >= 0)
            {
                OverheadPercentage = pct;
            }
            else
            {
                MessageBox.Show(
                    Get(KEY_ERR_INVALID_OVERHEAD),
                    Get(KEY_ERR_TITLE),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }
        }
        else
        {
            OverheadPercentage = null;
        }

        if (UnitPriceTextBox != null && !string.IsNullOrWhiteSpace(UnitPriceTextBox.Text))
        {
            if (TryParseDecimal(UnitPriceTextBox.Text, out decimal parsedPrice) && parsedPrice > 0)
            {
                UnitPrice = parsedPrice;
            }
            else
            {
                MessageBox.Show(
                    Get(KEY_ERR_INVALID_PRICE),
                    Get(KEY_ERR_TITLE),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }
        }
        else
        {
            UnitPrice = null;
        }

        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}