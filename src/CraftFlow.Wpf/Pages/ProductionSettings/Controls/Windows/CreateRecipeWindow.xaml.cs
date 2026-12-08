using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog.Nomenclature;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class CreateRecipeWindow : Window
{
    private static readonly string HiddenModulesFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CraftFlow",
        "hidden_modules.json");

    private readonly ObservableCollection<IngredientItemDto> _selectedIngredients = [];
    private readonly RecipeDto? _templateRecipe;
    private bool _isInitializing = true;

    public CreateRecipeWindow(
        IEnumerable<LookupItem> unitsOfMeasure,
        IEnumerable<LookupItem> rawMaterials,
        IEnumerable<LookupItem> availableModules,
        RecipeDto? templateRecipe = null,
        AppModule? defaultModule = null)
    {
        _templateRecipe = templateRecipe;
        InitializeComponent();

        var uomList = unitsOfMeasure.ToList();
        var rawList = rawMaterials.Where(r => !r.IsArchived).ToList();
        var modulesList = availableModules.ToList();

        ProductUomComboBox.ItemsSource = uomList;
        RecipeRawMaterialComboBox.ItemsSource = rawList;
        RecipeModuleComboBox.ItemsSource = modulesList;
        AddedIngredientsListBox.ItemsSource = _selectedIngredients;

        DurationUnitComboBox.ItemsSource = new[]
        {
            new { Code = "MIN", Name = Get("UI_UNIT_MINUTES_SHORT") },
            new { Code = "HOUR", Name = Get("UI_UNIT_HOURS_SHORT") },
            new { Code = "DAY", Name = Get("UI_UNIT_DAYS_SHORT") }
        };
        DurationUnitComboBox.SelectedValue = "MIN";

        _isInitializing = false;

        if (_templateRecipe != null)
        {
            ApplyTemplate(_templateRecipe, rawList);
        }
        else if (modulesList.Count > 0)
        {
            var initialItem = ResolveInitialModule(modulesList, defaultModule);
            RecipeModuleComboBox.SelectedItem = initialItem;
        }
    }

    private static LookupItem ResolveInitialModule(List<LookupItem> modulesList, AppModule? defaultModule)
    {
        if (defaultModule.HasValue && defaultModule.Value != AppModule.NONE)
        {
            var explicitMatch = modulesList.FirstOrDefault(m =>
                string.Equals(m.Code, defaultModule.Value.ToString(), StringComparison.OrdinalIgnoreCase));
            if (explicitMatch != null) return explicitMatch;
        }

        var hiddenModules = LoadHiddenModules();
        if (hiddenModules.Count > 0)
        {
            var firstVisible = modulesList.FirstOrDefault(m =>
                Enum.TryParse<AppModule>(m.Code, out var mod) && !hiddenModules.Contains(mod));
            if (firstVisible != null) return firstVisible;
        }

        return modulesList[0];
    }

    private static HashSet<AppModule> LoadHiddenModules()
    {
        try
        {
            if (File.Exists(HiddenModulesFilePath))
            {
                var json = File.ReadAllText(HiddenModulesFilePath);
                var list = JsonSerializer.Deserialize<List<AppModule>>(json);
                if (list != null)
                {
                    return new HashSet<AppModule>(list);
                }
            }
        }
        catch
        {
        }

        return [];
    }

    private void ApplyTemplate(RecipeDto template, List<LookupItem> rawList)
    {
        WindowHeaderTitleText.Text = string.Format(Get("SETTINGS_RECIPES_HEADER_NEW_VERSION_FMT"), template.Name);
        ProductNameTextBox.Text = $"{template.Name} v2";
        RecipeModuleComboBox.SelectedValue = template.TargetModule.ToString();
        RecipeOutputQuantityTextBox.Text = template.TargetOutputQuantity.ToString("0.####", CultureInfo.InvariantCulture);

        if (template.TargetDurationMinutes >= 1440 && template.TargetDurationMinutes % 1440 == 0)
        {
            DurationUnitComboBox.SelectedValue = "DAY";
            DurationValueTextBox.Text = (template.TargetDurationMinutes / 1440).ToString();
        }
        else if (template.TargetDurationMinutes >= 120 && template.TargetDurationMinutes % 60 == 0)
        {
            DurationUnitComboBox.SelectedValue = "HOUR";
            DurationValueTextBox.Text = (template.TargetDurationMinutes / 60).ToString();
        }
        else
        {
            DurationUnitComboBox.SelectedValue = "MIN";
            DurationValueTextBox.Text = template.TargetDurationMinutes.ToString();
        }

        ReminderMinutesTextBox.Text = template.ReminderMinutesBeforeEnd.ToString();

        if (template.DefaultShelfLifeDays.HasValue)
        {
            DefaultShelfLifeDaysTextBox.Text = template.DefaultShelfLifeDays.Value.ToString();
        }

        if (template.DefaultOverheadPercentage.HasValue)
        {
            DefaultOverheadPctTextBox.Text = template.DefaultOverheadPercentage.Value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        IsAgingRequiredCheckBox.IsChecked = template.IsAgingRequired;
        DefaultMinAgingDaysTextBox.IsEnabled = template.IsAgingRequired;
        if (template.DefaultMinAgingDays.HasValue)
        {
            DefaultMinAgingDaysTextBox.Text = template.DefaultMinAgingDays.Value.ToString();
        }

        TechnologyNotesTextBox.Text = template.TechnologyNotes ?? string.Empty;

        foreach (var ing in template.Ingredients)
        {
            var rawLookup = rawList.FirstOrDefault(r => r.Id == ing.RawMaterialId);
            var uomCode = !string.IsNullOrWhiteSpace(ing.UnitOfMeasureCode)
                ? ing.UnitOfMeasureCode
                : (rawLookup?.Code ?? string.Empty);

            _selectedIngredients.Add(new IngredientItemDto(ing.RawMaterialId, ing.RawMaterialName, uomCode, ing.Quantity));
        }
    }

    private void RecipeModuleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _templateRecipe != null) return;

        if (RecipeModuleComboBox.SelectedValue is string code && Enum.TryParse<AppModule>(code, out var mod))
        {
            if (mod == AppModule.FERMENTATION)
            {
                DurationUnitComboBox.SelectedValue = "DAY";
                DurationValueTextBox.Text = "7";
                ReminderMinutesTextBox.Text = "60";
            }
            else
            {
                DurationUnitComboBox.SelectedValue = "MIN";
                DurationValueTextBox.Text = "180";
                ReminderMinutesTextBox.Text = "15";
            }
        }
    }

    private void IsAgingRequired_Changed(object sender, RoutedEventArgs e)
    {
        if (DefaultMinAgingDaysTextBox != null)
        {
            DefaultMinAgingDaysTextBox.IsEnabled = IsAgingRequiredCheckBox.IsChecked ?? false;
        }
    }

    private void AddIngredient_Click(object sender, RoutedEventArgs e)
    {
        if (RecipeRawMaterialComboBox.SelectedItem is not LookupItem rawItem ||
            !TryParseDecimal(RecipeIngredientQuantityTextBox.Text, out var qty) ||
            qty <= 0)
        {
            AlertWindow.ShowError(this, Get("SETTINGS_ERR_INVALID_INPUT_FIELDS"));
            return;
        }

        var uomCode = rawItem.Code ?? string.Empty;
        var existing = _selectedIngredients.FirstOrDefault(i => i.RawMaterialId == rawItem.Id);

        if (existing != null)
        {
            var index = _selectedIngredients.IndexOf(existing);
            _selectedIngredients[index] = existing with { Quantity = existing.Quantity + qty };
        }
        else
        {
            _selectedIngredients.Add(new IngredientItemDto(rawItem.Id, rawItem.Name, uomCode, qty));
        }

        RecipeIngredientQuantityTextBox.Text = "1";
    }

    private void RemoveIngredient_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is IngredientItemDto ingredient)
        {
            _selectedIngredients.Remove(ingredient);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var productName = ProductNameTextBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(productName) ||
            ProductUomComboBox.SelectedValue is not Guid productUomId ||
            RecipeModuleComboBox.SelectedValue is not string moduleCode ||
            !Enum.TryParse<AppModule>(moduleCode, out var targetModule) ||
            !TryParseDecimal(RecipeOutputQuantityTextBox.Text, out var targetOutput) ||
            targetOutput <= 0 ||
            !int.TryParse(DurationValueTextBox.Text.Trim(), out var durationVal) ||
            durationVal <= 0 ||
            _selectedIngredients.Count == 0)
        {
            AlertWindow.ShowError(this, Get("SETTINGS_ERR_INVALID_INPUT_FIELDS"));
            return;
        }

        int multiplier = (DurationUnitComboBox.SelectedValue as string) switch
        {
            "HOUR" => 60,
            "DAY" => 1440,
            _ => 1
        };
        int targetDurationMinutes = durationVal * multiplier;

        int reminderMinutes = int.TryParse(ReminderMinutesTextBox.Text.Trim(), out var parsedRem) && parsedRem >= 0
            ? parsedRem
            : 15;

        int? defaultShelfLifeDays = null;
        if (!string.IsNullOrWhiteSpace(DefaultShelfLifeDaysTextBox.Text))
        {
            if (!int.TryParse(DefaultShelfLifeDaysTextBox.Text.Trim(), out var shelfDays) || shelfDays <= 0)
            {
                AlertWindow.ShowError(this, Get("SETTINGS_ERR_INVALID_INPUT_FIELDS"));
                return;
            }
            defaultShelfLifeDays = shelfDays;
        }

        decimal? defaultOverheadPct = null;
        if (!string.IsNullOrWhiteSpace(DefaultOverheadPctTextBox.Text))
        {
            if (!TryParseDecimal(DefaultOverheadPctTextBox.Text, out var parsedOh) || parsedOh < 0)
            {
                AlertWindow.ShowError(this, Get("SETTINGS_ERR_INVALID_INPUT_FIELDS"));
                return;
            }
            defaultOverheadPct = parsedOh;
        }

        var (isProdSuccess, prodContentOrError) = await ApiService.Instance.PostAndReadAsync(CatalogConstants.PRODUCTS, new
        {
            Name = productName,
            UnitOfMeasureId = productUomId
        });

        if (!isProdSuccess)
        {
            AlertWindow.ShowError(this, prodContentOrError);
            return;
        }

        if (!Guid.TryParse(prodContentOrError.Replace("\"", "").Trim(), out var productId))
        {
            DialogResult = true;
            return;
        }

        var isAgingRequired = IsAgingRequiredCheckBox.IsChecked ?? false;
        int? defaultMinAgingDays = isAgingRequired && int.TryParse(DefaultMinAgingDaysTextBox.Text.Trim(), out var days)
            ? days
            : null;

        var ingredientsPayload = _selectedIngredients
            .Select(i => new { RawMaterialId = i.RawMaterialId, Quantity = i.Quantity })
            .ToArray();

        var techNotes = string.IsNullOrWhiteSpace(TechnologyNotesTextBox.Text)
            ? null
            : TechnologyNotesTextBox.Text.Trim();

        var (isRecipeSuccess, recipeContentOrError) = await ApiService.Instance.PostAndReadAsync(CatalogConstants.RECIPES, new
        {
            ProductId = productId,
            Name = productName,
            TargetModule = targetModule,
            TargetOutputQuantity = targetOutput,
            IsAgingRequired = isAgingRequired,
            DefaultMinAgingDays = defaultMinAgingDays,
            TargetDurationMinutes = targetDurationMinutes,
            ReminderMinutesBeforeEnd = reminderMinutes,
            DefaultShelfLifeDays = defaultShelfLifeDays,
            DefaultOverheadPercentage = defaultOverheadPct,
            TechnologyNotes = techNotes,
            Ingredients = ingredientsPayload
        });

        if (isRecipeSuccess)
        {
            DialogResult = true;
        }
        else
        {
            AlertWindow.ShowError(this, recipeContentOrError);
        }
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
}