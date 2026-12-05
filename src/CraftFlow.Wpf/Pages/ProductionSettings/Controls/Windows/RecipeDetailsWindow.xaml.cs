using CraftFlow.SharedKernel.Dtos.Catalog.Nomenclature;
using System.Windows;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class RecipeDetailsWindow : Window
{
    public RecipeDetailsWindow(RecipeDto recipe)
    {
        InitializeComponent();

        RecipeNameTextBlock.Text = recipe.Name;
        var agingInfo = recipe.IsAgingRequired
            ? string.Format(Get("PROD_SET_RECIPE_DETAILS_AGING_DAYS_FMT"), recipe.DefaultMinAgingDays)
            : Get("PROD_SET_RECIPE_DETAILS_AGING_NOT_REQUIRED");

        RecipeInfoTextBlock.Text = string.Format(
            Get("PROD_SET_RECIPE_DETAILS_INFO_FMT"),
            recipe.TargetOutputQuantity,
            agingInfo);

        IngredientsDataGrid.ItemsSource = recipe.Ingredients;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}