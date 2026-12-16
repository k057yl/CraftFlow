using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Accounts;
using CraftFlow.SharedKernel.Dtos.Subscriptions;
using CraftFlow.SharedKernel.Enums;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.Wpf.Constants;
using CraftFlow.Wpf.Pages.Profile.Windows;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Profile;

public class ModuleOverviewRowVm
{
    public string ModuleTitle { get; init; } = string.Empty;
    public string StatusText { get; init; } = string.Empty;
    public bool IsPaid { get; init; }
}

public class ModuleTabVm
{
    public AppModule Module { get; init; }
    public string Prefix { get; init; } = string.Empty;
    public string ShortTitle { get; init; } = string.Empty;
    public string FullTitle { get; init; } = string.Empty;
    public string CurrentTier { get; init; } = "FREE";
    public DateTime? ExpiresAtUtc { get; init; }
    public bool IsSelected { get; set; }
}

public class TierCardVm
{
    public string TierCode { get; init; } = string.Empty;
    public string PlanCode { get; init; } = string.Empty;
    public string TierTitle { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;

    public string BatchesText { get; init; } = string.Empty;
    public string WarehousesText { get; init; } = string.Empty;
    public string ChambersText { get; init; } = string.Empty;
    public string UsersText { get; init; } = string.Empty;
    public string AuditText { get; init; } = string.Empty;

    public bool HasPdfExport { get; init; }
    public bool HasExcelExport { get; init; }
    public bool HasAnalytics { get; init; }
    public bool HasMrp { get; init; }

    public bool IsCurrent { get; init; }
    public bool IsFreeTier { get; init; }

    public string PdfExportText => HasPdfExport ? Get("PROFILE_SUB_FEAT_PDF_YES") : Get("PROFILE_SUB_FEAT_PDF_NO");
    public string ExcelExportText => HasExcelExport ? Get("PROFILE_SUB_FEAT_EXCEL_YES") : Get("PROFILE_SUB_FEAT_EXCEL_NO");
    public string AnalyticsText => HasAnalytics ? Get("PROFILE_SUB_FEAT_ANALYTICS_YES") : Get("PROFILE_SUB_FEAT_ANALYTICS_NO");
    public string MrpText => HasMrp ? Get("PROFILE_SUB_FEAT_MRP_YES") : Get("PROFILE_SUB_FEAT_MRP_NO");

    public Visibility CurrentBadgeVisibility => IsCurrent ? Visibility.Visible : Visibility.Collapsed;
    public bool IsActionEnabled => !IsFreeTier;

    public string ActionButtonText
    {
        get
        {
            if (IsFreeTier)
                return IsCurrent ? Get("PROFILE_SUB_BTN_ACTIVE") : Get("PROFILE_SUB_BTN_BASIC");

            if (IsCurrent)
                return Get("PROFILE_SUB_BTN_RENEW");

            return Get("PROFILE_SUB_BTN_SWITCH");
        }
    }
}

public partial class ProfilePage : Page
{
    private const string ENDPOINT_USER_PROFILE = "api/identity/profile";
    private const string SEGMENT_DEACTIVATE = "deactivate";
    private const string SEGMENT_CONFIRM = "confirm";

    private const string TIER_FREE = "FREE";
    private const string TIER_STARTER = "STARTER";
    private const string TIER_STANDARD = "STANDARD";
    private const string TIER_PRO = "PRO";

    private const string PREFIX_CHEESE = "CHEESE";
    private const string PREFIX_BEER = "BEER";
    private const string PREFIX_MEAT = "MEAT";
    private const string PREFIX_FERMENTATION = "FERMENTATION";

    private const string PAY_EVENT_EXTENDED = "SUB_PAY_EXTENDED";
    private const string PAY_EVENT_INVOICE_APPROVED = "SUB_PAY_INVOICE_APPROVED";
    private const string PAY_EVENT_ACTIVATED = "SUB_PAY_ACTIVATED";

    private const string DATE_FORMAT_SHORT = "dd.MM.yyyy";
    private const string DATE_FORMAT_FULL = "dd.MM.yyyy HH:mm";
    private const string EMPTY_VALUE_PLACEHOLDER = "-";
    private const int DEFAULT_SUBSCRIPTION_DAYS = 30;

    private const string PROP_DISPLAY = "Display";
    private const string PROP_CODE = "Code";

    private const string RES_SUCCESS_BRUSH = "SuccessBrush";
    private const string RES_SECONDARY_BRUSH = "SecondaryBrush";

    private List<ModuleTabVm> _moduleTabs = [];
    private AppModule _selectedModule = AppModule.NONE;
    private bool _isInitializingUiSettings = true;

    public ProfilePage() : this(null)
    {
    }

    public ProfilePage(object? initialModule = null)
    {
        InitializeComponent();

        if (initialModule is AppModule mod && mod != AppModule.NONE)
        {
            _selectedModule = mod;
            TabSubscriptionBtn.IsChecked = true;
        }

        InitRoleComboBox();
        InitUiSettingsControls();
        _ = LoadUserDataAsync();
    }

    private void SubMenuTab_Checked(object sender, RoutedEventArgs e)
    {
        if (AccountSectionGrid == null
            || SubscriptionSectionGrid == null
            || NotificationsSectionGrid == null
            || TeamSectionGrid == null)
        {
            return;
        }

        AccountSectionGrid.Visibility = TabAccountBtn.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        SubscriptionSectionGrid.Visibility = TabSubscriptionBtn.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        NotificationsSectionGrid.Visibility = TabNotificationsBtn.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        TeamSectionGrid.Visibility = TabTeamBtn.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private static Brush GetThemeBrush(string key, Brush fallback) =>
        Application.Current.TryFindResource(key) as Brush ?? fallback;

    private void InitRoleComboBox()
    {
        NewUserRoleComboBox.ItemsSource = new[]
        {
            new { Role = TenantRole.ACCOUNTANT, Display = Get("ROLE_ACCOUNTANT") },
            new { Role = TenantRole.TECHNOLOGIST, Display = Get("ROLE_TECHNOLOGIST") },
            new { Role = TenantRole.OPERATOR, Display = Get("ROLE_OPERATOR") },
            new { Role = TenantRole.STOREKEEPER, Display = Get("ROLE_STOREKEEPER") },
            new { Role = TenantRole.SALES_MANAGER, Display = Get("ROLE_SALES_MANAGER") },
            new { Role = TenantRole.AUDITOR, Display = Get("ROLE_AUDITOR") }
        };
        NewUserRoleComboBox.DisplayMemberPath = PROP_DISPLAY;
        NewUserRoleComboBox.SelectedValuePath = "Role";
        NewUserRoleComboBox.SelectedIndex = 0;
    }

    private void InitUiSettingsControls()
    {
        _isInitializingUiSettings = true;

        ProfileLanguageComboBox.ItemsSource = new[]
        {
            new { Code = ClientConstants.Cultures.RU, Display = Get("LANG_RU_DISPLAY") },
            new { Code = ClientConstants.Cultures.UA, Display = Get("LANG_UA_DISPLAY") },
            new { Code = ClientConstants.Cultures.EN, Display = Get("LANG_EN_DISPLAY") }
        };
        ProfileLanguageComboBox.DisplayMemberPath = PROP_DISPLAY;
        ProfileLanguageComboBox.SelectedValuePath = PROP_CODE;
        ProfileLanguageComboBox.SelectedValue = CurrentCulture.Name;

        ProfileThemeComboBox.ItemsSource = new[]
        {
            new { Code = ClientConstants.Themes.LIGHT, Display = Get("THEME_LIGHT_DISPLAY") },
            new { Code = ClientConstants.Themes.DARK, Display = Get("THEME_DARK_DISPLAY") }
        };
        ProfileThemeComboBox.DisplayMemberPath = PROP_DISPLAY;
        ProfileThemeComboBox.SelectedValuePath = PROP_CODE;
        ProfileThemeComboBox.SelectedValue = ThemeService.CurrentTheme;

        LogoAnimationCheckBox.IsChecked = UserSettingsService.IsLogoAnimationEnabled;

        _isInitializingUiSettings = false;
    }

    private void ProfileLanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingUiSettings || ProfileLanguageComboBox.SelectedValue is not string cultureCode) return;
        SetCulture(cultureCode);
    }

    private void ProfileThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingUiSettings || ProfileThemeComboBox.SelectedValue is not string themeName) return;
        ThemeService.SetTheme(themeName);

        if (Application.Current.MainWindow is MainWindow mainWindow)
        {
            mainWindow.RefreshUiContent();
        }
    }

    private void LogoAnimationCheckBox_Click(object sender, RoutedEventArgs e)
    {
        if (_isInitializingUiSettings) return;
        UserSettingsService.SaveLogoAnimation(LogoAnimationCheckBox.IsChecked == true);
    }

    private async Task LoadUserDataAsync()
    {
        var user = ApiService.Instance.CurrentUser;
        if (user == null) return;

        NameTextBlock.Text = user.FullName;
        EmailTextBlock.Text = user.Email;
        RoleTextBlock.Text = GetRoleDisplayName(user.Role);

        if (string.IsNullOrWhiteSpace(user.Email))
        {
            var profile = await ApiService.Instance.GetAsync<UserProfileDto>(ENDPOINT_USER_PROFILE);
            if (profile != null && !string.IsNullOrWhiteSpace(profile.Email))
            {
                user.Email = profile.Email;
                user.Role = profile.Role;
                EmailTextBlock.Text = profile.Email;
                RoleTextBlock.Text = GetRoleDisplayName(profile.Role);
            }
        }

        bool isOwner = PermissionService.Instance.IsOwner;
        bool isSuperAdmin = PermissionService.Instance.IsSuperAdmin || user.Role == TenantRole.SUPER_ADMIN;

        TabTeamBtn.Visibility = (isOwner || isSuperAdmin) ? Visibility.Visible : Visibility.Collapsed;
        TeamManagementBorder.Visibility = (isOwner || isSuperAdmin) ? Visibility.Visible : Visibility.Collapsed;
        DangerZoneBorder.Visibility = (isOwner && !isSuperAdmin) ? Visibility.Visible : Visibility.Collapsed;

        var tasks = new List<Task>
        {
            LoadSubscriptionOverviewAsync(),
            LoadTelegramStatusAsync()
        };

        if (isOwner || isSuperAdmin)
        {
            tasks.Add(LoadTeamUsersAsync());
        }

        await Task.WhenAll(tasks);
    }

    private async Task LoadTelegramStatusAsync()
    {
        var status = await ApiService.Instance.GetTelegramStatusAsync();
        if (status == null)
        {
            TelegramNotLinkedPanel.Visibility = Visibility.Visible;
            TelegramLinkedPanel.Visibility = Visibility.Collapsed;
            return;
        }

        if (status.IsLinked)
        {
            TelegramStatusBadge.Background = GetThemeBrush(RES_SUCCESS_BRUSH, new SolidColorBrush(Color.FromRgb(22, 163, 74)));
            TelegramStatusBadgeText.Text = Get("PROFILE_TG_STATUS_LINKED");

            TelegramNotLinkedPanel.Visibility = Visibility.Collapsed;
            TelegramLinkedPanel.Visibility = Visibility.Visible;

            TelegramUsernameText.Text = !string.IsNullOrWhiteSpace(status.Username)
                ? $"@{status.Username}"
                : Get("PROFILE_TG_USERNAME_HIDDEN");

            TelegramLinkedAtText.Text = status.LinkedAtUtc.HasValue
                ? status.LinkedAtUtc.Value.ToLocalTime().ToString(DATE_FORMAT_FULL)
                : EMPTY_VALUE_PLACEHOLDER;

            TelegramNotificationsCheckBox.IsChecked = status.IsNotificationsEnabled;
        }
        else
        {
            TelegramStatusBadge.Background = GetThemeBrush(RES_SECONDARY_BRUSH, new SolidColorBrush(Color.FromRgb(82, 88, 102)));
            TelegramStatusBadgeText.Text = Get("PROFILE_TG_STATUS_NOT_LINKED");

            TelegramNotLinkedPanel.Visibility = Visibility.Visible;
            TelegramLinkedPanel.Visibility = Visibility.Collapsed;
        }
    }

    private async void ConnectTelegram_Click(object sender, RoutedEventArgs e)
    {
        ConnectTelegramBtn.IsEnabled = false;
        try
        {
            var linkDto = await ApiService.Instance.GenerateTelegramLinkAsync();

            if (linkDto == null || string.IsNullOrWhiteSpace(linkDto.DeepLinkUrl))
            {
                MessageBox.Show(Get("PROFILE_TG_ERR_LINK_GENERATE"), Get("UI_CAPTION_ERROR"), MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = linkDto.DeepLinkUrl,
                UseShellExecute = true
            });

            MessageBox.Show(Get("PROFILE_TG_MSG_LINK_OPENED"), Get("UI_CAPTION_NOTIFICATION"), MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadTelegramStatusAsync();
        }
        finally
        {
            ConnectTelegramBtn.IsEnabled = true;
        }
    }

    private async void RefreshTelegramStatus_Click(object sender, RoutedEventArgs e)
    {
        RefreshTelegramStatusBtn.IsEnabled = false;
        try
        {
            await LoadTelegramStatusAsync();
        }
        finally
        {
            RefreshTelegramStatusBtn.IsEnabled = true;
        }
    }

    private async void TelegramNotificationsCheckBox_Click(object sender, RoutedEventArgs e)
    {
        var isEnabled = TelegramNotificationsCheckBox.IsChecked == true;
        TelegramNotificationsCheckBox.IsEnabled = false;

        try
        {
            var (isSuccess, error) = await ApiService.Instance.ToggleTelegramNotificationsAsync(isEnabled);

            if (!isSuccess)
            {
                TelegramNotificationsCheckBox.IsChecked = !isEnabled;
                MessageBox.Show(error, Get("UI_CAPTION_ERROR"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        finally
        {
            TelegramNotificationsCheckBox.IsEnabled = true;
        }
    }

    private async void UnlinkTelegram_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show(
            Get("PROFILE_TG_CONFIRM_UNLINK"),
            Get("UI_CAPTION_WARNING"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        UnlinkTelegramBtn.IsEnabled = false;
        try
        {
            var (isSuccess, error) = await ApiService.Instance.UnlinkTelegramAsync();

            if (isSuccess)
            {
                await LoadTelegramStatusAsync();
            }
            else
            {
                MessageBox.Show(error, Get("UI_CAPTION_ERROR"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        finally
        {
            UnlinkTelegramBtn.IsEnabled = true;
        }
    }

    private async Task LoadSubscriptionOverviewAsync()
    {
        var overview = await ApiService.Instance.GetAsync<MySubscriptionOverviewDto>(ApiEndpoints.Subscriptions.MY_SUBSCRIPTIONS);
        if (overview == null)
        {
            SubscriptionLoadErrorText.Visibility = Visibility.Visible;
            return;
        }

        SubscriptionLoadErrorText.Visibility = Visibility.Collapsed;
        SubscriptionStatusBadge.Text = Get(overview.StatusBadge);

        PaymentsDataGrid.ItemsSource = overview.Payments
            .Select(p => new
            {
                p.CreatedAtUtc,
                PlanDisplay = FormatPlanCodeDisplay(p.PlanCode),
                p.DaysAdded,
                Description = FormatPaymentDescription(p.Description)
            })
            .ToList();

        ApiService.Instance.ActiveModules = overview.ActiveModules;
        if (Application.Current.MainWindow is MainWindow mainWindow)
        {
            mainWindow.UpdateNavigationPermissions();
            _ = mainWindow.LoadSidebarSubscriptionAsync();
        }

        _moduleTabs = overview.Modules.Select(mod =>
        {
            var (prefix, shortTitle, fullTitle) = mod.Module switch
            {
                AppModule.CHEESE_MAKING => (PREFIX_CHEESE, Get("PROFILE_SUB_TAB_CHEESE_SHORT"), Get("PROFILE_SUB_TAB_CHEESE_FULL")),
                AppModule.BREWERY => (PREFIX_BEER, Get("PROFILE_SUB_TAB_BREWERY_SHORT"), Get("PROFILE_SUB_TAB_BREWERY_FULL")),
                AppModule.MEAT_PROCESSING => (PREFIX_MEAT, Get("PROFILE_SUB_TAB_MEAT_SHORT"), Get("PROFILE_SUB_TAB_MEAT_FULL")),
                AppModule.FERMENTATION => (PREFIX_FERMENTATION, Get("PROFILE_SUB_TAB_FERM_SHORT"), Get("PROFILE_SUB_TAB_FERM_FULL")),
                _ => (string.Empty, mod.Module.ToString(), mod.Module.ToString())
            };

            var tier = string.IsNullOrWhiteSpace(mod.TierSuffix) ? TIER_FREE : mod.TierSuffix;

            return new ModuleTabVm
            {
                Module = mod.Module,
                Prefix = prefix,
                ShortTitle = shortTitle,
                FullTitle = fullTitle,
                CurrentTier = tier,
                ExpiresAtUtc = mod.ExpiresAtUtc
            };
        }).ToList();

        ActiveModulesOverviewControl.ItemsSource = _moduleTabs.Select(tab =>
        {
            var tierLabel = GetTierDisplayName(tab.CurrentTier);
            var isPaid = tab.ExpiresAtUtc.HasValue && tab.CurrentTier != TIER_FREE;
            var expiry = isPaid
                ? string.Format(Get("PROFILE_SUB_STATUS_UNTIL_FMT"), tab.ExpiresAtUtc!.Value.ToLocalTime().ToString(DATE_FORMAT_SHORT))
                : Get("PROFILE_SUB_STATUS_PERPETUAL_LOWER");

            return new ModuleOverviewRowVm
            {
                ModuleTitle = tab.ShortTitle,
                StatusText = $"{tierLabel} ({expiry})",
                IsPaid = isPaid
            };
        }).ToList();

        if (_selectedModule == AppModule.NONE)
        {
            var firstPaid = _moduleTabs.FirstOrDefault(m => m.CurrentTier != TIER_FREE);
            _selectedModule = firstPaid?.Module ?? _moduleTabs.FirstOrDefault()?.Module ?? AppModule.CHEESE_MAKING;
        }

        RenderModuleShowcase();
    }

    private static string FormatPlanCodeDisplay(string? planCode)
    {
        if (string.IsNullOrWhiteSpace(planCode)) return EMPTY_VALUE_PLACEHOLDER;

        var parts = planCode.Split('_', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return planCode;

        var moduleName = parts[0].ToUpperInvariant() switch
        {
            PREFIX_CHEESE => Get("PROFILE_SUB_TAB_CHEESE_SHORT"),
            PREFIX_BEER => Get("PROFILE_SUB_TAB_BREWERY_SHORT"),
            PREFIX_MEAT => Get("PROFILE_SUB_TAB_MEAT_SHORT"),
            PREFIX_FERMENTATION => Get("PROFILE_SUB_TAB_FERM_SHORT"),
            _ => parts[0]
        };

        var tierName = GetTierDisplayName(parts[1].ToUpperInvariant());
        return $"{moduleName} — {tierName}";
    }

    private static string FormatPaymentDescription(string? rawDescription)
    {
        if (string.IsNullOrWhiteSpace(rawDescription)) return EMPTY_VALUE_PLACEHOLDER;

        var parts = rawDescription.Split(':', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return rawDescription;

        return parts[0] switch
        {
            PAY_EVENT_EXTENDED when parts.Length >= 2 =>
                string.Format(Get("PROFILE_SUB_PAY_EXTENDED_FMT"), FormatPlanCodeDisplay(parts[1])),

            PAY_EVENT_INVOICE_APPROVED when parts.Length >= 3 =>
                string.Format(Get("PROFILE_SUB_PAY_INVOICE_APPROVED_FMT"), parts[1].ToUpperInvariant(), FormatPlanCodeDisplay(parts[2])),

            PAY_EVENT_ACTIVATED when parts.Length >= 2 =>
                string.Format(Get("PROFILE_SUB_PAY_ACTIVATED_FMT"), FormatPlanCodeDisplay(parts[1])),

            _ => Get(rawDescription)
        };
    }

    private void SelectModuleTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is AppModule module)
        {
            _selectedModule = module;
            RenderModuleShowcase();
        }
    }

    private void RenderModuleShowcase()
    {
        foreach (var tab in _moduleTabs)
        {
            tab.IsSelected = tab.Module == _selectedModule;
        }

        ModuleTabsControl.ItemsSource = null;
        ModuleTabsControl.ItemsSource = _moduleTabs;

        var activeTab = _moduleTabs.FirstOrDefault(t => t.Module == _selectedModule);
        if (activeTab == null) return;

        SelectedModuleTitleText.Text = activeTab.FullTitle;

        var tierLabel = GetTierDisplayName(activeTab.CurrentTier);
        var expiry = activeTab.ExpiresAtUtc.HasValue
            ? string.Format(Get("PROFILE_SUB_STATUS_UNTIL_FMT"), activeTab.ExpiresAtUtc.Value.ToLocalTime().ToString(DATE_FORMAT_SHORT))
            : Get("PROFILE_SUB_STATUS_PERPETUAL_LOWER");

        SelectedModuleStatusText.Text = $"{tierLabel} ({expiry})";

        var cards = new ObservableCollection<TierCardVm>
        {
            new()
            {
                TierCode = TIER_FREE,
                PlanCode = $"{activeTab.Prefix}_{TIER_FREE}",
                TierTitle = Get("PROFILE_SUB_TIER_FREE_NAME"),
                Subtitle = Get("PROFILE_SUB_TIER_FREE_SUB"),
                BatchesText = string.Format(Get("PROFILE_SUB_LIMIT_BATCHES_FMT"), 8),
                WarehousesText = string.Format(Get("PROFILE_SUB_LIMIT_WAREHOUSES_FMT"), 2),
                ChambersText = Get("PROFILE_SUB_LIMIT_CHAMBERS_ONE"),
                UsersText = Get("PROFILE_SUB_LIMIT_USERS_ONE"),
                AuditText = string.Format(Get("PROFILE_SUB_LIMIT_AUDIT_DAYS_FMT"), 7),
                HasPdfExport = false,
                HasExcelExport = false,
                HasAnalytics = false,
                HasMrp = false,
                IsFreeTier = true,
                IsCurrent = activeTab.CurrentTier == TIER_FREE
            },
            new()
            {
                TierCode = TIER_STARTER,
                PlanCode = $"{activeTab.Prefix}_{TIER_STARTER}",
                TierTitle = Get("PROFILE_SUB_TIER_STARTER_NAME"),
                Subtitle = Get("PROFILE_SUB_TIER_STARTER_SUB"),
                BatchesText = string.Format(Get("PROFILE_SUB_LIMIT_BATCHES_FMT"), 20),
                WarehousesText = string.Format(Get("PROFILE_SUB_LIMIT_WAREHOUSES_FMT"), 3),
                ChambersText = string.Format(Get("PROFILE_SUB_LIMIT_CHAMBERS_FMT"), 2),
                UsersText = string.Format(Get("PROFILE_SUB_LIMIT_USERS_FMT"), 2),
                AuditText = string.Format(Get("PROFILE_SUB_LIMIT_AUDIT_DAYS_FMT"), 30),
                HasPdfExport = true,
                HasExcelExport = false,
                HasAnalytics = false,
                HasMrp = false,
                IsFreeTier = false,
                IsCurrent = activeTab.CurrentTier == TIER_STARTER
            },
            new()
            {
                TierCode = TIER_STANDARD,
                PlanCode = $"{activeTab.Prefix}_{TIER_STANDARD}",
                TierTitle = Get("PROFILE_SUB_TIER_STANDARD_NAME"),
                Subtitle = Get("PROFILE_SUB_TIER_STANDARD_SUB"),
                BatchesText = string.Format(Get("PROFILE_SUB_LIMIT_BATCHES_FMT"), 60),
                WarehousesText = string.Format(Get("PROFILE_SUB_LIMIT_WAREHOUSES_FMT"), 5),
                ChambersText = string.Format(Get("PROFILE_SUB_LIMIT_CHAMBERS_FMT"), 5),
                UsersText = string.Format(Get("PROFILE_SUB_LIMIT_USERS_FMT"), 5),
                AuditText = string.Format(Get("PROFILE_SUB_LIMIT_AUDIT_DAYS_FMT"), 180),
                HasPdfExport = true,
                HasExcelExport = true,
                HasAnalytics = true,
                HasMrp = true,
                IsFreeTier = false,
                IsCurrent = activeTab.CurrentTier == TIER_STANDARD
            },
            new()
            {
                TierCode = TIER_PRO,
                PlanCode = $"{activeTab.Prefix}_{TIER_PRO}",
                TierTitle = Get("PROFILE_SUB_TIER_PRO_NAME"),
                Subtitle = Get("PROFILE_SUB_TIER_PRO_SUB"),
                BatchesText = string.Format(Get("PROFILE_SUB_LIMIT_BATCHES_FMT"), 200),
                WarehousesText = string.Format(Get("PROFILE_SUB_LIMIT_WAREHOUSES_FMT"), 10),
                ChambersText = string.Format(Get("PROFILE_SUB_LIMIT_CHAMBERS_FMT"), 12),
                UsersText = string.Format(Get("PROFILE_SUB_LIMIT_USERS_FMT"), 10),
                AuditText = string.Format(Get("PROFILE_SUB_LIMIT_AUDIT_YEARS_FMT"), 10),
                HasPdfExport = true,
                HasExcelExport = true,
                HasAnalytics = true,
                HasMrp = true,
                IsFreeTier = false,
                IsCurrent = activeTab.CurrentTier == TIER_PRO
            }
        };

        TierCardsControl.ItemsSource = cards;
    }

    private static string GetTierDisplayName(string tierCode) => tierCode switch
    {
        TIER_FREE => Get("PROFILE_SUB_TIER_FREE_NAME"),
        TIER_STARTER => Get("PROFILE_SUB_TIER_STARTER_NAME"),
        TIER_STANDARD => Get("PROFILE_SUB_TIER_STANDARD_NAME"),
        TIER_PRO => Get("PROFILE_SUB_TIER_PRO_NAME"),
        _ => Get("PROFILE_SUB_TIER_ACTIVE_DEFAULT")
    };

    private async void TierCardAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string planCode && !string.IsNullOrWhiteSpace(planCode))
        {
            button.IsEnabled = false;

            try
            {
                var payload = new { PlanCode = planCode, Days = DEFAULT_SUBSCRIPTION_DAYS };
                var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Subscriptions.REQUEST_INVOICE, payload);

                if (isSuccess)
                {
                    var userOrgName = ApiService.Instance.CurrentUser?.FullName ?? Get("PROFILE_SUB_DEFAULT_USER_NAME");
                    var requisitesWin = new PaymentRequisitesWindow(planCode, userOrgName)
                    {
                        Owner = Window.GetWindow(this)
                    };
                    requisitesWin.ShowDialog();
                }
                else
                {
                    MessageBox.Show(contentOrError, Get("UI_CAPTION_ERROR"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                button.IsEnabled = true;
            }
        }
    }

    private async Task LoadTeamUsersAsync()
    {
        var users = await ApiService.Instance.GetTenantUsersAsync();
        var currentUserEmail = ApiService.Instance.CurrentUser?.Email;

        var viewModels = users
            .Where(u => u.Role != TenantRole.SUPER_ADMIN)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                RoleDisplay = GetRoleDisplayName(u.Role),
                StatusDisplay = u.IsActive ? Get("PROFILE_TEAM_STATUS_ACTIVE") : Get("PROFILE_TEAM_STATUS_BLOCKED"),
                ActionButtonText = u.IsActive ? Get("PROFILE_TEAM_BTN_DEACTIVATE") : Get("PROFILE_TEAM_BTN_ACTIVATE"),
                CanToggle = u.Role != TenantRole.OWNER && u.Email != currentUserEmail
            }).ToList();

        TeamUsersDataGrid.ItemsSource = viewModels;
    }

    private async void ToggleUserStatus_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Guid userId)
        {
            var (isSuccess, contentOrError) = await ApiService.Instance.ToggleUserStatusAsync(userId);
            if (isSuccess)
            {
                await LoadTeamUsersAsync();
            }
            else
            {
                MessageBox.Show(contentOrError, Get("PROFILE_TEAM_ERR_STATUS_CHANGE"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void CreateTeamUser_Click(object sender, RoutedEventArgs e)
    {
        var fullName = NewUserFullNameTextBox.Text.Trim();
        var email = NewUserEmailTextBox.Text.Trim();
        var password = NewUserPasswordBox.Password;

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show(Get("PROFILE_TEAM_ERR_FILL_ALL_FIELDS"), Get("UI_CAPTION_WARNING"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var selectedRole = (TenantRole)(NewUserRoleComboBox.SelectedValue ?? TenantRole.TECHNOLOGIST);
        var requestPayload = new CreateTenantUserRequest(email, password, fullName, selectedRole);

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Accounts.USERS, requestPayload);

        if (isSuccess)
        {
            var msgFormat = Get("PROFILE_TEAM_MSG_EMPLOYEE_CREATED_FMT");
            MessageBox.Show(string.Format(msgFormat, fullName), Get("UI_CAPTION_SUCCESS"), MessageBoxButton.OK, MessageBoxImage.Information);
            NewUserFullNameTextBox.Clear();
            NewUserEmailTextBox.Clear();
            NewUserPasswordBox.Clear();
            await LoadTeamUsersAsync();
        }
        else
        {
            MessageBox.Show(contentOrError, Get("PROFILE_TEAM_ERR_CREATE_USER"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void DeleteAccount_Click(object sender, RoutedEventArgs e)
    {
        var user = ApiService.Instance.CurrentUser;
        if (user == null || PermissionService.Instance.IsSuperAdmin || user.Role == TenantRole.SUPER_ADMIN) return;

        var dialog = new ConfirmDeleteAccountWindow(user.Email)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() != true) return;

        var actionSegment = dialog.ActionType == AccountDeleteAction.Deactivate
            ? SEGMENT_DEACTIVATE
            : SEGMENT_CONFIRM;

        var targetEndpoint = $"{ApiEndpoints.Accounts.DELETE_ACCOUNT}/{actionSegment}";

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(targetEndpoint, new
        {
            ConfirmationEmail = dialog.EnteredEmail
        });

        if (isSuccess)
        {
            string message = dialog.ActionType == AccountDeleteAction.Deactivate
                ? Get("PROFILE_DANGER_MSG_DEACTIVATED_INFO")
                : Get("PROFILE_DANGER_MSG_DELETED_INFO");

            MessageBox.Show(message, Get("UI_CAPTION_NOTIFICATION"), MessageBoxButton.OK, MessageBoxImage.Information);

            ApiService.Instance.ClearAuthToken();

            if (Application.Current.MainWindow is MainWindow mainWindow)
            {
                mainWindow.NavigateToAuth();
            }
        }
        else
        {
            MessageBox.Show(contentOrError.Trim('"'), Get("UI_CAPTION_ERROR"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string GetRoleDisplayName(TenantRole role) => role switch
    {
        TenantRole.SUPER_ADMIN => Get("ROLE_SUPER_ADMIN"),
        TenantRole.OWNER => Get("ROLE_OWNER"),
        TenantRole.ACCOUNTANT => Get("ROLE_ACCOUNTANT"),
        TenantRole.TECHNOLOGIST => Get("ROLE_TECHNOLOGIST"),
        TenantRole.OPERATOR => Get("ROLE_OPERATOR"),
        TenantRole.STOREKEEPER => Get("ROLE_STOREKEEPER"),
        TenantRole.SALES_MANAGER => Get("ROLE_SALES_MANAGER"),
        TenantRole.AUDITOR => Get("ROLE_AUDITOR"),
        _ => Get("ROLE_EMPLOYEE")
    };
}