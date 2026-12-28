using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls;

public class RecipeGridItem
{
    public RecipeDto Recipe { get; init; } = null!;
    public string Name { get => Recipe.Name; set { } }
    public string TargetModuleDisplay { get; init; } = string.Empty;
    public bool IsArchived { get; init; }
}

public partial class RecipesControl : UserControl
{
    private const string KEY_MODULE_CHEESE = "UI_MODULE_CHEESE_MAKING";
    private const string KEY_MODULE_FERMENTATION = "UI_MODULE_FERMENTATION";
    private const string KEY_MODULE_BREWERY = "UI_MODULE_BREWERY";
    private const string KEY_MODULE_MEAT = "UI_MODULE_MEAT_PROCESSING";
    private const string KEY_DATA_LOADED = "SETTINGS_MSG_DATA_LOADED_SUCCESS";
    private const string KEY_ERR_DATA_LOAD_FMT = "SETTINGS_ERR_DATA_LOAD_FMT";
    private const string KEY_ERR_INVALID_INPUT = "SETTINGS_ERR_INVALID_INPUT_FIELDS";
    private const string KEY_MENU_RESTORE = "SETTINGS_RECIPES_MENU_RESTORE";
    private const string KEY_MENU_HIDE = "SETTINGS_RECIPES_MENU_HIDE";
    private const string KEY_MENU_NEW_VERSION = "SETTINGS_RECIPES_MENU_NEW_VERSION";
    private const string KEY_CONFIRM_RESTORE_RAW = "SETTINGS_RECIPES_CONFIRM_RESTORE_RAW";
    private const string KEY_CONFIRM_ARCHIVE_RAW = "SETTINGS_RECIPES_CONFIRM_ARCHIVE_RAW";
    private const string KEY_CONFIRM_RESTORE_RECIPE = "SETTINGS_RECIPES_CONFIRM_RESTORE_RECIPE";
    private const string KEY_CONFIRM_ARCHIVE_RECIPE = "SETTINGS_RECIPES_CONFIRM_ARCHIVE_RECIPE";
    private const string KEY_CONFIRM_ACTION_TITLE = "UI_CONFIRM_ACTION_TITLE";

    private const string SEGMENT_SEED = "seed";
    private const string SEGMENT_RESTORE = "restore";
    private const string INCLUDE_ARCHIVED_QUERY_FMT = "{0}?includeArchived={1}";
    private const string DISPLAY_WITH_UOM_FMT = "{0} ({1})";

    public event Action<string, Brush>? StatusUpdated;

    public ObservableCollection<LookupItem> UnitsOfMeasure { get; } = [];
    public ObservableCollection<LookupItem> RawMaterials { get; } = [];
    public ObservableCollection<LookupItem> ActiveRawMaterials { get; } = [];
    public ObservableCollection<ProductDto> SemiFinishedProducts { get; } = [];
    public ObservableCollection<RecipeGridItem> Recipes { get; } = [];
    public ObservableCollection<LookupItem> AvailableModules { get; } = [];

    public RecipesControl()
    {
        InitializeComponent();

        RawUomComboBox.ItemsSource = UnitsOfMeasure;
        RawMaterialsDataGrid.ItemsSource = RawMaterials;
        RecipesDataGrid.ItemsSource = Recipes;

        InitializeModules();

        Loaded += async (s, e) =>
        {
            ApplyRolePermissions();
            await LoadDataAsync();
        };
    }

    private void InitializeModules()
    {
        AvailableModules.Clear();
        var activeModules = ApiService.Instance.ActiveModules;
        var isSuperAdmin = PermissionService.Instance.IsSuperAdmin;

        if (isSuperAdmin || activeModules.HasFlag(AppModule.CHEESE_MAKING))
            AvailableModules.Add(new LookupItem(Guid.Empty, Get(KEY_MODULE_CHEESE), nameof(AppModule.CHEESE_MAKING)));

        if (isSuperAdmin || activeModules.HasFlag(AppModule.FERMENTATION))
            AvailableModules.Add(new LookupItem(Guid.Empty, Get(KEY_MODULE_FERMENTATION), nameof(AppModule.FERMENTATION)));

        if (isSuperAdmin || activeModules.HasFlag(AppModule.BREWERY))
            AvailableModules.Add(new LookupItem(Guid.Empty, Get(KEY_MODULE_BREWERY), nameof(AppModule.BREWERY)));

        if (isSuperAdmin || activeModules.HasFlag(AppModule.MEAT_PROCESSING))
            AvailableModules.Add(new LookupItem(Guid.Empty, Get(KEY_MODULE_MEAT), nameof(AppModule.MEAT_PROCESSING)));
    }

    private void ApplyRolePermissions()
    {
        var userRole = ApiService.Instance.CurrentUser?.Role;
        bool canManageArchived = userRole == TenantRole.OWNER || userRole == TenantRole.ACCOUNTANT;
        var targetVisibility = canManageArchived ? Visibility.Visible : Visibility.Collapsed;

        RawMaterialDeleteColumn.Visibility = targetVisibility;
        RecipeDeleteColumn.Visibility = targetVisibility;

        ShowArchivedRawCheckBox.Visibility = targetVisibility;
        ShowArchivedRecipesCheckBox.Visibility = targetVisibility;
    }

    private async void ShowArchived_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
        {
            await LoadDataAsync();
        }
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var uoms = await ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.Catalog.UOM);

            if (uoms == null || uoms.Count == 0)
            {
                var (isSuccess, _) = await ApiService.Instance.PostAndReadAsync($"{ApiEndpoints.Catalog.UOM}/{SEGMENT_SEED}", new { });
                if (isSuccess)
                {
                    uoms = await ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.Catalog.UOM);
                }
            }

            UnitsOfMeasure.Clear();
            uoms?.ForEach(u => UnitsOfMeasure.Add(new LookupItem(u.Id, u.Name, u.Code)));

            var activeRawUrl = string.Format(INCLUDE_ARCHIVED_QUERY_FMT, ApiEndpoints.Catalog.RAW_MATERIALS, false);
            var activeRaw = await ApiService.Instance.GetAsync<List<RawMaterialDto>>(activeRawUrl) ?? [];

            ActiveRawMaterials.Clear();
            foreach (var r in activeRaw)
            {
                ActiveRawMaterials.Add(CreateRawLookupItem(r, isArchived: false));
            }

            bool showOnlyArchivedRaw = ShowArchivedRawCheckBox.IsChecked ?? false;
            RawMaterials.Clear();

            if (showOnlyArchivedRaw)
            {
                var allRawUrl = string.Format(INCLUDE_ARCHIVED_QUERY_FMT, ApiEndpoints.Catalog.RAW_MATERIALS, true);
                var allRaw = await ApiService.Instance.GetAsync<List<RawMaterialDto>>(allRawUrl) ?? [];
                var activeRawIds = activeRaw.Select(r => r.Id).ToHashSet();

                foreach (var r in allRaw.Where(r => r.IsArchived || !activeRawIds.Contains(r.Id)))
                {
                    RawMaterials.Add(CreateRawLookupItem(r, isArchived: true));
                }
            }
            else
            {
                foreach (var item in ActiveRawMaterials)
                {
                    RawMaterials.Add(item);
                }
            }

            var products = await ApiService.Instance.GetAsync<List<ProductDto>>(ApiEndpoints.Catalog.PRODUCTS);
            SemiFinishedProducts.Clear();
            if (products != null)
            {
                foreach (var p in products.Where(p => p.IsSemiFinished))
                {
                    SemiFinishedProducts.Add(p);
                }
            }

            bool showOnlyArchivedRecipes = ShowArchivedRecipesCheckBox.IsChecked ?? false;
            var activeRecipesUrl = string.Format(INCLUDE_ARCHIVED_QUERY_FMT, ApiEndpoints.Catalog.RECIPES, false);
            var activeRecipes = await ApiService.Instance.GetAsync<List<RecipeDto>>(activeRecipesUrl) ?? [];

            Recipes.Clear();

            if (showOnlyArchivedRecipes)
            {
                var allRecipesUrl = string.Format(INCLUDE_ARCHIVED_QUERY_FMT, ApiEndpoints.Catalog.RECIPES, true);
                var allRecipes = await ApiService.Instance.GetAsync<List<RecipeDto>>(allRecipesUrl) ?? [];
                var activeRecipeIds = activeRecipes.Select(r => r.Id).ToHashSet();

                foreach (var r in allRecipes.Where(r => r.IsArchived || !activeRecipeIds.Contains(r.Id)))
                {
                    Recipes.Add(new RecipeGridItem
                    {
                        Recipe = r,
                        TargetModuleDisplay = GetModuleDisplayName(r.TargetModule),
                        IsArchived = true
                    });
                }
            }
            else
            {
                foreach (var r in activeRecipes)
                {
                    Recipes.Add(new RecipeGridItem
                    {
                        Recipe = r,
                        TargetModuleDisplay = GetModuleDisplayName(r.TargetModule),
                        IsArchived = false
                    });
                }
            }

            SetStatus(KEY_DATA_LOADED, Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusFormatted(KEY_ERR_DATA_LOAD_FMT, Brushes.Red, ex.Message);
        }
    }

    private static LookupItem CreateRawLookupItem(RawMaterialDto raw, bool isArchived)
    {
        var displayName = !string.IsNullOrWhiteSpace(raw.UnitOfMeasureCode)
            ? string.Format(DISPLAY_WITH_UOM_FMT, raw.Name, raw.UnitOfMeasureCode)
            : raw.Name;

        return new LookupItem(raw.Id, displayName, raw.UnitOfMeasureCode)
        {
            IsArchived = isArchived
        };
    }

    private async void OpenCreateRecipeModal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateRecipeWindow(
            UnitsOfMeasure,
            ActiveRawMaterials,
            AvailableModules,
            semiFinishedProducts: SemiFinishedProducts,
            isSemiFinished: false)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
        }
    }

    private async void OpenCreateSemiFinishedModal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateRecipeWindow(
            UnitsOfMeasure,
            ActiveRawMaterials,
            AvailableModules,
            semiFinishedProducts: SemiFinishedProducts,
            isSemiFinished: true)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
        }
    }

    #region Context Menus

    private void OpenRawMaterialMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is LookupItem item)
        {
            var menu = new ContextMenu();
            var isArchived = item.IsArchived;

            var actionHeader = isArchived ? Get(KEY_MENU_RESTORE) : Get(KEY_MENU_HIDE);
            var menuItem = new MenuItem { Header = actionHeader };

            menuItem.Click += async (s, args) =>
            {
                var confirmKey = isArchived ? KEY_CONFIRM_RESTORE_RAW : KEY_CONFIRM_ARCHIVE_RAW;
                bool confirmed = ConfirmWindow.Show(Window.GetWindow(this), confirmKey, KEY_CONFIRM_ACTION_TITLE, isSuccess: isArchived);
                if (!confirmed) return;

                if (isArchived)
                {
                    await ApiService.Instance.PostAndReadAsync($"{ApiEndpoints.Catalog.RAW_MATERIALS}/{item.Id}/{SEGMENT_RESTORE}", new { });
                }
                else
                {
                    await ApiService.Instance.DeleteAsync($"{ApiEndpoints.Catalog.RAW_MATERIALS}/{item.Id}");
                }
                await LoadDataAsync();
            };

            menu.Items.Add(menuItem);
            menu.PlacementTarget = btn;
            menu.IsOpen = true;
        }
    }

    private void OpenRecipeMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is RecipeGridItem item)
        {
            var recipe = item.Recipe;
            var menu = new ContextMenu();
            var isArchived = item.IsArchived;

            var newVersionItem = new MenuItem { Header = Get(KEY_MENU_NEW_VERSION) };
            newVersionItem.Click += async (s, args) =>
            {
                bool isTemplateSemiFinished = SemiFinishedProducts.Any(p => p.Id == recipe.ProductId);

                var dialog = new CreateRecipeWindow(
                    UnitsOfMeasure,
                    ActiveRawMaterials,
                    AvailableModules,
                    templateRecipe: recipe,
                    semiFinishedProducts: SemiFinishedProducts,
                    isSemiFinished: isTemplateSemiFinished)
                {
                    Owner = Window.GetWindow(this)
                };

                if (dialog.ShowDialog() == true)
                {
                    await LoadDataAsync();
                }
            };
            menu.Items.Add(newVersionItem);
            menu.Items.Add(new Separator());

            var actionHeader = isArchived ? Get(KEY_MENU_RESTORE) : Get(KEY_MENU_HIDE);
            var menuItem = new MenuItem { Header = actionHeader };

            menuItem.Click += async (s, args) =>
            {
                var confirmKey = isArchived ? KEY_CONFIRM_RESTORE_RECIPE : KEY_CONFIRM_ARCHIVE_RECIPE;
                bool confirmed = ConfirmWindow.Show(Window.GetWindow(this), confirmKey, KEY_CONFIRM_ACTION_TITLE, isSuccess: isArchived);
                if (!confirmed) return;

                if (isArchived)
                {
                    await ApiService.Instance.PostAndReadAsync($"{ApiEndpoints.Catalog.RECIPES}/{recipe.Id}/{SEGMENT_RESTORE}", new { });
                }
                else
                {
                    await ApiService.Instance.DeleteAsync($"{ApiEndpoints.Catalog.RECIPES}/{recipe.Id}");
                }
                await LoadDataAsync();
            };

            menu.Items.Add(menuItem);
            menu.PlacementTarget = btn;
            menu.IsOpen = true;
        }
    }

    #endregion

    private void OpenRecipeDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Hyperlink link && link.DataContext is RecipeGridItem item)
        {
            var dialog = new RecipeDetailsWindow(item.Recipe)
            {
                Owner = Window.GetWindow(this)
            };
            dialog.ShowDialog();
        }
    }

    private async void CreateRawMaterial_Click(object sender, RoutedEventArgs e)
    {
        if (RawUomComboBox.SelectedValue is not Guid uomId || string.IsNullOrWhiteSpace(RawMaterialNameTextBox.Text))
        {
            SetStatus(KEY_ERR_INVALID_INPUT, Brushes.Red);
            return;
        }

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Catalog.RAW_MATERIALS, new
        {
            Name = RawMaterialNameTextBox.Text.Trim(),
            UnitOfMeasureId = uomId
        });

        if (isSuccess)
        {
            RawMaterialNameTextBox.Clear();
            await LoadDataAsync();
        }
        else
        {
            SetStatusRaw(contentOrError, Brushes.Red);
        }
    }

    private static string GetModuleDisplayName(AppModule targetModule) => targetModule switch
    {
        AppModule.CHEESE_MAKING => Get(KEY_MODULE_CHEESE),
        AppModule.FERMENTATION => Get(KEY_MODULE_FERMENTATION),
        AppModule.BREWERY => Get(KEY_MODULE_BREWERY),
        AppModule.MEAT_PROCESSING => Get(KEY_MODULE_MEAT),
        _ => Get(targetModule.ToString())
    };

    private void SetStatus(string resourceKey, Brush color)
    {
        StatusUpdated?.Invoke(Get(resourceKey), color);
    }

    private void SetStatusFormatted(string resourceKey, Brush color, params object[] args)
    {
        var format = Get(resourceKey);
        StatusUpdated?.Invoke(string.Format(format, args), color);
    }

    private void SetStatusRaw(string rawText, Brush color)
    {
        StatusUpdated?.Invoke(rawText, color);
    }
}