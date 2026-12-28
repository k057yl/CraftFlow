using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Common;
using CraftFlow.SharedKernel.Dtos.Inventory;
using CraftFlow.SharedKernel.Dtos.Sanitation;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.SharedKernel.Enums.Sanitation;
using CraftFlow.Wpf.Models;
using CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls;

public partial class StorageControl : UserControl
{
    private const string RES_SUCCESS_BRUSH = "SuccessBrush";
    private const string RES_DANGER_BRUSH = "DangerBrush";

    private const string RES_BADGE_SUCCESS_FG = "BadgeSuccessForegroundBrush";
    private const string RES_BADGE_SUCCESS_BG = "BadgeSuccessBackgroundBrush";
    private const string RES_BADGE_SUCCESS_BORDER = "BadgeSuccessBorderBrush";

    private const string RES_BADGE_INFO_FG = "BadgeInfoForegroundBrush";
    private const string RES_BADGE_INFO_BG = "BadgeInfoBackgroundBrush";
    private const string RES_BADGE_INFO_BORDER = "BadgeInfoBorderBrush";

    private const string RES_BADGE_WARNING_FG = "BadgeWarningForegroundBrush";
    private const string RES_BADGE_WARNING_BG = "BadgeWarningBackgroundBrush";
    private const string RES_BADGE_WARNING_BORDER = "BadgeWarningBorderBrush";

    private const string RES_BADGE_DANGER_FG = "BadgeDangerForegroundBrush";
    private const string RES_BADGE_DANGER_BG = "BadgeDangerBackgroundBrush";
    private const string RES_BADGE_DANGER_BORDER = "BadgeDangerBorderBrush";

    private const string RES_BADGE_OCCUPIED_FG = "BadgeOccupiedForegroundBrush";
    private const string RES_BADGE_OCCUPIED_BG = "BadgeOccupiedBackgroundBrush";
    private const string RES_BADGE_OCCUPIED_BORDER = "BadgeOccupiedBorderBrush";

    private const string RES_BADGE_NEUTRAL_FG = "BadgeNeutralForegroundBrush";
    private const string RES_BADGE_NEUTRAL_BG = "BadgeNeutralBackgroundBrush";
    private const string RES_BADGE_NEUTRAL_BORDER = "BadgeNeutralBorderBrush";

    private const string KEY_TYPE_VAT_TANK = "SETTINGS_STORAGE_LOCATION_TYPE_VAT_TANK";
    private const string KEY_TYPE_RACK_SHELF = "SETTINGS_STORAGE_LOCATION_TYPE_RACK_SHELF";
    private const string KEY_TYPE_BARREL = "SETTINGS_STORAGE_LOCATION_TYPE_BARREL";
    private const string KEY_TYPE_CONTAINER = "SETTINGS_STORAGE_LOCATION_TYPE_CONTAINER";
    private const string KEY_TYPE_BREWING_VESSEL = "SETTINGS_STORAGE_LOCATION_TYPE_BREWING_VESSEL";
    private const string KEY_TYPE_COLD_ROOM = "SETTINGS_STORAGE_LOCATION_TYPE_COLD_ROOM";
    private const string KEY_TYPE_CRATE_BOX = "SETTINGS_STORAGE_LOCATION_TYPE_CRATE_BOX";
    private const string KEY_TYPE_KEG_DRUM = "SETTINGS_STORAGE_LOCATION_TYPE_KEG_DRUM";
    private const string KEY_TYPE_OTHER = "SETTINGS_STORAGE_LOCATION_TYPE_OTHER";

    private const string KEY_FILTER_FACILITY_ALL = "SETTINGS_STORAGE_FILTER_FACILITY_ALL";
    private const string KEY_FILTER_TYPE_ALL = "SETTINGS_STORAGE_FILTER_TYPE_ALL";
    private const string KEY_MENU_COPY = "SETTINGS_STORAGE_MENU_COPY";

    private const string PREFIX_WAREHOUSE = "🏠 ";
    private const string PREFIX_CHAMBER = "❄ ";

    private const string STATUS_CODE_OK = "OK";
    private const string STATUS_CODE_IN_PROGRESS = "IN_PROGRESS";
    private const string STATUS_CODE_WARNING = "WARNING";
    private const string STATUS_CODE_OCCUPIED = "OCCUPIED";
    private const string STATUS_CODE_OVERDUE = "OVERDUE";

    private const string DATE_FORMAT = "dd.MM.yyyy";
    private const string DATETIME_FORMAT = "dd.MM.yyyy HH:mm";
    private const string EMPTY_PLACEHOLDER = "—";
    private const int WASH_WARNING_DAYS = 2;

    public event Action<string, Brush>? StatusUpdated;
    public event Action<bool>? GuideBannerVisibilityChanged;

    private List<StorageLocationViewItem> _allStorageLocations = [];
    private bool _isResettingFilters;

    public bool IsGuideManuallyToggled { get; set; }

    public ObservableCollection<FacilityListItem> Warehouses { get; } = [];
    public ObservableCollection<FacilityListItem> Chambers { get; } = [];
    public ObservableCollection<StorageLocationViewItem> StorageLocations { get; } = [];

    public StorageControl()
    {
        InitializeComponent();

        WarehousesDataGrid.ItemsSource = Warehouses;
        ChambersDataGrid.ItemsSource = Chambers;
        StorageLocationsDataGrid.ItemsSource = StorageLocations;

        Loaded += async (s, e) => await LoadDataAsync();
    }

    private static Brush GetThemeBrush(string key, Brush fallback)
    {
        return Application.Current.TryFindResource(key) as Brush ?? fallback;
    }

    private static (Brush Foreground, Brush Background, Brush Border) GetBadgePalette(
        string fgKey,
        string bgKey,
        string borderKey)
    {
        return (
            GetThemeBrush(fgKey, Brushes.Gray),
            GetThemeBrush(bgKey, Brushes.Transparent),
            GetThemeBrush(borderKey, Brushes.Gray)
        );
    }

    private static string FormatVolumeInfo(StorageLocationDto l)
    {
        var uom = !string.IsNullOrWhiteSpace(l.UnitOfMeasure)
            ? l.UnitOfMeasure
            : Get("UOM_L");

        if (l.IsOccupied && l.CurrentVolume <= 0)
        {
            return l.Capacity.HasValue && l.Capacity.Value > 0
                ? string.Format(Get("SETTINGS_STORAGE_VOLUME_OCCUPIED_CAP_FMT"), l.Capacity.Value, uom)
                : Get("SETTINGS_STORAGE_VOLUME_OCCUPIED");
        }

        return l.Capacity.HasValue && l.Capacity.Value > 0
            ? string.Format(Get("SETTINGS_STORAGE_VOLUME_WITH_CAP_FMT"), l.CurrentVolume, l.Capacity.Value, uom, l.FreeCapacity)
            : string.Format(Get("SETTINGS_STORAGE_VOLUME_UNLIMITED_FMT"), l.CurrentVolume, uom);
    }

    private static string GetLocationTypeDisplay(StorageLocationType type) => type switch
    {
        StorageLocationType.VAT_TANK => Get(KEY_TYPE_VAT_TANK),
        StorageLocationType.RACK_SHELF => Get(KEY_TYPE_RACK_SHELF),
        StorageLocationType.BARREL => Get(KEY_TYPE_BARREL),
        StorageLocationType.CONTAINER => Get(KEY_TYPE_CONTAINER),
        StorageLocationType.BREWING_VESSEL => Get(KEY_TYPE_BREWING_VESSEL),
        StorageLocationType.COLD_ROOM => Get(KEY_TYPE_COLD_ROOM),
        StorageLocationType.CRATE_BOX => Get(KEY_TYPE_CRATE_BOX),
        StorageLocationType.KEG_DRUM => Get(KEY_TYPE_KEG_DRUM),
        StorageLocationType.OTHER => Get(KEY_TYPE_OTHER),
        _ => type.ToString()
    };

    private static FacilityListItem BuildFacilityItem(
        Guid id,
        string name,
        FacilitySanitationStatusDto? status,
        DateTime now)
    {
        if (status == null || !status.HasRule)
        {
            var palette = GetBadgePalette(RES_BADGE_NEUTRAL_FG, RES_BADGE_NEUTRAL_BG, RES_BADGE_NEUTRAL_BORDER);
            return new FacilityListItem
            {
                Id = id,
                Name = name,
                HasRule = false,
                SanitationBadgeText = Get("SETTINGS_SANITATION_BADGE_NO_RULE"),
                SanitationTooltip = Get("SETTINGS_SANITATION_TOOLTIP_NO_RULE"),
                BadgeForeground = palette.Foreground,
                BadgeBackground = palette.Background,
                BadgeBorderBrush = palette.Border,
                BadgeVisibility = Visibility.Visible
            };
        }

        if (status.IsUnderSanitation)
        {
            var palette = GetBadgePalette(RES_BADGE_INFO_FG, RES_BADGE_INFO_BG, RES_BADGE_INFO_BORDER);
            return new FacilityListItem
            {
                Id = id,
                Name = name,
                HasRule = true,
                IsUnderSanitation = true,
                SanitationBadgeText = Get("SETTINGS_STORAGE_STATUS_UNDER_SANITATION"),
                SanitationTooltip = Get("SETTINGS_STORAGE_MENU_SANITATION_APPROVE"),
                BadgeForeground = palette.Foreground,
                BadgeBackground = palette.Background,
                BadgeBorderBrush = palette.Border,
                BadgeVisibility = Visibility.Visible
            };
        }

        if (status.NextWashDueDate.HasValue)
        {
            if (status.NextWashDueDate.Value < now)
            {
                var palette = GetBadgePalette(RES_BADGE_DANGER_FG, RES_BADGE_DANGER_BG, RES_BADGE_DANGER_BORDER);
                return new FacilityListItem
                {
                    Id = id,
                    Name = name,
                    HasRule = true,
                    SanitationBadgeText = Get("SETTINGS_STORAGE_STATUS_OVERDUE"),
                    SanitationTooltip = $"{Get("SETTINGS_STORAGE_COL_NEXT_WASH")}: {status.NextWashDueDate.Value.ToString(DATE_FORMAT)}",
                    BadgeForeground = palette.Foreground,
                    BadgeBackground = palette.Background,
                    BadgeBorderBrush = palette.Border,
                    BadgeVisibility = Visibility.Visible
                };
            }

            if ((status.NextWashDueDate.Value - now).TotalDays <= WASH_WARNING_DAYS)
            {
                var palette = GetBadgePalette(RES_BADGE_WARNING_FG, RES_BADGE_WARNING_BG, RES_BADGE_WARNING_BORDER);
                return new FacilityListItem
                {
                    Id = id,
                    Name = name,
                    HasRule = true,
                    SanitationBadgeText = Get("SETTINGS_STORAGE_STATUS_WARNING"),
                    SanitationTooltip = $"{Get("SETTINGS_STORAGE_COL_NEXT_WASH")}: {status.NextWashDueDate.Value.ToString(DATE_FORMAT)}",
                    BadgeForeground = palette.Foreground,
                    BadgeBackground = palette.Background,
                    BadgeBorderBrush = palette.Border,
                    BadgeVisibility = Visibility.Visible
                };
            }
        }

        return new FacilityListItem
        {
            Id = id,
            Name = name,
            HasRule = true,
            BadgeVisibility = Visibility.Collapsed
        };
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var now = DateTime.UtcNow;

            var facilityStatuses = await ApiService.Instance.GetAsync<List<FacilitySanitationStatusDto>>("api/sanitation/facilities-status") ?? [];

            var warehouses = await ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.Inventory.WAREHOUSES);
            Warehouses.Clear();
            warehouses?.ForEach(w =>
            {
                var st = facilityStatuses.FirstOrDefault(s => s.TargetType == SanitationTargetType.WAREHOUSE && s.TargetId == w.Id);
                Warehouses.Add(BuildFacilityItem(w.Id, w.Name, st, now));
            });

            var chambers = await ApiService.Instance.GetAsync<List<LookupDto>>(ApiEndpoints.CheeseMaking.AGING_CHAMBERS);
            Chambers.Clear();
            chambers?.ForEach(c =>
            {
                var st = facilityStatuses.FirstOrDefault(s => s.TargetType == SanitationTargetType.AGING_CHAMBER && s.TargetId == c.Id);
                Chambers.Add(BuildFacilityItem(c.Id, c.Name, st, now));
            });

            var locations = await ApiService.Instance.GetAsync<List<StorageLocationDto>>($"{ApiEndpoints.Inventory.WAREHOUSES}/locations");
            _allStorageLocations.Clear();

            locations?.ForEach(l =>
            {
                string parentName = !string.IsNullOrWhiteSpace(l.WarehouseName)
                    ? $"{PREFIX_WAREHOUSE}{l.WarehouseName}"
                    : (!string.IsNullOrWhiteSpace(l.ChamberName) ? $"{PREFIX_CHAMBER}{l.ChamberName}" : EMPTY_PLACEHOLDER);

                string statusText = Get("SETTINGS_STORAGE_STATUS_OK");
                var palette = GetBadgePalette(RES_BADGE_SUCCESS_FG, RES_BADGE_SUCCESS_BG, RES_BADGE_SUCCESS_BORDER);
                string code = STATUS_CODE_OK;

                if (l.Status == StorageLocationStatus.UNDER_SANITATION)
                {
                    statusText = Get("SETTINGS_STORAGE_STATUS_UNDER_SANITATION");
                    palette = GetBadgePalette(RES_BADGE_INFO_FG, RES_BADGE_INFO_BG, RES_BADGE_INFO_BORDER);
                    code = STATUS_CODE_IN_PROGRESS;
                }
                else if (l.Status == StorageLocationStatus.SANITATION_REQUIRED)
                {
                    statusText = Get("SETTINGS_STORAGE_STATUS_SANITATION_REQUIRED");
                    palette = GetBadgePalette(RES_BADGE_WARNING_FG, RES_BADGE_WARNING_BG, RES_BADGE_WARNING_BORDER);
                    code = STATUS_CODE_WARNING;
                }
                else if (l.IsOccupied)
                {
                    statusText = Get("SETTINGS_STORAGE_STATUS_OCCUPIED");
                    palette = GetBadgePalette(RES_BADGE_OCCUPIED_FG, RES_BADGE_OCCUPIED_BG, RES_BADGE_OCCUPIED_BORDER);
                    code = STATUS_CODE_OCCUPIED;
                }
                else if (l.NextWashDueDate.HasValue)
                {
                    if (l.NextWashDueDate.Value < now)
                    {
                        statusText = Get("SETTINGS_STORAGE_STATUS_OVERDUE");
                        palette = GetBadgePalette(RES_BADGE_DANGER_FG, RES_BADGE_DANGER_BG, RES_BADGE_DANGER_BORDER);
                        code = STATUS_CODE_OVERDUE;
                    }
                    else if ((l.NextWashDueDate.Value - now).TotalDays <= WASH_WARNING_DAYS)
                    {
                        statusText = Get("SETTINGS_STORAGE_STATUS_WARNING");
                        palette = GetBadgePalette(RES_BADGE_WARNING_FG, RES_BADGE_WARNING_BG, RES_BADGE_WARNING_BORDER);
                        code = STATUS_CODE_WARNING;
                    }
                }

                _allStorageLocations.Add(new StorageLocationViewItem
                {
                    Id = l.Id,
                    WarehouseId = l.WarehouseId,
                    ChamberId = l.ChamberId,
                    Name = l.Name,
                    LocationType = l.LocationType,
                    LocationStatus = l.Status,
                    IsOccupied = l.IsOccupied,
                    LocationTypeDisplay = GetLocationTypeDisplay(l.LocationType),
                    Capacity = l.Capacity,
                    UnitOfMeasure = l.UnitOfMeasure,
                    CurrentVolume = l.CurrentVolume,
                    VolumeInfo = FormatVolumeInfo(l),
                    ParentName = parentName,
                    LastWashedText = l.LastWashedAt?.ToString(DATETIME_FORMAT) ?? EMPTY_PLACEHOLDER,
                    NextWashText = l.NextWashDueDate?.ToString(DATE_FORMAT) ?? EMPTY_PLACEHOLDER,
                    SanitationStatusCode = code,
                    SanitationStatusText = statusText,
                    StatusForeground = palette.Foreground,
                    StatusBackground = palette.Background,
                    StatusBorderBrush = palette.Border
                });
            });

            if (!IsGuideManuallyToggled)
            {
                GuideBannerVisibilityChanged?.Invoke(_allStorageLocations.Count == 0);
            }

            EmptyEquipmentOverlay.Visibility = _allStorageLocations.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;

            PopulateFilterDropdowns();
            UpdateSanitationCounters();

            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
        }
        catch (Exception ex)
        {
            SetStatusFormatted("SETTINGS_ERR_DATA_LOAD_FMT", GetThemeBrush(RES_DANGER_BRUSH, Brushes.Red), ex.Message);
        }
    }

    #region Модальные окна создания

    private async void OpenCreateWarehouseModal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateWarehouseWindow
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            SetStatus("SETTINGS_STORAGE_MSG_WAREHOUSE_CREATED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
            await LoadDataAsync();
        }
    }

    private async void OpenCreateChamberModal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateAgingChamberWindow
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            SetStatus("SETTINGS_STORAGE_MSG_CHAMBER_CREATED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
            await LoadDataAsync();
        }
    }

    private async void OpenCreateStorageLocationModal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateStorageLocationWindow
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
        }
    }

    private async void OpenCopyStorageLocationModal(StorageLocationViewItem item)
    {
        var dialog = new CreateStorageLocationWindow(copyFrom: item)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadDataAsync();
            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
        }
    }

    #endregion

    #region Клики по пилюлям и меню

    private void WarehouseBadge_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is FacilityListItem item)
        {
            if (item.HasRule)
                OpenFacilitySanitationExecution(item, SanitationTargetType.WAREHOUSE);
            else
                OpenFacilitySanitationRule(item, SanitationTargetType.WAREHOUSE);
        }
    }

    private void ChamberBadge_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is FacilityListItem item)
        {
            if (item.HasRule)
                OpenFacilitySanitationExecution(item, SanitationTargetType.AGING_CHAMBER);
            else
                OpenFacilitySanitationRule(item, SanitationTargetType.AGING_CHAMBER);
        }
    }

    private void OpenWarehouseMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is FacilityListItem item)
        {
            var menu = new ContextMenu();

            var planItem = new MenuItem { Header = Get("SETTINGS_STORAGE_MENU_FACILITY_SANITATION_PLAN") };
            planItem.Click += (s, args) => OpenFacilitySanitationRule(item, SanitationTargetType.WAREHOUSE);

            var executeItem = new MenuItem
            {
                Header = item.IsUnderSanitation
                    ? Get("SETTINGS_STORAGE_MENU_SANITATION_APPROVE")
                    : Get("SETTINGS_STORAGE_MENU_FACILITY_SANITATION_EXECUTE")
            };
            executeItem.Click += (s, args) => OpenFacilitySanitationExecution(item, SanitationTargetType.WAREHOUSE);

            var detailsItem = new MenuItem { Header = Get("SETTINGS_STORAGE_MENU_SANITATION_DETAILS") };
            detailsItem.Click += (s, args) => OpenWarehouseDetails(item);

            var deleteItem = new MenuItem { Header = Get("SETTINGS_STORAGE_MENU_DELETE") };
            deleteItem.Click += async (s, args) => await DeleteWarehouseAsync(item.Id);

            menu.Items.Add(planItem);
            menu.Items.Add(executeItem);
            menu.Items.Add(detailsItem);
            menu.Items.Add(new Separator());
            menu.Items.Add(deleteItem);

            menu.PlacementTarget = btn;
            menu.IsOpen = true;
        }
    }

    private void OpenChamberMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is FacilityListItem item)
        {
            var menu = new ContextMenu();

            var planItem = new MenuItem { Header = Get("SETTINGS_STORAGE_MENU_FACILITY_SANITATION_PLAN") };
            planItem.Click += (s, args) => OpenFacilitySanitationRule(item, SanitationTargetType.AGING_CHAMBER);

            var executeItem = new MenuItem
            {
                Header = item.IsUnderSanitation
                    ? Get("SETTINGS_STORAGE_MENU_SANITATION_APPROVE")
                    : Get("SETTINGS_STORAGE_MENU_FACILITY_SANITATION_EXECUTE")
            };
            executeItem.Click += (s, args) => OpenFacilitySanitationExecution(item, SanitationTargetType.AGING_CHAMBER);

            var detailsItem = new MenuItem { Header = Get("SETTINGS_STORAGE_MENU_SANITATION_DETAILS") };
            detailsItem.Click += (s, args) => OpenChamberDetails(item);

            var deleteItem = new MenuItem { Header = Get("SETTINGS_STORAGE_MENU_DELETE") };
            deleteItem.Click += async (s, args) => await DeleteChamberAsync(item.Id);

            menu.Items.Add(planItem);
            menu.Items.Add(executeItem);
            menu.Items.Add(detailsItem);
            menu.Items.Add(new Separator());
            menu.Items.Add(deleteItem);

            menu.PlacementTarget = btn;
            menu.IsOpen = true;
        }
    }

    private void OpenLocationMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is StorageLocationViewItem item)
        {
            var menu = new ContextMenu();
            bool isBlockedByOccupancy = item.IsOccupied && item.LocationType != StorageLocationType.RACK_SHELF;

            var planItem = new MenuItem
            {
                Header = Get("SETTINGS_STORAGE_MENU_SANITATION_PLAN"),
                IsEnabled = !isBlockedByOccupancy
            };
            planItem.Click += (s, args) => OpenLocationSanitation(item);

            var executeItem = new MenuItem
            {
                Header = item.LocationStatus == StorageLocationStatus.UNDER_SANITATION
                    ? Get("SETTINGS_STORAGE_MENU_SANITATION_APPROVE")
                    : Get("SETTINGS_STORAGE_MENU_SANITATION_EXECUTE"),
                IsEnabled = !isBlockedByOccupancy
            };
            executeItem.Click += (s, args) => OpenLocationExecution(item);

            var historyItem = new MenuItem { Header = Get("SETTINGS_STORAGE_MENU_SANITATION_HISTORY") };
            historyItem.Click += (s, args) => OpenLocationHistory(item);

            var copyItem = new MenuItem { Header = Get(KEY_MENU_COPY) };
            copyItem.Click += (s, args) => OpenCopyStorageLocationModal(item);

            var writeOffItem = new MenuItem { Header = Get("SETTINGS_STORAGE_MENU_WRITE_OFF") };
            writeOffItem.Click += (s, args) => OpenLocationWriteOff(item);

            var deleteItem = new MenuItem
            {
                Header = Get("SETTINGS_STORAGE_MENU_DELETE"),
                IsEnabled = !item.IsOccupied
            };
            deleteItem.Click += async (s, args) => await DeleteStorageLocationAsync(item.Id);

            menu.Items.Add(planItem);
            menu.Items.Add(executeItem);
            menu.Items.Add(historyItem);
            menu.Items.Add(new Separator());
            menu.Items.Add(copyItem);

            if (item.CurrentVolume > 0)
            {
                menu.Items.Add(writeOffItem);
            }

            menu.Items.Add(new Separator());
            menu.Items.Add(deleteItem);

            menu.PlacementTarget = btn;
            menu.IsOpen = true;
        }
    }

    private async void OpenLocationExecution(StorageLocationViewItem item)
    {
        var details = await ApiService.Instance.GetAsync<SanitationDetailsDto>($"api/sanitation/details/{SanitationTargetType.STORAGE_LOCATION}/{item.Id}");

        var executionWindow = new EquipmentSanitationExecutionWindow(
            item.Id,
            item.Name,
            details?.ActiveTaskId,
            details?.RequiredChemicals ?? Get("UI_SANITATION_DEFAULT_CHEMICAL")
        )
        {
            Owner = Window.GetWindow(this)
        };

        if (executionWindow.ShowDialog() == true)
        {
            await LoadDataAsync();
        }
    }

    private async void OpenLocationHistory(StorageLocationViewItem item)
    {
        var historyWindow = new SanitationHistoryWindow(item.Id, item.Name, SanitationTargetType.STORAGE_LOCATION)
        {
            Owner = Window.GetWindow(this)
        };
        historyWindow.ShowDialog();
        await LoadDataAsync();
    }

    private async void OpenLocationWriteOff(StorageLocationViewItem item)
    {
        var dialog = new WriteOffDialog(
            batchNumber: item.Name,
            chamberName: item.ParentName,
            currentQuantity: item.CurrentVolume,
            items: null
        )
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            var payload = new
            {
                StorageLocationId = item.Id,
                QuantityToWriteOff = dialog.QuantityToWriteOff,
                Reason = dialog.Reason
            };

            var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(ApiEndpoints.Inventory.WAREHOUSES_LOCATIONS_WRITE_OFF, payload);

            if (isSuccess)
            {
                AlertWindow.ShowSuccess(Window.GetWindow(this), Get("UI_MSG_WRITE_OFF_SUCCESS"));
                await LoadDataAsync();
            }
            else
            {
                AlertWindow.ShowError(Window.GetWindow(this), error);
            }
        }
    }

    #endregion

    #region Логика диалогов

    private async void OpenFacilitySanitationRule(FacilityListItem item, SanitationTargetType targetType)
    {
        var dialog = new FacilitySanitationRuleWindow(item.Id, item.Name, targetType)
        {
            Owner = Window.GetWindow(this)
        };
        if (dialog.ShowDialog() == true) await LoadDataAsync();
    }

    private async void OpenFacilitySanitationExecution(FacilityListItem item, SanitationTargetType targetType)
    {
        var details = await ApiService.Instance.GetAsync<SanitationDetailsDto>($"api/sanitation/details/{targetType}/{item.Id}");

        var executionWindow = new FacilitySanitationExecutionWindow(
            item.Id,
            item.Name,
            targetType,
            details?.ActiveTaskId,
            details?.RequiredChemicals ?? string.Empty,
            details?.FacilityZones ?? FacilitySanitationZone.ALL
        )
        {
            Owner = Window.GetWindow(this)
        };

        if (executionWindow.ShowDialog() == true)
        {
            await LoadDataAsync();
        }
    }

    private async void OpenWarehouseDetails(FacilityListItem item)
    {
        var historyWindow = new SanitationHistoryWindow(item.Id, item.Name, SanitationTargetType.WAREHOUSE)
        {
            Owner = Window.GetWindow(this)
        };
        historyWindow.ShowDialog();
        await LoadDataAsync();
    }

    private async void OpenChamberDetails(FacilityListItem item)
    {
        var historyWindow = new SanitationHistoryWindow(item.Id, item.Name, SanitationTargetType.AGING_CHAMBER)
        {
            Owner = Window.GetWindow(this)
        };
        historyWindow.ShowDialog();
        await LoadDataAsync();
    }

    private async void OpenLocationSanitation(StorageLocationViewItem item)
    {
        var dialog = new EquipmentSanitationRuleWindow(item.Id, item.Name)
        {
            Owner = Window.GetWindow(this)
        };
        if (dialog.ShowDialog() == true) await LoadDataAsync();
    }

    #endregion

    #region Удаление

    private async Task DeleteWarehouseAsync(Guid id)
    {
        var owner = Window.GetWindow(this);
        if (!ConfirmWindow.Show(owner, "SETTINGS_STORAGE_CONFIRM_DELETE_WAREHOUSE")) return;

        var (isSuccess, error) = await ApiService.Instance.DeleteAndReadAsync($"{ApiEndpoints.Inventory.WAREHOUSES}/{id}");
        if (isSuccess)
        {
            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
            await LoadDataAsync();
        }
        else
        {
            AlertWindow.ShowError(owner, error);
        }
    }

    private async Task DeleteChamberAsync(Guid id)
    {
        var owner = Window.GetWindow(this);
        if (!ConfirmWindow.Show(owner, "SETTINGS_STORAGE_CONFIRM_DELETE_CHAMBER")) return;

        var (isSuccess, error) = await ApiService.Instance.DeleteAndReadAsync($"{ApiEndpoints.CheeseMaking.AGING_CHAMBERS}/{id}");
        if (isSuccess)
        {
            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
            await LoadDataAsync();
        }
        else
        {
            AlertWindow.ShowError(owner, error);
        }
    }

    private async Task DeleteStorageLocationAsync(Guid id)
    {
        var owner = Window.GetWindow(this);
        if (!ConfirmWindow.Show(owner, "SETTINGS_STORAGE_CONFIRM_DELETE_LOCATION")) return;

        var (isSuccess, error) = await ApiService.Instance.DeleteAndReadAsync($"{ApiEndpoints.Inventory.WAREHOUSES}/locations/{id}");
        if (isSuccess)
        {
            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", GetThemeBrush(RES_SUCCESS_BRUSH, Brushes.Green));
            await LoadDataAsync();
        }
        else
        {
            AlertWindow.ShowError(owner, error);
        }
    }

    #endregion

    private sealed record FacilityFilterOption(Guid? Id, bool? IsChamber, string DisplayName);
    private sealed record LocationTypeFilterOption(StorageLocationType? Type, string DisplayName);

    private void PopulateFilterDropdowns()
    {
        var previousFacility = FacilityFilterComboBox?.SelectedItem as FacilityFilterOption;
        var previousType = TypeFilterComboBox?.SelectedItem as LocationTypeFilterOption;

        var facilityOptions = new List<FacilityFilterOption>
        {
            new(null, null, Get(KEY_FILTER_FACILITY_ALL))
        };

        foreach (var w in Warehouses)
        {
            facilityOptions.Add(new(w.Id, false, $"{PREFIX_WAREHOUSE}{w.Name}"));
        }

        foreach (var c in Chambers)
        {
            facilityOptions.Add(new(c.Id, true, $"{PREFIX_CHAMBER}{c.Name}"));
        }

        var typeOptions = new List<LocationTypeFilterOption>
        {
            new(null, Get(KEY_FILTER_TYPE_ALL))
        };

        foreach (var type in Enum.GetValues<StorageLocationType>())
        {
            typeOptions.Add(new(type, GetLocationTypeDisplay(type)));
        }

        _isResettingFilters = true;
        try
        {
            FacilityFilterComboBox.ItemsSource = facilityOptions;
            FacilityFilterComboBox.SelectedItem = previousFacility != null
                ? facilityOptions.FirstOrDefault(x => x.Id == previousFacility.Id && x.IsChamber == previousFacility.IsChamber) ?? facilityOptions[0]
                : facilityOptions[0];

            TypeFilterComboBox.ItemsSource = typeOptions;
            TypeFilterComboBox.SelectedItem = previousType != null
                ? typeOptions.FirstOrDefault(x => x.Type == previousType.Type) ?? typeOptions[0]
                : typeOptions[0];
        }
        finally
        {
            _isResettingFilters = false;
        }

        ApplyFilters();
    }

    private void ApplyFilters()
    {
        if (_isResettingFilters)
            return;

        var searchText = SearchFilterTextBox?.Text?.Trim().ToLower() ?? string.Empty;
        var selectedFacility = FacilityFilterComboBox?.SelectedItem as FacilityFilterOption;
        var selectedType = TypeFilterComboBox?.SelectedItem as LocationTypeFilterOption;
        var selectedStatusIndex = StatusFilterComboBox?.SelectedIndex ?? 0;

        var filtered = _allStorageLocations.Where(item =>
        {
            var matchesSearch = string.IsNullOrEmpty(searchText) ||
                                item.Name.ToLower().Contains(searchText) ||
                                item.LocationTypeDisplay.ToLower().Contains(searchText) ||
                                item.ParentName.ToLower().Contains(searchText);

            var matchesFacility = selectedFacility?.Id == null ||
                                  (selectedFacility.IsChamber == true
                                      ? item.ChamberId == selectedFacility.Id
                                      : item.WarehouseId == selectedFacility.Id);

            var matchesType = selectedType?.Type == null ||
                              item.LocationType == selectedType.Type.Value;

            var matchesStatus = selectedStatusIndex switch
            {
                1 => item.SanitationStatusCode == STATUS_CODE_OK,
                2 => item.SanitationStatusCode == STATUS_CODE_OCCUPIED,
                3 => item.SanitationStatusCode == STATUS_CODE_IN_PROGRESS,
                4 => item.SanitationStatusCode == STATUS_CODE_WARNING,
                5 => item.SanitationStatusCode == STATUS_CODE_OVERDUE,
                _ => true
            };

            return matchesSearch && matchesFacility && matchesType && matchesStatus;
        }).ToList();

        StorageLocations.Clear();
        filtered.ForEach(StorageLocations.Add);

        if (ResetFiltersButton != null)
        {
            bool hasActiveFilters = !string.IsNullOrEmpty(searchText)
                                    || selectedFacility?.Id != null
                                    || selectedType?.Type != null
                                    || selectedStatusIndex > 0;

            ResetFiltersButton.Visibility = hasActiveFilters ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdateSanitationCounters()
    {
        TotalEquipmentCountTextBlock.Text = _allStorageLocations.Count.ToString();
        WarningCountTextBlock.Text = _allStorageLocations.Count(x => x.SanitationStatusCode == STATUS_CODE_WARNING).ToString();
        OverdueCountTextBlock.Text = _allStorageLocations.Count(x => x.SanitationStatusCode == STATUS_CODE_OVERDUE).ToString();
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        ApplyFilters();
    }

    private void ResetFilters_Click(object sender, RoutedEventArgs e)
    {
        _isResettingFilters = true;
        try
        {
            SearchFilterTextBox.Text = string.Empty;
            if (FacilityFilterComboBox.Items.Count > 0) FacilityFilterComboBox.SelectedIndex = 0;
            if (TypeFilterComboBox.Items.Count > 0) TypeFilterComboBox.SelectedIndex = 0;
            StatusFilterComboBox.SelectedIndex = 0;
        }
        finally
        {
            _isResettingFilters = false;
        }

        ApplyFilters();
    }

    private void SetStatus(string resourceKey, Brush color)
    {
        StatusUpdated?.Invoke(Get(resourceKey), color);
    }

    private void SetStatusFormatted(string resourceKey, Brush color, params object[] args)
    {
        var format = Get(resourceKey);
        StatusUpdated?.Invoke(string.Format(format, args), color);
    }
}