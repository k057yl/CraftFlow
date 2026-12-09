using CraftFlow.SharedKernel.Dtos.Catalog.Nomenclature;
using CraftFlow.SharedKernel.Enums;
using System.Globalization;
using System.Windows;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class RecipeDetailsWindow : Window
{
    public RecipeDetailsWindow(RecipeDto recipe)
    {
        InitializeComponent();

        RecipeNameTextBlock.Text = recipe.Name;
        ModuleBadgeTextBlock.Text = GetModuleDisplayName(recipe.TargetModule);

        OutputValueTextBlock.Text = recipe.TargetOutputQuantity.ToString("0.####", CultureInfo.CurrentCulture);
        DurationValueTextBlock.Text = FormatDuration(recipe.TargetDurationMinutes);

        AgingValueTextBlock.Text = recipe.IsAgingRequired
            ? string.Format(Get("PROD_SET_RECIPE_DETAILS_AGING_DAYS_FMT"), recipe.DefaultMinAgingDays ?? 0)
            : Get("PROD_SET_RECIPE_DETAILS_AGING_NOT_REQUIRED");

        ReminderValueTextBlock.Text = $"{recipe.ReminderMinutesBeforeEnd} {Get("UI_UNIT_MINUTES_SHORT")}";

        ShelfLifeValueTextBlock.Text = recipe.DefaultShelfLifeDays.HasValue
            ? $"{recipe.DefaultShelfLifeDays.Value} {Get("UI_UNIT_DAYS_SHORT")}"
            : "—";

        OverheadValueTextBlock.Text = recipe.DefaultOverheadPercentage.HasValue
            ? $"{recipe.DefaultOverheadPercentage.Value:0.##}%"
            : "—";

        IngredientsDataGrid.ItemsSource = recipe.Ingredients;

        if (!string.IsNullOrWhiteSpace(recipe.TechnologyNotes))
        {
            TechNotesTextBlock.Text = recipe.TechnologyNotes;
            TechNotesBorder.Visibility = Visibility.Visible;
        }
    }

    private static string FormatDuration(int totalMinutes)
    {
        if (totalMinutes >= 1440 && totalMinutes % 1440 == 0)
            return $"{totalMinutes / 1440} {Get("UI_UNIT_DAYS_SHORT")}";

        if (totalMinutes >= 60 && totalMinutes % 60 == 0)
            return $"{totalMinutes / 60} {Get("UI_UNIT_HOURS_SHORT")}";

        return $"{totalMinutes} {Get("UI_UNIT_MINUTES_SHORT")}";
    }

    private static string GetModuleDisplayName(AppModule targetModule) => targetModule switch
    {
        AppModule.CHEESE_MAKING => Get("UI_MODULE_CHEESE_MAKING"),
        AppModule.FERMENTATION => Get("UI_MODULE_FERMENTATION"),
        AppModule.BREWERY => Get("UI_MODULE_BREWERY"),
        AppModule.MEAT_PROCESSING => Get("UI_MODULE_MEAT_PROCESSING"),
        _ => targetModule.ToString()
    };

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}