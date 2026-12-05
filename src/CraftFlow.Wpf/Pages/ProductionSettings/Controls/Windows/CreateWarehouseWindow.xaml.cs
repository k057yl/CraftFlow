using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Enums.Inventory;
using CraftFlow.Wpf.Services;
using System.Windows;
using System.Windows.Controls;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.ProductionSettings.Controls.Windows;

public partial class CreateWarehouseWindow : Window
{
    public CreateWarehouseWindow()
    {
        InitializeComponent();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private async void CreateWarehouse_Click(object sender, RoutedEventArgs e)
    {
        var name = WarehouseNameTextBox.Text?.Trim();
        var address = WarehouseAddressTextBox.Text?.Trim();

        var selectedItem = WarehouseTypeComboBox.SelectedItem as ComboBoxItem;
        var rawTypeStr = selectedItem?.Tag?.ToString();

        var type = Enum.TryParse<WarehouseType>(rawTypeStr, out var parsedType)
            ? parsedType
            : WarehouseType.WAREHOUSE;

        if (string.IsNullOrWhiteSpace(name))
        {
            ErrorTextBlock.Text = Get("SETTINGS_ERR_INVALID_INPUT_FIELDS");
            ErrorTextBlock.Visibility = Visibility.Visible;
            return;
        }

        var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(InventoryConstants.WAREHOUSES, new
        {
            Name = name,
            Type = type,
            Address = address
        });

        if (isSuccess)
        {
            DialogResult = true;
        }
        else
        {
            ErrorTextBlock.Text = contentOrError;
            ErrorTextBlock.Visibility = Visibility.Visible;
        }
    }
}