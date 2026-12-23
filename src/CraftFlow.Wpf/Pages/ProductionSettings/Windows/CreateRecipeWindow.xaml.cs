using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog;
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

public sealed record RecipeIngredientSourceItem(
    Guid Id,
    string Name,
    string DisplayName,
    string UnitOfMeasureCode,
    bool IsSemiFinished
);

public partial class CreateRecipeWindow : Window
{
    private const string APP_FOLDER_NAME = "CraftFlow";
    private const string HIDDEN_MODULES_FILE_NAME = "hidden_modules.json";

    private const string UNIT_CODE_MIN = "MIN";
    private const string UNIT_CODE_HOUR = "HOUR";
    private const string UNIT_CODE_DAY = "DAY";
    private const string DEFAULT_QTY_TEXT = "1";
    private const string DEFAULT_FERMENTATION_DAYS_TEXT = "7";
    private const string DEFAULT_FERMENTATION_REMINDER_TEXT = "60";
    private const string DEFAULT_DURATION_MINUTES_TEXT = "180";
    private const string DEFAULT_REMINDER_MINUTES_TEXT = "15";
    private const string VERSION_SUFFIX_FMT = "{0} v2";
    private const string SEMI_FINISHED_DISPLAY_FMT = "{0} {1} ({2})";
    private const string SEMI_FINISHED_DISPLAY_NO_UOM_FMT = "{0} {1}";
    private const string DOUBLE_QUOTE = "\"";

    private const string KEY_UNIT_MINUTES = "UI_UNIT_MINUTES_SHORT";
    private const string KEY_UNIT_HOURS = "UI_UNIT_HOURS_SHORT";
    private const string KEY_UNIT_DAYS = "UI_UNIT_DAYS_SHORT";
    private const string KEY_HEADER_NEW_VERSION_FMT = "SETTINGS_RECIPES_HEADER_NEW_VERSION_FMT";
    private const string KEY_HEADER_NEW_SEMI_FINISHED = "SETTINGS_RECIPES_HEADER_NEW_SEMI_FINISHED";
    private const string KEY_BTN_CREATE_SEMI_FINISHED = "SETTINGS_RECIPES_BTN_CREATE_SEMI_FINISHED";
    private const string KEY_SEMI_FINISHED_BADGE = "SETTINGS_RECIPES_SEMI_FINISHED_BADGE";
    private const string KEY_ERR_INVALID_INPUT = "SETTINGS_ERR_INVALID_INPUT_FIELDS";

    private static readonly string HiddenModulesFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        APP_FOLDER_NAME,
        HIDDEN_MODULES_FILE_NAME);

    private readonly ObservableCollection<IngredientItemDto> _selectedIngredients = [];
    private readonly RecipeDto? _templateRecipe;
    private readonly bool _isSemiFinished;
    private bool _isInitializing = true;

    public CreateRecipeWindow(
        IEnumerable<LookupItem> unitsOfMeasure,
        IEnumerable<LookupItem> rawMaterials,
        IEnumerable<LookupItem> availableModules,
        RecipeDto? templateRecipe = null,
        AppModule? defaultModule = null,
        IEnumerable<ProductDto>? semiFinishedProducts = null,
        bool isSemiFinished = false)
    {
        _templateRecipe = templateRecipe;
        _isSemiFinished = isSemiFinished;
        InitializeComponent();

        if (_isSemiFinished)
        {
            var semiFinishedHeader = Get(KEY_HEADER_NEW_SEMI_FINISHED);
            Title = semiFinishedHeader;
            WindowHeaderTitleText.Text = semiFinishedHeader;
            SaveButton.Content = Get(KEY_BTN_CREATE_SEMI_FINISHED);
            AgingSectionPanel.Visibility = Visibility.Collapsed;
        }

        var uomList = unitsOfMeasure.ToList();
        var rawList = rawMaterials.Where(r => !r.IsArchived).ToList();
        var modulesList = availableModules.ToList();

        var ingredientSources = BuildIngredientSources(rawList, semiFinishedProducts);

        ProductUomComboBox.ItemsSource = uomList;
        RecipeRawMaterialComboBox.ItemsSource = ingredientSources;
        RecipeModuleComboBox.ItemsSource = modulesList;
        AddedIngredientsListBox.ItemsSource = _selectedIngredients;

        DurationUnitComboBox.ItemsSource = new[]
        {
            new { Code = UNIT_CODE_MIN, Name = Get(KEY_UNIT_MINUTES) },
            new { Code = UNIT_CODE_HOUR, Name = Get(KEY_UNIT_HOURS) },
            new { Code = UNIT_CODE_DAY, Name = Get(KEY_UNIT_DAYS) }
        };
        DurationUnitComboBox.SelectedValue = UNIT_CODE_MIN;

        _isInitializing = false;

        if (_templateRecipe != null)
        {
            ApplyTemplate(_templateRecipe, ingredientSources);
        }
        else if (modulesList.Count > 0)
        {
            var initialItem = ResolveInitialModule(modulesList, defaultModule);
            RecipeModuleComboBox.SelectedItem = initialItem;
        }
    }

    private static List<RecipeIngredientSourceItem> BuildIngredientSources(
        List<LookupItem> rawList,
        IEnumerable<ProductDto>? semiFinishedProducts)
    {
        var items = new List<RecipeIngredientSourceItem>();

        foreach (var raw in rawList)
        {
            items.Add(new RecipeIngredientSourceItem(
                Id: raw.Id,
                Name: raw.Name,
                DisplayName: raw.Name,
                UnitOfMeasureCode: raw.Code ?? string.Empty,
                IsSemiFinished: false));
        }

        if (semiFinishedProducts != null)
        {
            var badge = Get(KEY_SEMI_FINISHED_BADGE);
            foreach (var prod in semiFinishedProducts)
            {
                var displayName = !string.IsNullOrWhiteSpace(prod.UnitOfMeasureCode)
                    ? string.Format(SEMI_FINISHED_DISPLAY_FMT, badge, prod.Name, prod.UnitOfMeasureCode)
                    : string.Format(SEMI_FINISHED_DISPLAY_NO_UOM_FMT, badge, prod.Name);

                items.Add(new RecipeIngredientSourceItem(
                    Id: prod.Id,
                    Name: prod.Name,
                    DisplayName: displayName,
                    UnitOfMeasureCode: prod.UnitOfMeasureCode ?? string.Empty,
                    IsSemiFinished: true));
            }
        }

        return items;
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

    private void ApplyTemplate(RecipeDto template, List<RecipeIngredientSourceItem> ingredientSources)
    {
        WindowHeaderTitleText.Text = string.Format(Get(KEY_HEADER_NEW_VERSION_FMT), template.Name);
        ProductNameTextBox.Text = string.Format(VERSION_SUFFIX_FMT, template.Name);
        RecipeModuleComboBox.SelectedValue = template.TargetModule.ToString();
        RecipeOutputQuantityTextBox.Text = template.TargetOutputQuantity.ToString("0.####", CultureInfo.InvariantCulture);

        if (template.TargetDurationMinutes >= 1440 && template.TargetDurationMinutes % 1440 == 0)
        {
            DurationUnitComboBox.SelectedValue = UNIT_CODE_DAY;
            DurationValueTextBox.Text = (template.TargetDurationMinutes / 1440).ToString();
        }
        else if (template.TargetDurationMinutes >= 120 && template.TargetDurationMinutes % 60 == 0)
        {
            DurationUnitComboBox.SelectedValue = UNIT_CODE_HOUR;
            DurationValueTextBox.Text = (template.TargetDurationMinutes / 60).ToString();
        }
        else
        {
            DurationUnitComboBox.SelectedValue = UNIT_CODE_MIN;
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

        if (!_isSemiFinished)
        {
            IsAgingRequiredCheckBox.IsChecked = template.IsAgingRequired;
            DefaultMinAgingDaysTextBox.IsEnabled = template.IsAgingRequired;
            if (template.DefaultMinAgingDays.HasValue)
            {
                DefaultMinAgingDaysTextBox.Text = template.DefaultMinAgingDays.Value.ToString();
            }
        }

        TechnologyNotesTextBox.Text = template.TechnologyNotes ?? string.Empty;

        foreach (var ing in template.Ingredients)
        {
            var sourceLookup = ingredientSources.FirstOrDefault(s =>
                s.IsSemiFinished == ing.IsSemiFinished && s.Id == ing.ItemId);

            var uomCode = !string.IsNullOrWhiteSpace(ing.UnitOfMeasureCode)
                ? ing.UnitOfMeasureCode
                : (sourceLookup?.UnitOfMeasureCode ?? string.Empty);

            _selectedIngredients.Add(new IngredientItemDto(
                ing.RawMaterialId,
                ing.ProductId,
                ing.Name,
                uomCode,
                ing.Quantity,
                ing.IsSemiFinished));
        }
    }

    private void RecipeModuleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _templateRecipe != null) return;

        if (RecipeModuleComboBox.SelectedValue is string code && Enum.TryParse<AppModule>(code, out var mod))
        {
            if (mod == AppModule.FERMENTATION)
            {
                DurationUnitComboBox.SelectedValue = UNIT_CODE_DAY;
                DurationValueTextBox.Text = DEFAULT_FERMENTATION_DAYS_TEXT;
                ReminderMinutesTextBox.Text = DEFAULT_FERMENTATION_REMINDER_TEXT;
            }
            else
            {
                DurationUnitComboBox.SelectedValue = UNIT_CODE_MIN;
                DurationValueTextBox.Text = DEFAULT_DURATION_MINUTES_TEXT;
                ReminderMinutesTextBox.Text = DEFAULT_REMINDER_MINUTES_TEXT;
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
        if (RecipeRawMaterialComboBox.SelectedItem is not RecipeIngredientSourceItem sourceItem ||
            !TryParseDecimal(RecipeIngredientQuantityTextBox.Text, out var qty) ||
            qty <= 0)
        {
            AlertWindow.ShowError(this, Get(KEY_ERR_INVALID_INPUT));
            return;
        }

        var existing = _selectedIngredients.FirstOrDefault(i =>
            i.IsSemiFinished == sourceItem.IsSemiFinished && i.ItemId == sourceItem.Id);

        if (existing != null)
        {
            var index = _selectedIngredients.IndexOf(existing);
            _selectedIngredients[index] = existing with { Quantity = existing.Quantity + qty };
        }
        else
        {
            _selectedIngredients.Add(new IngredientItemDto(
                RawMaterialId: sourceItem.IsSemiFinished ? null : sourceItem.Id,
                ProductId: sourceItem.IsSemiFinished ? sourceItem.Id : null,
                Name: sourceItem.Name,
                UnitOfMeasureCode: sourceItem.UnitOfMeasureCode,
                Quantity: qty,
                IsSemiFinished: sourceItem.IsSemiFinished));
        }

        RecipeIngredientQuantityTextBox.Text = DEFAULT_QTY_TEXT;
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
            AlertWindow.ShowError(this, Get(KEY_ERR_INVALID_INPUT));
            return;
        }

        int multiplier = (DurationUnitComboBox.SelectedValue as string) switch
        {
            UNIT_CODE_HOUR => 60,
            UNIT_CODE_DAY => 1440,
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
                AlertWindow.ShowError(this, Get(KEY_ERR_INVALID_INPUT));
                return;
            }
            defaultShelfLifeDays = shelfDays;
        }

        decimal? defaultOverheadPct = null;
        if (!string.IsNullOrWhiteSpace(DefaultOverheadPctTextBox.Text))
        {
            if (!TryParseDecimal(DefaultOverheadPctTextBox.Text, out var parsedOh) || parsedOh < 0)
            {
                AlertWindow.ShowError(this, Get(KEY_ERR_INVALID_INPUT));
                return;
            }
            defaultOverheadPct = parsedOh;
        }

        var (isProdSuccess, prodContentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Catalog.PRODUCTS, new
        {
            Name = productName,
            UnitOfMeasureId = productUomId,
            IsSemiFinished = _isSemiFinished
        });

        if (!isProdSuccess)
        {
            AlertWindow.ShowError(this, prodContentOrError);
            return;
        }

        if (!Guid.TryParse(prodContentOrError.Replace(DOUBLE_QUOTE, string.Empty).Trim(), out var productId))
        {
            DialogResult = true;
            return;
        }

        var isAgingRequired = !_isSemiFinished && (IsAgingRequiredCheckBox.IsChecked ?? false);
        int? defaultMinAgingDays = isAgingRequired && int.TryParse(DefaultMinAgingDaysTextBox.Text.Trim(), out var days)
            ? days
            : null;

        var ingredientsPayload = _selectedIngredients
            .Select(i => new { RawMaterialId = i.RawMaterialId, ProductId = i.ProductId, Quantity = i.Quantity })
            .ToArray();

        var techNotes = string.IsNullOrWhiteSpace(TechnologyNotesTextBox.Text)
            ? null
            : TechnologyNotesTextBox.Text.Trim();

        var (isRecipeSuccess, recipeContentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Catalog.RECIPES, new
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