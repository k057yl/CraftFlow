using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Catalog.Inventory;
using CraftFlow.SharedKernel.Dtos.Common;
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
    public event Action<string, Brush>? StatusUpdated;
    public event Action<bool>? GuideBannerVisibilityChanged;

    private List<StorageLocationViewItem> _allStorageLocations = [];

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

    private static string GetLocationTypeDisplay(StorageLocationType type) => type switch
    {
        StorageLocationType.VAT_TANK => Get("SETTINGS_STORAGE_LOCATION_TYPE_VAT_TANK"),
        StorageLocationType.RACK_SHELF => Get("SETTINGS_STORAGE_LOCATION_TYPE_RACK_SHELF"),
        StorageLocationType.BARREL => Get("SETTINGS_STORAGE_LOCATION_TYPE_BARREL"),
        StorageLocationType.CONTAINER => Get("SETTINGS_STORAGE_LOCATION_TYPE_CONTAINER"),
        StorageLocationType.BREWING_VESSEL => Get("SETTINGS_STORAGE_LOCATION_TYPE_BREWING_VESSEL"),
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
            return new FacilityListItem
            {
                Id = id,
                Name = name,
                HasRule = false,
                SanitationBadgeText = Get("SETTINGS_SANITATION_BADGE_NO_RULE"),
                SanitationTooltip = Get("SETTINGS_SANITATION_TOOLTIP_NO_RULE"),
                BadgeForeground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#757575")),
                BadgeBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5F5F5")),
                BadgeBorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0")),
                BadgeVisibility = Visibility.Visible
            };
        }

        if (status.IsUnderSanitation)
        {
            return new FacilityListItem
            {
                Id = id,
                Name = name,
                HasRule = true,
                SanitationBadgeText = Get("SETTINGS_STORAGE_STATUS_UNDER_SANITATION"),
                SanitationTooltip = Get("SETTINGS_STORAGE_MENU_FACILITY_SANITATION_EXECUTE"),
                BadgeForeground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1565C0")),
                BadgeBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E3F2FD")),
                BadgeBorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#90CAF9")),
                BadgeVisibility = Visibility.Visible
            };
        }

        if (status.NextWashDueDate.HasValue)
        {
            if (status.NextWashDueDate.Value < now)
            {
                return new FacilityListItem
                {
                    Id = id,
                    Name = name,
                    HasRule = true,
                    SanitationBadgeText = Get("SETTINGS_STORAGE_STATUS_OVERDUE"),
                    SanitationTooltip = $"{Get("SETTINGS_STORAGE_COL_NEXT_WASH")}: {status.NextWashDueDate.Value:dd.MM.yyyy}",
                    BadgeForeground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C62828")),
                    BadgeBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFEBEE")),
                    BadgeBorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF9A9A")),
                    BadgeVisibility = Visibility.Visible
                };
            }

            if ((status.NextWashDueDate.Value - now).TotalDays <= 2)
            {
                return new FacilityListItem
                {
                    Id = id,
                    Name = name,
                    HasRule = true,
                    SanitationBadgeText = Get("SETTINGS_STORAGE_STATUS_WARNING"),
                    SanitationTooltip = $"{Get("SETTINGS_STORAGE_COL_NEXT_WASH")}: {status.NextWashDueDate.Value:dd.MM.yyyy}",
                    BadgeForeground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF6C00")),
                    BadgeBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF3E0")),
                    BadgeBorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFCC80")),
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

            var warehouses = await ApiService.Instance.GetAsync<List<LookupDto>>(InventoryConstants.WAREHOUSES);
            Warehouses.Clear();
            warehouses?.ForEach(w =>
            {
                var st = facilityStatuses.FirstOrDefault(s => s.TargetType == SanitationTargetType.WAREHOUSE && s.TargetId == w.Id);
                Warehouses.Add(BuildFacilityItem(w.Id, w.Name, st, now));
            });

            var chambers = await ApiService.Instance.GetAsync<List<LookupDto>>(AgingConstants.AGING_CHAMBERS);
            Chambers.Clear();
            chambers?.ForEach(c =>
            {
                var st = facilityStatuses.FirstOrDefault(s => s.TargetType == SanitationTargetType.AGING_CHAMBER && s.TargetId == c.Id);
                Chambers.Add(BuildFacilityItem(c.Id, c.Name, st, now));
            });

            var locations = await ApiService.Instance.GetAsync<List<StorageLocationDto>>($"{InventoryConstants.WAREHOUSES}/locations");
            _allStorageLocations.Clear();

            locations?.ForEach(l =>
            {
                string parentName = !string.IsNullOrWhiteSpace(l.WarehouseName)
                    ? $"🏠 {l.WarehouseName}"
                    : (!string.IsNullOrWhiteSpace(l.ChamberName) ? $"❄ {l.ChamberName}" : "—");

                string statusText = Get("SETTINGS_STORAGE_STATUS_OK");
                Brush statusBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E7D32"));
                Brush backgroundBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8F5E9"));
                string code = "OK";

                if (l.Status == StorageLocationStatus.UNDER_SANITATION)
                {
                    statusText = Get("SETTINGS_STORAGE_STATUS_UNDER_SANITATION");
                    statusBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1565C0"));
                    backgroundBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E3F2FD"));
                    code = "IN_PROGRESS";
                }
                else if (l.Status == StorageLocationStatus.SANITATION_REQUIRED)
                {
                    statusText = Get("SETTINGS_STORAGE_STATUS_SANITATION_REQUIRED");
                    statusBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF6C00"));
                    backgroundBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF3E0"));
                    code = "WARNING";
                }
                else if (l.IsOccupied)
                {
                    statusText = Get("SETTINGS_STORAGE_STATUS_OCCUPIED");
                    statusBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6A1B9A"));
                    backgroundBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F3E5F5"));
                    code = "OCCUPIED";
                }
                else if (l.NextWashDueDate.HasValue)
                {
                    if (l.NextWashDueDate.Value < now)
                    {
                        statusText = Get("SETTINGS_STORAGE_STATUS_OVERDUE");
                        statusBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C62828"));
                        backgroundBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFEBEE"));
                        code = "OVERDUE";
                    }
                    else if ((l.NextWashDueDate.Value - now).TotalDays <= 2)
                    {
                        statusText = Get("SETTINGS_STORAGE_STATUS_WARNING");
                        statusBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF6C00"));
                        backgroundBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF3E0"));
                        code = "WARNING";
                    }
                }

                _allStorageLocations.Add(new StorageLocationViewItem
                {
                    Id = l.Id,
                    Name = l.Name,
                    LocationType = l.LocationType,
                    LocationStatus = l.Status,
                    IsOccupied = l.IsOccupied,
                    LocationTypeDisplay = GetLocationTypeDisplay(l.LocationType),
                    CurrentVolume = l.CurrentVolume,
                    VolumeInfo = l.VolumeInfo,
                    ParentName = parentName,
                    LastWashedText = l.LastWashedAt?.ToString("dd.MM.yyyy HH:mm") ?? "—",
                    NextWashText = l.NextWashDueDate?.ToString("dd.MM.yyyy") ?? "—",
                    SanitationStatusCode = code,
                    SanitationStatusText = statusText,
                    StatusForeground = statusBrush,
                    StatusBackground = backgroundBrush
                });
            });

            if (!IsGuideManuallyToggled)
            {
                GuideBannerVisibilityChanged?.Invoke(_allStorageLocations.Count == 0);
            }

            EmptyEquipmentOverlay.Visibility = _allStorageLocations.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;

            ApplyFilters();
            UpdateSanitationCounters();

            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", Brushes.Green);
        }
        catch (Exception ex)
        {
            SetStatusFormatted("SETTINGS_ERR_DATA_LOAD_FMT", Brushes.Red, ex.Message);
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
            SetStatus("SETTINGS_STORAGE_MSG_WAREHOUSE_CREATED_SUCCESS", Brushes.Green);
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
            SetStatus("SETTINGS_STORAGE_MSG_CHAMBER_CREATED_SUCCESS", Brushes.Green);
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
            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", Brushes.Green);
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

            var executeItem = new MenuItem { Header = Get("SETTINGS_STORAGE_MENU_FACILITY_SANITATION_EXECUTE") };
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

            var executeItem = new MenuItem { Header = Get("SETTINGS_STORAGE_MENU_FACILITY_SANITATION_EXECUTE") };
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

            if (item.CurrentVolume > 0)
            {
                menu.Items.Add(new Separator());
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

            var (isSuccess, error) = await ApiService.Instance.PostAndReadAsync(InventoryConstants.WAREHOUSES_LOCATIONS_WRITE_OFF, payload);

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

        var (isSuccess, error) = await ApiService.Instance.DeleteAndReadAsync($"{InventoryConstants.WAREHOUSES}/{id}");
        if (isSuccess)
        {
            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", Brushes.Green);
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

        var (isSuccess, error) = await ApiService.Instance.DeleteAndReadAsync($"{AgingConstants.AGING_CHAMBERS}/{id}");
        if (isSuccess)
        {
            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", Brushes.Green);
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

        var (isSuccess, error) = await ApiService.Instance.DeleteAndReadAsync($"{InventoryConstants.WAREHOUSES}/locations/{id}");
        if (isSuccess)
        {
            SetStatus("SETTINGS_MSG_DATA_LOADED_SUCCESS", Brushes.Green);
            await LoadDataAsync();
        }
        else
        {
            AlertWindow.ShowError(owner, error);
        }
    }

    #endregion

    private void ApplyFilters()
    {
        var searchText = SearchFilterTextBox?.Text?.Trim().ToLower() ?? string.Empty;
        var selectedStatusIndex = StatusFilterComboBox?.SelectedIndex ?? 0;

        var filtered = _allStorageLocations.Where(item =>
        {
            var matchesSearch = string.IsNullOrEmpty(searchText) ||
                                item.Name.ToLower().Contains(searchText) ||
                                item.LocationTypeDisplay.ToLower().Contains(searchText) ||
                                item.ParentName.ToLower().Contains(searchText);

            var matchesStatus = selectedStatusIndex switch
            {
                1 => item.SanitationStatusCode == "OK",
                2 => item.SanitationStatusCode == "WARNING",
                3 => item.SanitationStatusCode == "OVERDUE",
                _ => true
            };

            return matchesSearch && matchesStatus;
        }).ToList();

        StorageLocations.Clear();
        filtered.ForEach(StorageLocations.Add);
    }

    private void UpdateSanitationCounters()
    {
        TotalEquipmentCountTextBlock.Text = _allStorageLocations.Count.ToString();
        WarningCountTextBlock.Text = _allStorageLocations.Count(x => x.SanitationStatusCode == "WARNING").ToString();
        OverdueCountTextBlock.Text = _allStorageLocations.Count(x => x.SanitationStatusCode == "OVERDUE").ToString();
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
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