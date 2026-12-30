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
using CraftFlow.Wpf.Pages.Brewery;
using CraftFlow.Wpf.Pages.CheeseMaking;
using CraftFlow.Wpf.Pages.Dashboard;
using CraftFlow.Wpf.Pages.Fermentation;
using CraftFlow.Wpf.Pages.MeatProcessing;
using CraftFlow.Wpf.Pages.Mrp;
using CraftFlow.Wpf.Pages.ProductionSettings;
using CraftFlow.Wpf.Pages.Profile;
using CraftFlow.Wpf.Pages.Sales;
using CraftFlow.Wpf.Pages.SemiFinished;
using CraftFlow.Wpf.Pages.Subscriptions;
using CraftFlow.Wpf.Pages.Traceability;
using CraftFlow.Wpf.Pages.WarehouseAndSuppliers;
using CraftFlow.Wpf.Services;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace CraftFlow.Wpf;

public partial class MainWindow : Window
{
    private const string HIDDEN_MODULES_FOLDER = "CraftFlow";
    private const string HIDDEN_MODULES_FILE = "hidden_modules.json";
    private const string RES_ORBIT_LETTER_BRUSH = "BrandOrbitLetterBrush";
    private const string RES_ORBIT_SEPARATOR_BRUSH = "BrandOrbitSeparatorBrush";

    private const string ORBIT_SLOGAN_PATTERN = "SYSTEM OVER CHAOS • TRUST THE PROCESS • ";
    private const string ORBIT_LETTER_COLOR_HEX = "#5B88A3";
    private const string ORBIT_SEPARATOR_COLOR_HEX = "#3B6E8C";
    private const char ORBIT_SEPARATOR_CHAR = '•';

    private const double ORBIT_CANVAS_SIZE = 108.0;
    private const double ORBIT_TEXT_RADIUS = 46.0;
    private const double ORBIT_CHAR_BOX_SIZE = 10.0;
    private const double ORBIT_CHAR_FONT_SIZE = 5.8;
    private const double FULL_CIRCLE_DEGREES = 360.0;
    private const double TOP_ANGLE_OFFSET_DEGREES = 90.0;

    private const int BEACON_MIN_INTERVAL_MS = 8000;
    private const int BEACON_MAX_INTERVAL_MS = 10001;
    private const int BEACON_TYPES_COUNT = 5;

    private const string DATE_FORMAT_SHORT = "dd.MM.yyyy";

    private const string RES_NAV_ACTIVE_BG = "NavActiveBackgroundBrush";
    private const string RES_NAV_ACTIVE_BORDER = "NavActiveBorderBrush";
    private const double WORKSPACE_LEFT_OFFSET = 264.0;

    private static readonly string HiddenModulesFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        HIDDEN_MODULES_FOLDER,
        HIDDEN_MODULES_FILE);

    private readonly DispatcherTimer _beaconTimer = new();
    private readonly Random _beaconRandom = new();
    private int _lastBeaconIndex = -1;

    private bool _isInitializing = true;
    private bool _isUpdatingModuleCheckboxes;
    private HashSet<AppModule> _hiddenModules = new();
    private Border? _activeNavBorder;

    public MainWindow() : this(null) { }

    public MainWindow(DashboardSummaryDto? initialSummary)
    {
        InitializeComponent();
        Title = ClientConstants.APP_TITLE;

        InitBrandStamp();
        LoadHiddenModules();

        LocalizationService.LanguageChanged += OnLanguageChanged;
        SizeChanged += (_, _) => UpdateModuleConnectorPosition();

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
                SetActiveNavIndicator(NavDashboardBorder);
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
            ? string.Format(LocalizationService.Get("UI_SUB_SIDEBAR_EXPIRES_FMT"), overview.NearestExpirationUtc.Value.ToLocalTime().ToString(DATE_FORMAT_SHORT))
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
        SetActiveNavIndicator(null);
        MainFrame.Navigate(new AuthPage());
        UpdateNavigationPermissions();
    }

    public void UpdateNavigationPermissions()
    {
        if (NavAdminButton == null || NavAuthButton == null || NavProfileButton == null || MainMenuPanel == null) return;

        if (!ApiService.Instance.IsAuthenticated)
        {
            MainMenuPanel.Visibility = Visibility.Collapsed;
            ConfigureModuleRow(NavAdminBorder, NavAdminButton, false);
            ConfigureModuleRow(NavProfileBorder, NavProfileButton, false);
            ConfigureModuleRow(NavAuditBorder, NavAuditButton, false);
            NavAuthButton.Visibility = Visibility.Visible;

            SidebarPlanBorder.Visibility = Visibility.Collapsed;
            UserProfilePanel.Visibility = Visibility.Collapsed;
            GuestPanel.Visibility = Visibility.Visible;
            SetActiveNavIndicator(null);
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

        ConfigureModuleRow(NavDashboardBorder, NavDashboardButton, canViewDashboard);
        ConfigureModuleRow(NavProductionSettingsBorder, NavProductionSettingsButton, ps.HasPermission(AppPermission.RECIPES_MANAGE) || ps.HasPermission(AppPermission.RAW_MATERIALS_MANAGE));
        ConfigureModuleRow(NavWarehouseAndSuppliersBorder, NavWarehouseAndSuppliersButton, ps.HasPermission(AppPermission.PROCUREMENT_VIEW) || ps.HasPermission(AppPermission.SUPPLIERS_MANAGE));
        ConfigureModuleRow(NavMrpBorder, NavMrpButton, canViewMrp);

        var canViewProduction = ps.HasPermission(AppPermission.PRODUCTION_VIEW) || ps.HasPermission(AppPermission.PRODUCTION_EXECUTE);

        ModulesHeaderGrid.Visibility = canViewProduction ? Visibility.Visible : Visibility.Collapsed;
        if (!canViewProduction)
        {
            ModulesConfigPanel.Visibility = Visibility.Collapsed;
        }

        ConfigureModuleRow(NavSemiFinishedBorder, NavSemiFinishedButton, canViewProduction);
        ConfigureModuleRow(NavCheeseBorder, NavCheeseMakingButton, canViewProduction && !_hiddenModules.Contains(AppModule.CHEESE_MAKING));
        ConfigureModuleRow(NavBreweryBorder, NavBreweryButton, canViewProduction && !_hiddenModules.Contains(AppModule.BREWERY));
        ConfigureModuleRow(NavMeatBorder, NavMeatProcessingButton, canViewProduction && !_hiddenModules.Contains(AppModule.MEAT_PROCESSING));
        ConfigureModuleRow(NavFermentationBorder, NavFermentationButton, canViewProduction && !_hiddenModules.Contains(AppModule.FERMENTATION));

        ConfigureModuleRow(NavSalesBorder, NavSalesButton, ps.HasPermission(AppPermission.SALES_VIEW) || ps.HasPermission(AppPermission.SALES_MANAGE));
        ConfigureModuleRow(NavTraceabilityBorder, NavTraceabilityButton, ps.HasPermission(AppPermission.PRODUCTION_VIEW) || ps.HasPermission(AppPermission.PROCUREMENT_VIEW));
        ConfigureModuleRow(NavAuditBorder, NavAuditButton, ps.HasPermission(AppPermission.SETTINGS_MANAGE));

        ConfigureModuleRow(NavProfileBorder, NavProfileButton, ps.IsOwner || ps.IsSuperAdmin);
        ConfigureModuleRow(NavAdminBorder, NavAdminButton, ps.IsSuperAdmin);

        UpdateModuleConnectorPosition();
    }

    public void NavigateToDefaultAvailablePage()
    {
        var ps = PermissionService.Instance;

        if (ps.HasPermission(AppPermission.DASHBOARD_VIEW) && HasFeatureAccess(PlanFeatures.ADVANCED_ANALYTICS))
        {
            SetActiveNavIndicator(NavDashboardBorder);
            MainFrame.Navigate(new DashboardPage());
            return;
        }

        if (ps.HasPermission(AppPermission.PRODUCTION_VIEW) || ps.HasPermission(AppPermission.PRODUCTION_EXECUTE))
        {
            if (!_hiddenModules.Contains(AppModule.CHEESE_MAKING))
            {
                SetActiveNavIndicator(NavCheeseBorder);
                MainFrame.Navigate(new CheeseMakingPage());
                return;
            }
            if (!_hiddenModules.Contains(AppModule.BREWERY))
            {
                SetActiveNavIndicator(NavBreweryBorder);
                MainFrame.Navigate(new BreweryPage());
                return;
            }
            if (!_hiddenModules.Contains(AppModule.MEAT_PROCESSING))
            {
                SetActiveNavIndicator(NavMeatBorder);
                MainFrame.Navigate(new MeatProcessingPage());
                return;
            }
            if (!_hiddenModules.Contains(AppModule.FERMENTATION))
            {
                SetActiveNavIndicator(NavFermentationBorder);
                MainFrame.Navigate(new FermentationPage());
                return;
            }
        }

        if (ps.HasPermission(AppPermission.RECIPES_MANAGE) || ps.HasPermission(AppPermission.RAW_MATERIALS_MANAGE))
        {
            SetActiveNavIndicator(NavProductionSettingsBorder);
            MainFrame.Navigate(new ProductionSettingsPage());
            return;
        }

        if (ps.IsOwner || ps.IsSuperAdmin)
        {
            SetActiveNavIndicator(NavProfileBorder);
            MainFrame.Navigate(new ProfilePage());
        }
    }

    public void RefreshUiContent()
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

    private void ToggleModulesConfig_Click(object sender, RoutedEventArgs e)
    {
        ModulesConfigPanel.Visibility = ModulesConfigPanel.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;

        UpdateModuleConnectorPosition();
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

    private static void ConfigureModuleRow(FrameworkElement? row, Button? button, bool isVisible)
    {
        var visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
        if (row != null) row.Visibility = visibility;
        if (button != null) button.Visibility = visibility;
    }

    private static void SetButtonVisibility(Button? button, bool isVisible)
    {
        if (button != null)
        {
            button.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void SetActiveModuleIndicator(AppModule? module)
    {
        var border = module switch
        {
            AppModule.CHEESE_MAKING => NavCheeseBorder,
            AppModule.BREWERY => NavBreweryBorder,
            AppModule.MEAT_PROCESSING => NavMeatBorder,
            AppModule.FERMENTATION => NavFermentationBorder,
            _ => null
        };
        SetActiveNavIndicator(border);
    }

    private void SetActiveNavIndicator(Border? targetBorder)
    {
        if (_activeNavBorder != null && _activeNavBorder != targetBorder)
        {
            ApplyModuleFrame(_activeNavBorder, false);
        }

        _activeNavBorder = targetBorder;

        if (_activeNavBorder != null)
        {
            ApplyModuleFrame(_activeNavBorder, true);
        }

        UpdateModuleConnectorPosition();
    }

    private static void ApplyModuleFrame(Border containerBorder, bool isActive)
    {
        if (isActive)
        {
            containerBorder.SetResourceReference(Border.BackgroundProperty, RES_NAV_ACTIVE_BG);
            containerBorder.SetResourceReference(Border.BorderBrushProperty, RES_NAV_ACTIVE_BORDER);
        }
        else
        {
            containerBorder.Background = Brushes.Transparent;
            containerBorder.BorderBrush = Brushes.Transparent;
        }
    }

    private void SidebarScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        UpdateModuleConnectorPosition();
    }

    private void UpdateModuleConnectorPosition()
    {
        if (ModuleConnectorLine == null || RootGrid == null || SidebarScrollViewer == null) return;

        var activeBorder = _activeNavBorder;
        if (activeBorder == null || activeBorder.Visibility != Visibility.Visible)
        {
            ModuleConnectorLine.Visibility = Visibility.Collapsed;
            return;
        }

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (_activeNavBorder != activeBorder || activeBorder.Visibility != Visibility.Visible || activeBorder.ActualHeight <= 0)
            {
                ModuleConnectorLine.Visibility = Visibility.Collapsed;
                return;
            }

            var itemTopLeft = activeBorder.TransformToAncestor(RootGrid).Transform(new Point(0, 0));
            var scrollTopLeft = SidebarScrollViewer.TransformToAncestor(RootGrid).Transform(new Point(0, 0));

            double centerY = itemTopLeft.Y + (activeBorder.ActualHeight / 2.0);
            double minVisibleY = scrollTopLeft.Y;
            double maxVisibleY = scrollTopLeft.Y + SidebarScrollViewer.ViewportHeight;

            if (centerY < minVisibleY || centerY > maxVisibleY)
            {
                ModuleConnectorLine.Visibility = Visibility.Collapsed;
                return;
            }

            double startX = itemTopLeft.X + activeBorder.ActualWidth;
            double lineWidth = WORKSPACE_LEFT_OFFSET - startX;

            if (lineWidth <= 0)
            {
                ModuleConnectorLine.Visibility = Visibility.Collapsed;
                return;
            }

            Canvas.SetLeft(ModuleConnectorLine, startX);
            Canvas.SetTop(ModuleConnectorLine, Math.Round(centerY));
            ModuleConnectorLine.Width = lineWidth;
            ModuleConnectorLine.Visibility = Visibility.Visible;
        });
    }

    private bool HasFeatureAccess(PlanFeatures feature) =>
        PermissionService.Instance.IsSuperAdmin || ApiService.Instance.ActiveFeatures.HasFlag(feature);

    private void SidebarPlan_Click(object sender, MouseButtonEventArgs e)
    {
        if (PermissionService.Instance.IsOwner || PermissionService.Instance.IsSuperAdmin)
        {
            SetActiveNavIndicator(NavProfileBorder);
            MainFrame.Navigate(new ProfilePage());
        }
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        ApiService.Instance.ClearAuthToken();
        ApiService.Instance.ClearTenantHeader();
        NavigateToAuth();
    }

    private void OnLanguageChanged()
    {
        UpdateNavigationPermissions();
        if (ApiService.Instance.IsAuthenticated)
        {
            _ = LoadSidebarSubscriptionAsync();
        }
        RefreshUiContent();
    }

    private void NavDashboard_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavDashboardBorder); MainFrame.Navigate(new DashboardPage()); }
    private void NavProductionSettings_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavProductionSettingsBorder); MainFrame.Navigate(new ProductionSettingsPage()); }
    private void NavWarehouseAndSuppliers_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavWarehouseAndSuppliersBorder); MainFrame.Navigate(new WarehouseAndSuppliersPage()); }
    private void NavMrp_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavMrpBorder); MainFrame.Navigate(new MrpPage()); }

    private void NavSemiFinished_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavSemiFinishedBorder); MainFrame.Navigate(new SemiFinishedPage()); }
    private void NavCheeseMaking_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavCheeseBorder); MainFrame.Navigate(new CheeseMakingPage()); }
    private void NavBrewery_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavBreweryBorder); MainFrame.Navigate(new BreweryPage()); }
    private void NavMeatProcessing_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavMeatBorder); MainFrame.Navigate(new MeatProcessingPage()); }
    private void NavFermentation_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavFermentationBorder); MainFrame.Navigate(new FermentationPage()); }

    private void NavSales_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavSalesBorder); MainFrame.Navigate(new SalesPage()); }
    private void NavTraceability_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavTraceabilityBorder); MainFrame.Navigate(new TraceabilityPage()); }
    private void NavAudit_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavAuditBorder); MainFrame.Navigate(new AuditPage()); }
    private void NavProfile_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavProfileBorder); MainFrame.Navigate(new ProfilePage()); }
    private void NavAdmin_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(NavAdminBorder); MainFrame.Navigate(new AdminPage()); }
    private void NavAuth_Click(object sender, RoutedEventArgs e) => NavigateToAuth();
    // TODO: TEST_LOGO_SHOWCASE - удалить после проверки эффектов логотипа
    private void NavLogoTest_Click(object sender, RoutedEventArgs e) { SetActiveNavIndicator(null); MainFrame.Navigate(new ModulePreviewPage()); }

    private void InitBrandStamp()
    {
        BuildOrbitSlogan();

        _beaconTimer.Tick += OnBeaconTimerTick;
        Closed += (_, _) => _beaconTimer.Stop();
        UserSettingsService.LogoAnimationChanged += OnLogoAnimationChanged;

        if (UserSettingsService.IsLogoAnimationEnabled)
        {
            ScheduleNextBeacon();
        }
    }

    private void OnLogoAnimationChanged()
    {
        Dispatcher.Invoke(() =>
        {
            if (UserSettingsService.IsLogoAnimationEnabled)
            {
                ScheduleNextBeacon();
            }
            else
            {
                StopAndResetBrandBeacons();
            }
        });
    }

    private void StopAndResetBrandBeacons()
    {
        _beaconTimer.Stop();

        InnerDotsRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        StampOrbitRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        LogoGlareRect.BeginAnimation(OpacityProperty, null);
        LogoGlareTranslate.BeginAnimation(TranslateTransform.XProperty, null);
        TitleBlock.BeginAnimation(OpacityProperty, null);
        TitleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        TitleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        SubtitleBlock.BeginAnimation(OpacityProperty, null);
        InnerDotsEllipse.BeginAnimation(OpacityProperty, null);

        LogoGlareRect.Opacity = 0;
        TitleBlock.Opacity = 1.0;
        TitleScale.ScaleX = 1.0;
        TitleScale.ScaleY = 1.0;
        SubtitleBlock.Opacity = 0.9;
        InnerDotsEllipse.Opacity = 0.85;
    }

    private void BuildOrbitSlogan()
    {
        double center = ORBIT_CANVAS_SIZE / 2.0;
        double halfBox = ORBIT_CHAR_BOX_SIZE / 2.0;
        double stepAngle = FULL_CIRCLE_DEGREES / ORBIT_SLOGAN_PATTERN.Length;

        for (int i = 0; i < ORBIT_SLOGAN_PATTERN.Length; i++)
        {
            char ch = ORBIT_SLOGAN_PATTERN[i];
            double angleDeg = i * stepAngle;
            double angleRad = (angleDeg - TOP_ANGLE_OFFSET_DEGREES) * Math.PI / 180.0;

            var charBlock = new TextBlock
            {
                Text = ch.ToString(),
                FontSize = ORBIT_CHAR_FONT_SIZE,
                FontWeight = FontWeights.Bold,
                Width = ORBIT_CHAR_BOX_SIZE,
                Height = ORBIT_CHAR_BOX_SIZE,
                TextAlignment = TextAlignment.Center,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(angleDeg)
            };

            charBlock.SetResourceReference(
                TextBlock.ForegroundProperty,
                ch == ORBIT_SEPARATOR_CHAR ? RES_ORBIT_SEPARATOR_BRUSH : RES_ORBIT_LETTER_BRUSH);

            double x = center + ORBIT_TEXT_RADIUS * Math.Cos(angleRad) - halfBox;
            double y = center + ORBIT_TEXT_RADIUS * Math.Sin(angleRad) - halfBox;

            Canvas.SetLeft(charBlock, x);
            Canvas.SetTop(charBlock, y);
            StampOrbitCanvas.Children.Add(charBlock);
        }
    }

    private void ScheduleNextBeacon()
    {
        if (!UserSettingsService.IsLogoAnimationEnabled) return;

        int delayMs = _beaconRandom.Next(BEACON_MIN_INTERVAL_MS, BEACON_MAX_INTERVAL_MS);
        _beaconTimer.Interval = TimeSpan.FromMilliseconds(delayMs);
        _beaconTimer.Start();
    }

    private void OnBeaconTimerTick(object? sender, EventArgs e)
    {
        _beaconTimer.Stop();

        if (!UserSettingsService.IsLogoAnimationEnabled) return;

        int nextBeacon;
        do
        {
            nextBeacon = _beaconRandom.Next(0, BEACON_TYPES_COUNT);
        }
        while (nextBeacon == _lastBeaconIndex);

        _lastBeaconIndex = nextBeacon;

        switch (nextBeacon)
        {
            case 0:
                RunInnerDotsBeacon();
                break;
            case 1:
                RunOuterStampBeacon();
                break;
            case 2:
                RunLogoGlareBeacon();
                break;
            case 3:
                RunTitlePulseBeacon();
                break;
            case 4:
                RunSubtitleGlowBeacon();
                break;
        }

        ScheduleNextBeacon();
    }

    private void RunInnerDotsBeacon()
    {
        double currentAngle = InnerDotsRotate.Angle % FULL_CIRCLE_DEGREES;
        var anim = new DoubleAnimation
        {
            From = currentAngle,
            To = currentAngle - 180.0,
            Duration = TimeSpan.FromSeconds(1.0),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        InnerDotsRotate.BeginAnimation(RotateTransform.AngleProperty, anim);
    }

    private void RunOuterStampBeacon()
    {
        double currentAngle = StampOrbitRotate.Angle % FULL_CIRCLE_DEGREES;
        var anim = new DoubleAnimation
        {
            From = currentAngle,
            To = currentAngle + 72.0,
            Duration = TimeSpan.FromSeconds(1.1),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        StampOrbitRotate.BeginAnimation(RotateTransform.AngleProperty, anim);
    }

    private void RunLogoGlareBeacon()
    {
        var sweepAnim = new DoubleAnimation
        {
            From = -55.0,
            To = 55.0,
            Duration = TimeSpan.FromSeconds(0.85),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        var opacityAnim = new DoubleAnimationUsingKeyFrames
        {
            Duration = TimeSpan.FromSeconds(0.85)
        };
        opacityAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromPercent(0.0)));
        opacityAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromPercent(0.45)));
        opacityAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromPercent(1.0)));

        LogoGlareRect.BeginAnimation(OpacityProperty, opacityAnim);
        LogoGlareTranslate.BeginAnimation(TranslateTransform.XProperty, sweepAnim);
    }

    private void RunTitlePulseBeacon()
    {
        var opacityAnim = new DoubleAnimation
        {
            From = 1.0,
            To = 0.45,
            Duration = TimeSpan.FromSeconds(0.5),
            AutoReverse = true,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        var scaleAnim = new DoubleAnimation
        {
            From = 1.0,
            To = 1.03,
            Duration = TimeSpan.FromSeconds(0.5),
            AutoReverse = true,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        TitleBlock.BeginAnimation(OpacityProperty, opacityAnim);
        TitleScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
        TitleScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
    }

    private void RunSubtitleGlowBeacon()
    {
        var subOpacity = new DoubleAnimation
        {
            From = 0.9,
            To = 0.35,
            Duration = TimeSpan.FromSeconds(0.5),
            AutoReverse = true,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        var dotsOpacity = new DoubleAnimation
        {
            From = 0.85,
            To = 0.25,
            Duration = TimeSpan.FromSeconds(0.5),
            AutoReverse = true,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        SubtitleBlock.BeginAnimation(OpacityProperty, subOpacity);
        InnerDotsEllipse.BeginAnimation(OpacityProperty, dotsOpacity);
    }
}