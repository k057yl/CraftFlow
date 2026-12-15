using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Analytics.Dashboard;
using CraftFlow.SharedKernel.Dtos.Subscriptions;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.SharedKernel.Enums.Subscription;
using CraftFlow.Wpf.Constants;
using CraftFlow.Wpf.Pages.Admin;
using CraftFlow.Wpf.Pages.Audit;
using CraftFlow.Wpf.Pages.Auth;
using CraftFlow.Wpf.Pages.CheeseMaking;
using CraftFlow.Wpf.Pages.Dashboard;
using CraftFlow.Wpf.Pages.Fermentation;
using CraftFlow.Wpf.Pages.Mrp;
using CraftFlow.Wpf.Pages.ProductionSettings;
using CraftFlow.Wpf.Pages.Profile;
using CraftFlow.Wpf.Pages.Sales;
using CraftFlow.Wpf.Pages.Subscriptions;
using CraftFlow.Wpf.Pages.Traceability;
using CraftFlow.Wpf.Pages.WarehouseAndSuppliers;
using CraftFlow.Wpf.Services;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CraftFlow.Wpf;

public partial class MainWindow : Window
{
    private static readonly string HiddenModulesFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CraftFlow",
        "hidden_modules.json");

    private bool _isInitializing = true;
    private bool _isUpdatingModuleCheckboxes;
    private HashSet<AppModule> _hiddenModules = new();

    public MainWindow() : this(null) { }

    public MainWindow(DashboardSummaryDto? initialSummary)
    {
        InitializeComponent();
        Title = ClientConstants.APP_TITLE;

        LoadHiddenModules();
        InitSettingsControls();

        LocalizationService.LanguageChanged += OnLanguageChanged;

        ApiService.Instance.OnAuthStateChanged += () =>
        {
            Dispatcher.Invoke(() =>
            {
                UpdateNavigationPermissions();
                if (ApiService.Instance.IsAuthenticated)
                {
                    _ = LoadSidebarSubscriptionAsync();
                }
            });
        };

        _isInitializing = false;

        if (ApiService.Instance.IsAuthenticated)
        {
            UpdateNavigationPermissions();
            _ = LoadSidebarSubscriptionAsync();

            if (initialSummary != null || HasFeatureAccess(PlanFeatures.ADVANCED_ANALYTICS))
            {
                MainFrame.Navigate(new DashboardPage(initialSummary));
            }
            else
            {
                NavigateToDefaultAvailablePage();
            }
        }
        else
        {
            NavigateToAuth();
        }
    }

    public async Task LoadSidebarSubscriptionAsync()
    {
        if (!ApiService.Instance.IsAuthenticated || PermissionService.Instance.IsSuperAdmin)
        {
            SidebarPlanBorder.Visibility = Visibility.Collapsed;
            return;
        }

        var overview = await ApiService.Instance.GetAsync<MySubscriptionOverviewDto>(ApiEndpoints.Subscriptions.MY_SUBSCRIPTIONS);
        if (overview == null) return;

        SidebarPlanBorder.Visibility = Visibility.Visible;
        SidebarPlanBadgeText.Text = LocalizationService.Get(overview.StatusBadge);
        SidebarPlanTitleText.Text = LocalizationService.Get(overview.ActivePlansSummary);
        SidebarPlanDetailsText.Text = overview.NearestExpirationUtc.HasValue
            ? string.Format(LocalizationService.Get("UI_SUB_SIDEBAR_EXPIRES_FMT"), overview.NearestExpirationUtc.Value.ToLocalTime().ToString("dd.MM.yyyy"))
            : LocalizationService.Get("UI_SUB_SIDEBAR_FREE_PERPETUAL");

        var modulesChanged = ApiService.Instance.ActiveModules != overview.ActiveModules;
        var featuresChanged = ApiService.Instance.ActiveFeatures != overview.EffectiveFeatures;

        if (modulesChanged || featuresChanged)
        {
            ApiService.Instance.ActiveModules = overview.ActiveModules;
            ApiService.Instance.ActiveFeatures = overview.EffectiveFeatures;
            UpdateNavigationPermissions();

            if (MainFrame.Content is DashboardPage && !HasFeatureAccess(PlanFeatures.ADVANCED_ANALYTICS))
            {
                NavigateToDefaultAvailablePage();
            }
            else if (MainFrame.Content is MrpPage && !HasFeatureAccess(PlanFeatures.MRP_PLANNING))
            {
                NavigateToDefaultAvailablePage();
            }
        }
    }

    public void NavigateToAuth()
    {
        MainFrame.Navigate(new AuthPage());
        UpdateNavigationPermissions();
    }

    public void UpdateNavigationPermissions()
    {
        if (NavAdminButton == null || NavAuthButton == null || NavProfileButton == null || MainMenuPanel == null) return;

        if (!ApiService.Instance.IsAuthenticated)
        {
            MainMenuPanel.Visibility = Visibility.Collapsed;
            NavAdminButton.Visibility = Visibility.Collapsed;
            NavProfileButton.Visibility = Visibility.Collapsed;
            if (NavAuditButton != null) NavAuditButton.Visibility = Visibility.Collapsed;
            NavAuthButton.Visibility = Visibility.Visible;

            SidebarPlanBorder.Visibility = Visibility.Collapsed;
            UserProfilePanel.Visibility = Visibility.Collapsed;
            GuestPanel.Visibility = Visibility.Visible;
            return;
        }

        MainMenuPanel.Visibility = Visibility.Visible;

        var currentUser = ApiService.Instance.CurrentUser;
        var ps = PermissionService.Instance;

        GuestPanel.Visibility = Visibility.Collapsed;
        UserProfilePanel.Visibility = Visibility.Visible;
        SidebarPlanBorder.Visibility = ps.IsSuperAdmin ? Visibility.Collapsed : Visibility.Visible;

        UserNameTextBlock.Text = currentUser?.FullName ?? string.Empty;
        UserRoleTextBlock.Text = currentUser?.Role switch
        {
            TenantRole.SUPER_ADMIN => LocalizationService.Get("ROLE_SUPER_ADMIN"),
            TenantRole.OWNER => LocalizationService.Get("ROLE_OWNER"),
            TenantRole.TECHNOLOGIST => LocalizationService.Get("ROLE_TECHNOLOGIST"),
            TenantRole.STOREKEEPER => LocalizationService.Get("ROLE_STOREKEEPER"),
            TenantRole.SALES_MANAGER => LocalizationService.Get("ROLE_SALES_MANAGER"),
            TenantRole.ACCOUNTANT => LocalizationService.Get("ROLE_ACCOUNTANT"),
            TenantRole.OPERATOR => LocalizationService.Get("ROLE_OPERATOR"),
            TenantRole.AUDITOR => LocalizationService.Get("ROLE_AUDITOR"),
            _ => LocalizationService.Get("ROLE_EMPLOYEE")
        };

        NavAuthButton.Visibility = Visibility.Collapsed;

        var canViewDashboard = ps.HasPermission(AppPermission.DASHBOARD_VIEW) && HasFeatureAccess(PlanFeatures.ADVANCED_ANALYTICS);
        var canViewMrp = (ps.HasPermission(AppPermission.PROCUREMENT_VIEW) || ps.HasPermission(AppPermission.PRODUCTION_VIEW))
                         && HasFeatureAccess(PlanFeatures.MRP_PLANNING);

        SetButtonVisibility(NavDashboardButton, canViewDashboard);
        SetButtonVisibility(NavProductionSettingsButton, ps.HasPermission(AppPermission.RECIPES_MANAGE) || ps.HasPermission(AppPermission.RAW_MATERIALS_MANAGE));
        SetButtonVisibility(NavWarehouseAndSuppliersButton, ps.HasPermission(AppPermission.PROCUREMENT_VIEW) || ps.HasPermission(AppPermission.SUPPLIERS_MANAGE));
        SetButtonVisibility(NavMrpButton, canViewMrp);

        var canViewProduction = ps.HasPermission(AppPermission.PRODUCTION_VIEW) || ps.HasPermission(AppPermission.PRODUCTION_EXECUTE);

        ModulesHeaderGrid.Visibility = canViewProduction ? Visibility.Visible : Visibility.Collapsed;
        if (!canViewProduction)
        {
            ModulesConfigPanel.Visibility = Visibility.Collapsed;
        }

        ConfigureModuleButton(NavCheeseMakingButton, canViewProduction && !_hiddenModules.Contains(AppModule.CHEESE_MAKING));
        ConfigureModuleButton(NavBreweryButton, canViewProduction && !_hiddenModules.Contains(AppModule.BREWERY));
        ConfigureModuleButton(NavMeatProcessingButton, canViewProduction && !_hiddenModules.Contains(AppModule.MEAT_PROCESSING));
        ConfigureModuleButton(NavFermentationButton, canViewProduction && !_hiddenModules.Contains(AppModule.FERMENTATION));

        SetButtonVisibility(NavSalesButton, ps.HasPermission(AppPermission.SALES_VIEW) || ps.HasPermission(AppPermission.SALES_MANAGE));
        SetButtonVisibility(NavTraceabilityButton, ps.HasPermission(AppPermission.PRODUCTION_VIEW) || ps.HasPermission(AppPermission.PROCUREMENT_VIEW));
        SetButtonVisibility(NavAuditButton, ps.HasPermission(AppPermission.SETTINGS_MANAGE));

        SetButtonVisibility(NavProfileButton, ps.IsOwner || ps.IsSuperAdmin);
        SetButtonVisibility(NavAdminButton, ps.IsSuperAdmin);
    }

    public void NavigateToDefaultAvailablePage()
    {
        var ps = PermissionService.Instance;

        if (ps.HasPermission(AppPermission.DASHBOARD_VIEW) && HasFeatureAccess(PlanFeatures.ADVANCED_ANALYTICS))
        {
            MainFrame.Navigate(new DashboardPage());
            return;
        }

        if (ps.HasPermission(AppPermission.PRODUCTION_VIEW) || ps.HasPermission(AppPermission.PRODUCTION_EXECUTE))
        {
            if (!_hiddenModules.Contains(AppModule.CHEESE_MAKING))
            {
                MainFrame.Navigate(new CheeseMakingPage());
                return;
            }
            if (!_hiddenModules.Contains(AppModule.FERMENTATION))
            {
                MainFrame.Navigate(new FermentationPage());
                return;
            }
            MainFrame.Navigate(new CheeseMakingPage());
            return;
        }

        if (ps.HasPermission(AppPermission.RECIPES_MANAGE) || ps.HasPermission(AppPermission.RAW_MATERIALS_MANAGE))
        {
            MainFrame.Navigate(new ProductionSettingsPage());
            return;
        }

        if (ps.IsOwner || ps.IsSuperAdmin)
        {
            MainFrame.Navigate(new ProfilePage());
        }
    }

    private void ToggleModulesConfig_Click(object sender, RoutedEventArgs e)
    {
        ModulesConfigPanel.Visibility = ModulesConfigPanel.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void ModuleVisibilityCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || _isUpdatingModuleCheckboxes) return;

        UpdateHiddenModuleState(AppModule.CHEESE_MAKING, ChkModuleCheese.IsChecked != true);
        UpdateHiddenModuleState(AppModule.BREWERY, ChkModuleBrewery.IsChecked != true);
        UpdateHiddenModuleState(AppModule.MEAT_PROCESSING, ChkModuleMeat.IsChecked != true);
        UpdateHiddenModuleState(AppModule.FERMENTATION, ChkModuleFermentation.IsChecked != true);

        SaveHiddenModules();
        UpdateNavigationPermissions();
    }

    private void UpdateHiddenModuleState(AppModule module, bool isHidden)
    {
        if (isHidden)
            _hiddenModules.Add(module);
        else
            _hiddenModules.Remove(module);
    }

    private void LoadHiddenModules()
    {
        try
        {
            if (File.Exists(HiddenModulesFilePath))
            {
                var json = File.ReadAllText(HiddenModulesFilePath);
                var list = JsonSerializer.Deserialize<List<AppModule>>(json);
                if (list != null)
                {
                    _hiddenModules = new HashSet<AppModule>(list);
                }
            }
        }
        catch
        {
            _hiddenModules = new HashSet<AppModule>();
        }

        _isUpdatingModuleCheckboxes = true;
        ChkModuleCheese.IsChecked = !_hiddenModules.Contains(AppModule.CHEESE_MAKING);
        ChkModuleBrewery.IsChecked = !_hiddenModules.Contains(AppModule.BREWERY);
        ChkModuleMeat.IsChecked = !_hiddenModules.Contains(AppModule.MEAT_PROCESSING);
        ChkModuleFermentation.IsChecked = !_hiddenModules.Contains(AppModule.FERMENTATION);
        _isUpdatingModuleCheckboxes = false;
    }

    private void SaveHiddenModules()
    {
        try
        {
            var dir = Path.GetDirectoryName(HiddenModulesFilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonSerializer.Serialize(_hiddenModules.ToList());
            File.WriteAllText(HiddenModulesFilePath, json);
        }
        catch
        {
        }
    }

    private static void ConfigureModuleButton(Button? button, bool isVisible)
    {
        if (button != null)
        {
            button.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private static void SetButtonVisibility(Button? button, bool isVisible)
    {
        if (button != null)
        {
            button.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private bool HasFeatureAccess(PlanFeatures feature) =>
        PermissionService.Instance.IsSuperAdmin || ApiService.Instance.ActiveFeatures.HasFlag(feature);

    private void SidebarPlan_Click(object sender, MouseButtonEventArgs e)
    {
        if (PermissionService.Instance.IsOwner || PermissionService.Instance.IsSuperAdmin)
        {
            MainFrame.Navigate(new ProfilePage());
        }
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        ApiService.Instance.ClearAuthToken();
        ApiService.Instance.ClearTenantHeader();
        NavigateToAuth();
    }

    private void InitSettingsControls()
    {
        LanguageComboBox.ItemsSource = new[]
        {
            new { Code = ClientConstants.Cultures.RU, Display = LocalizationService.Get("LANG_RU_DISPLAY") },
            new { Code = ClientConstants.Cultures.UA, Display = LocalizationService.Get("LANG_UA_DISPLAY") },
            new { Code = ClientConstants.Cultures.EN, Display = LocalizationService.Get("LANG_EN_DISPLAY") }
        };
        LanguageComboBox.DisplayMemberPath = "Display";
        LanguageComboBox.SelectedValuePath = "Code";
        LanguageComboBox.SelectedValue = LocalizationService.CurrentCulture.Name;

        ThemeComboBox.ItemsSource = new[]
        {
            new { Code = ClientConstants.Themes.LIGHT, Display = LocalizationService.Get("THEME_LIGHT_DISPLAY") },
            new { Code = ClientConstants.Themes.DARK, Display = LocalizationService.Get("THEME_DARK_DISPLAY") }
        };
        ThemeComboBox.DisplayMemberPath = "Display";
        ThemeComboBox.SelectedValuePath = "Code";
        ThemeComboBox.SelectedValue = ThemeService.CurrentTheme;
    }

    private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || LanguageComboBox.SelectedValue is not string cultureCode) return;
        LocalizationService.SetCulture(cultureCode);
    }

    private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || ThemeComboBox.SelectedValue is not string themeName) return;
        ThemeService.SetTheme(themeName);
        RefreshUiContent();
    }

    private void OnLanguageChanged()
    {
        _isInitializing = true;
        InitSettingsControls();
        UpdateNavigationPermissions();
        if (ApiService.Instance.IsAuthenticated)
        {
            _ = LoadSidebarSubscriptionAsync();
        }
        _isInitializing = false;
        RefreshUiContent();
    }

    private void RefreshUiContent()
    {
        if (MainFrame.Content is object currentContent)
        {
            var contentType = currentContent.GetType();
            var defaultConstructor = contentType.GetConstructor(Type.EmptyTypes);
            if (defaultConstructor != null)
            {
                MainFrame.Navigate(Activator.CreateInstance(contentType));
            }
            else
            {
                var firstConstructor = contentType.GetConstructors().FirstOrDefault();
                if (firstConstructor != null)
                {
                    var args = new object?[firstConstructor.GetParameters().Length];
                    MainFrame.Navigate(Activator.CreateInstance(contentType, args));
                }
            }
        }
    }

    private void NavDashboard_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new DashboardPage());
    private void NavProductionSettings_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new ProductionSettingsPage());
    private void NavWarehouseAndSuppliers_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new WarehouseAndSuppliersPage());
    private void NavMrp_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new MrpPage());

    private void NavCheeseMaking_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new CheeseMakingPage());
    private void NavBrewery_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new CheeseMakingPage());
    private void NavMeatProcessing_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new CheeseMakingPage());
    private void NavFermentation_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new FermentationPage());

    private void NavSales_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new SalesPage());
    private void NavTraceability_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new TraceabilityPage());
    private void NavAudit_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new AuditPage());
    private void NavProfile_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new ProfilePage());
    private void NavAdmin_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new AdminPage());
    private void NavAuth_Click(object sender, RoutedEventArgs e) => NavigateToAuth();
    // TODO: TEST_LOGO_SHOWCASE - удалить после проверки эффектов логотипа
    private void NavLogoTest_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new ModulePreviewPage());
}