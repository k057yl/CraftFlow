using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Sales.Controls;

public partial class DiscountsControl : UserControl
{
    public ObservableCollection<CumulativeTierViewItem> Tiers { get; } = [];
    public ObservableCollection<SalesPromoViewItem> Promos { get; } = [];
    public ObservableCollection<LookupItem> Products { get; } = [];

    public event Action<string, Brush>? StatusUpdated;

    public DiscountsControl()
    {
        InitializeComponent();

        TiersDataGrid.ItemsSource = Tiers;
        PromosDataGrid.ItemsSource = Promos;
        PromoProductComboBox.ItemsSource = Products;

        InitStaticControls();
    }

    private void InitStaticControls()
    {
        StackingModeComboBox.ItemsSource = new List<StackingModeOption>
        {
            new(1, Get("SALES_DISCOUNT_MODE_MAX_ONLY")),
            new(2, Get("SALES_DISCOUNT_MODE_SUM_WITH_CAP")),
            new(3, Get("SALES_DISCOUNT_MODE_PROMO_OVERRIDES"))
        };
        StackingModeComboBox.SelectedIndex = 0;

        PromoStartDatePicker.SelectedDate = DateTime.Today;
        PromoEndDatePicker.SelectedDate = DateTime.Today.AddDays(7);
    }

    public async Task LoadAsync()
    {
        try
        {
            var policy = await ApiService.Instance.GetAsync<SalesDiscountPolicyDto>(ApiEndpoints.Sales.DISCOUNT_POLICY);
            if (policy != null)
            {
                StackingModeComboBox.SelectedValue = policy.StackingMode;
                MaxCapTextBox.Text = policy.MaxTotalDiscountPercentage.ToString("0.##", CultureInfo.InvariantCulture);

                Tiers.Clear();
                foreach (var t in policy.CumulativeTiers.OrderBy(x => x.MinTotalSpent))
                {
                    Tiers.Add(new CumulativeTierViewItem(t.MinTotalSpent, t.DiscountPercentage));
                }
            }

            var products = await ApiService.Instance.GetAsync<List<ProductDto>>(ApiEndpoints.Catalog.PRODUCTS) ?? [];
            Products.Clear();
            Products.Add(new LookupItem(Guid.Empty, Get("SALES_PROMO_ALL_PRODUCTS")));
            foreach (var p in products.Where(p => !p.IsSemiFinished))
            {
                Products.Add(new LookupItem(p.Id, p.Name));
            }
            PromoProductComboBox.SelectedIndex = 0;

            await LoadPromosAsync();
        }
        catch (Exception ex)
        {
            StatusUpdated?.Invoke($"{Get("UI_MSG_DATA_LOAD_ERROR")}: {ex.Message}", Brushes.Red);
        }
    }

    private async Task LoadPromosAsync()
    {
        var promos = await ApiService.Instance.GetAsync<List<SalesPromoClientDto>>(ApiEndpoints.Sales.PROMOS) ?? [];
        Promos.Clear();

        var now = DateTime.UtcNow;
        foreach (var p in promos)
        {
            var scope = string.IsNullOrWhiteSpace(p.ProductName)
                ? Get("SALES_PROMO_ALL_PRODUCTS")
                : p.ProductName;

            var period = $"{p.StartsAtUtc.ToLocalTime():dd.MM.yyyy} — {p.EndsAtUtc.ToLocalTime():dd.MM.yyyy}";

            var status = !p.IsActive || p.EndsAtUtc < now
                ? Get("SALES_PROMO_STATUS_ENDED")
                : p.StartsAtUtc > now
                    ? Get("SALES_PROMO_STATUS_SCHEDULED")
                    : Get("SALES_PROMO_STATUS_ACTIVE");

            Promos.Add(new SalesPromoViewItem(
                p.Id,
                p.Name,
                p.DiscountPercentage,
                scope,
                period,
                status
            ));
        }
    }

    private void AddTier_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParseDecimal(NewTierSpentTextBox.Text, out var minSpent) || minSpent <= 0m ||
            !TryParseDecimal(NewTierDiscountTextBox.Text, out var discount) || discount <= 0m || discount > 100m)
        {
            StatusUpdated?.Invoke(Get("UI_MSG_INVALID_INPUT_FIELDS"), Brushes.Red);
            return;
        }

        var existing = Tiers.FirstOrDefault(t => t.MinTotalSpent == minSpent);
        if (existing != null)
            Tiers.Remove(existing);

        Tiers.Add(new CumulativeTierViewItem(minSpent, discount));

        var sorted = Tiers.OrderBy(t => t.MinTotalSpent).ToList();
        Tiers.Clear();
        sorted.ForEach(t => Tiers.Add(t));

        NewTierSpentTextBox.Clear();
        NewTierDiscountTextBox.Clear();
    }

    private void RemoveTier_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is CumulativeTierViewItem item)
            Tiers.Remove(item);
    }

    private async void SavePolicy_Click(object sender, RoutedEventArgs e)
    {
        if (StackingModeComboBox.SelectedValue is not int stackingMode ||
            !TryParseDecimal(MaxCapTextBox.Text, out var maxCap) || maxCap < 0m || maxCap > 100m)
        {
            StatusUpdated?.Invoke(Get("UI_MSG_INVALID_INPUT_FIELDS"), Brushes.Red);
            return;
        }

        var payload = new
        {
            StackingMode = stackingMode,
            MaxTotalDiscountPercentage = maxCap,
            CumulativeTiers = Tiers.Select(t => new
            {
                t.MinTotalSpent,
                t.DiscountPercentage
            }).ToList()
        };

        var (isSuccess, response) = await ApiService.Instance.PutAndReadAsync(ApiEndpoints.Sales.DISCOUNT_POLICY, payload);

        if (isSuccess)
        {
            var msg = Get("SALES_MSG_DISCOUNT_POLICY_SAVED");
            StatusUpdated?.Invoke(msg, Brushes.Green);
            AlertWindow.ShowSuccess(Window.GetWindow(this), msg);
        }
        else
        {
            StatusUpdated?.Invoke(response, Brushes.Red);
            AlertWindow.ShowError(Window.GetWindow(this), response);
        }
    }

    private async void CreatePromo_Click(object sender, RoutedEventArgs e)
    {
        var name = PromoNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name) ||
            !TryParseDecimal(PromoDiscountTextBox.Text, out var discount) || discount <= 0m || discount > 100m ||
            !PromoStartDatePicker.SelectedDate.HasValue ||
            !PromoEndDatePicker.SelectedDate.HasValue)
        {
            StatusUpdated?.Invoke(Get("UI_MSG_INVALID_INPUT_FIELDS"), Brushes.Red);
            return;
        }

        var startsAtUtc = PromoStartDatePicker.SelectedDate.Value.Date.ToUniversalTime();
        var endsAtUtc = PromoEndDatePicker.SelectedDate.Value.Date.AddDays(1).AddTicks(-1).ToUniversalTime();

        if (endsAtUtc <= startsAtUtc)
        {
            StatusUpdated?.Invoke(Get("UI_MSG_INVALID_INPUT_FIELDS"), Brushes.Red);
            return;
        }

        Guid? productId = PromoProductComboBox.SelectedValue is Guid selectedId && selectedId != Guid.Empty
            ? selectedId
            : null;

        var (isSuccess, response) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Sales.PROMOS, new
        {
            Name = name,
            DiscountPercentage = discount,
            StartsAtUtc = startsAtUtc,
            EndsAtUtc = endsAtUtc,
            ProductId = productId
        });

        if (isSuccess)
        {
            var msg = Get("SALES_MSG_PROMO_CREATED");
            StatusUpdated?.Invoke(msg, Brushes.Green);
            AlertWindow.ShowSuccess(Window.GetWindow(this), msg);

            PromoNameTextBox.Clear();
            PromoDiscountTextBox.Clear();
            PromoProductComboBox.SelectedIndex = 0;

            await LoadPromosAsync();
        }
        else
        {
            StatusUpdated?.Invoke(response, Brushes.Red);
            AlertWindow.ShowError(Window.GetWindow(this), response);
        }
    }

    private static bool TryParseDecimal(string? raw, out decimal result)
    {
        var normalized = (raw ?? string.Empty).Replace(',', '.').Trim();
        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out result);
    }

    private sealed record StackingModeOption(int Value, string DisplayName);

    public sealed record CumulativeTierViewItem(decimal MinTotalSpent, decimal DiscountPercentage);

    private sealed record SalesDiscountPolicyDto(
        int StackingMode,
        decimal MaxTotalDiscountPercentage,
        List<CumulativeTierViewItem> CumulativeTiers
    );

    private sealed record SalesPromoClientDto(
        Guid Id,
        string Name,
        decimal DiscountPercentage,
        Guid? ProductId,
        string? ProductName,
        DateTime StartsAtUtc,
        DateTime EndsAtUtc,
        bool IsActive
    );

    public sealed record SalesPromoViewItem(
        Guid Id,
        string Name,
        decimal DiscountPercentage,
        string ScopeDisplay,
        string PeriodDisplay,
        string StatusDisplay
    );
}