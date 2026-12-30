using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Purchasing;
using CraftFlow.SharedKernel.Enums.Common;
using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.Wpf.Models.WarehouseAndSuppliers;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace CraftFlow.Wpf.Pages.WarehouseAndSuppliers.Controls;

public partial class SuppliersControl : UserControl
{
    private sealed record EnumOption<T>(T Value, string Name) where T : struct, Enum;

    private const string DEFAULT_ZERO_TEXT = "0";
    private const string DECIMAL_FORMAT = "0.##";
    private const string TOGGLE_ACTIVE_FMT = "{0}/{1}/toggle-active";
    private const string UPDATE_BY_ID_FMT = "{0}/{1}";

    private const string UI_SUPPLIERS_MANAGE_REQUIRED = "UI_ERR_PERMISSION_SUPPLIERS_MANAGE_REQUIRED";
    private const string UI_INVALID_INPUT_FIELDS = "UI_ERR_INVALID_INPUT_FIELDS";
    private const string UI_BTN_SAVE_CHANGES = "UI_BTN_SAVE_CHANGES";

    private const string WH_SUPPLIER_UPDATED_SUCCESS = "WH_MSG_SUPPLIER_UPDATED_SUCCESS";
    private const string WH_SUPPLIER_CREATED_SUCCESS = "WH_MSG_SUPPLIER_CREATED_SUCCESS";
    private const string WH_HEADER_SUPPLIER_EDIT = "WH_HEADER_SUPPLIER_EDIT";
    private const string WH_HEADER_SUPPLIERS = "WH_HEADER_SUPPLIERS";
    private const string WH_BTN_CREATE_SUPPLIER = "WH_BTN_CREATE_SUPPLIER";

    private const string KEY_PAYMENT_PREPAID = "COMMON_PAYMENT_PREPAID";
    private const string KEY_PAYMENT_ON_DELIVERY = "COMMON_PAYMENT_ON_DELIVERY";
    private const string KEY_PAYMENT_POSTPAID = "COMMON_PAYMENT_POSTPAID";

    private const string KEY_BLOCK_NONE = "COMMON_BLOCK_NONE";
    private const string KEY_BLOCK_SHIPMENTS_ONLY = "COMMON_BLOCK_SHIPMENTS_ONLY";
    private const string KEY_BLOCK_FULL = "COMMON_BLOCK_FULL";

    private Guid? _editingSupplierId = null;

    public bool IncludeInactive =>
        ShowInactiveSuppliersCheckBox.Visibility == Visibility.Visible &&
        (ShowInactiveSuppliersCheckBox.IsChecked ?? false);

    public event Action<string, Brush>? StatusUpdated;
    public event Func<Task>? SuppliersChanged;

    public SuppliersControl()
    {
        InitializeComponent();
        InitializeLookups();
    }

    private void InitializeLookups()
    {
        PaymentTermsComboBox.ItemsSource = new List<EnumOption<PaymentTerms>>
        {
            new(PaymentTerms.PREPAID, LocalizationService.Get(KEY_PAYMENT_PREPAID)),
            new(PaymentTerms.ON_DELIVERY, LocalizationService.Get(KEY_PAYMENT_ON_DELIVERY)),
            new(PaymentTerms.POSTPAID, LocalizationService.Get(KEY_PAYMENT_POSTPAID))
        };
        PaymentTermsComboBox.SelectedValue = PaymentTerms.ON_DELIVERY;

        BlockModeComboBox.ItemsSource = new List<EnumOption<BlockMode>>
        {
            new(BlockMode.NONE, LocalizationService.Get(KEY_BLOCK_NONE)),
            new(BlockMode.SHIPMENTS_ONLY, LocalizationService.Get(KEY_BLOCK_SHIPMENTS_ONLY)),
            new(BlockMode.FULL_BLOCK, LocalizationService.Get(KEY_BLOCK_FULL))
        };
        BlockModeComboBox.SelectedValue = BlockMode.NONE;
    }

    public void BindSources(ObservableCollection<SupplierGridDto> suppliersList)
    {
        SuppliersDataGrid.ItemsSource = suppliersList;
    }

    public void ApplyPermissions(bool canManageSuppliers)
    {
        SupplierFormGroupBox.IsEnabled = canManageSuppliers;
    }

    private async void SaveSupplier_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.SUPPLIERS_MANAGE))
        {
            AlertWindow.ShowError(Window.GetWindow(this), LocalizationService.Get(UI_SUPPLIERS_MANAGE_REQUIRED));
            return;
        }

        var name = NameTextBox.Text.Trim();
        var creditRaw = CreditLimitTextBox.Text.Replace(',', '.').Trim();
        var maxInvRaw = MaxOpenInvoicesTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name) ||
            !decimal.TryParse(creditRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var creditLimit) || creditLimit < 0m ||
            !int.TryParse(maxInvRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxOpenInvoices) || maxOpenInvoices < 0)
        {
            var err = LocalizationService.Get(UI_INVALID_INPUT_FIELDS);
            StatusUpdated?.Invoke(err, Brushes.Red);
            AlertWindow.ShowError(Window.GetWindow(this), err);
            return;
        }

        var legalName = NormalizeOptional(LegalNameTextBox.Text);
        var taxId = NormalizeOptional(TaxIdTextBox.Text);
        var phone = NormalizeOptional(PhoneTextBox.Text);
        var email = NormalizeOptional(EmailTextBox.Text);
        var address = NormalizeOptional(AddressTextBox.Text);
        var notes = NormalizeOptional(NotesTextBox.Text);
        var blockReason = NormalizeOptional(BlockReasonTextBox.Text);

        var paymentTerms = PaymentTermsComboBox.SelectedValue is PaymentTerms pt
            ? pt
            : PaymentTerms.ON_DELIVERY;
        var blockMode = BlockModeComboBox.SelectedValue is BlockMode bm
            ? bm
            : BlockMode.NONE;

        bool isSuccess;
        string responseStr;

        if (_editingSupplierId.HasValue)
        {
            var updateRequest = new UpdateSupplierRequest(
                name, legalName, taxId, phone, email, address, notes,
                paymentTerms, creditLimit, maxOpenInvoices, blockMode, blockReason);

            (isSuccess, responseStr) = await ApiService.Instance.PutAndReadAsync(
                string.Format(UPDATE_BY_ID_FMT, ApiEndpoints.Purchasing.SUPPLIERS, _editingSupplierId.Value),
                updateRequest);
        }
        else
        {
            var createRequest = new CreateSupplierRequest(
                name, legalName, taxId, phone, email, address, notes,
                paymentTerms, creditLimit, maxOpenInvoices, blockMode, blockReason);

            (isSuccess, responseStr) = await ApiService.Instance.PostAndReadAsync(
                ApiEndpoints.Purchasing.SUPPLIERS,
                createRequest);
        }

        if (isSuccess)
        {
            var okMsg = _editingSupplierId.HasValue
                ? LocalizationService.Get(WH_SUPPLIER_UPDATED_SUCCESS)
                : LocalizationService.Get(WH_SUPPLIER_CREATED_SUCCESS);

            StatusUpdated?.Invoke(okMsg, Brushes.Green);
            AlertWindow.ShowSuccess(Window.GetWindow(this), okMsg);

            ResetSupplierForm();
            if (SuppliersChanged != null)
                await SuppliersChanged.Invoke();
        }
        else
        {
            StatusUpdated?.Invoke(responseStr, Brushes.Red);
            AlertWindow.ShowError(Window.GetWindow(this), responseStr);
        }
    }

    private void EditSupplierRow_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.SUPPLIERS_MANAGE)) return;
        if (sender is Button btn && btn.Tag is SupplierGridDto supplier)
            PopulateFormForEdit(supplier);
    }

    private void SuppliersDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.SUPPLIERS_MANAGE)) return;
        if (SuppliersDataGrid.SelectedItem is SupplierGridDto supplier)
            PopulateFormForEdit(supplier);
    }

    private void PopulateFormForEdit(SupplierGridDto supplier)
    {
        _editingSupplierId = supplier.Id;
        NameTextBox.Text = supplier.Name;
        PaymentTermsComboBox.SelectedValue = supplier.PaymentTerms;
        BlockModeComboBox.SelectedValue = supplier.BlockMode;
        CreditLimitTextBox.Text = supplier.CreditLimit.ToString(DECIMAL_FORMAT, CultureInfo.InvariantCulture);
        MaxOpenInvoicesTextBox.Text = supplier.MaxOpenInvoices.ToString(CultureInfo.InvariantCulture);
        BlockReasonTextBox.Text = supplier.BlockReason;
        LegalNameTextBox.Text = supplier.LegalName;
        TaxIdTextBox.Text = supplier.TaxId;
        PhoneTextBox.Text = supplier.Phone;
        EmailTextBox.Text = supplier.Email;
        AddressTextBox.Text = supplier.Address;
        NotesTextBox.Text = supplier.Notes;

        SupplierFormGroupBox.Header = LocalizationService.Get(WH_HEADER_SUPPLIER_EDIT);
        SaveSupplierButton.Content = LocalizationService.Get(UI_BTN_SAVE_CHANGES);
        ResetFormButton.Visibility = Visibility.Visible;
    }

    private void ResetSupplierForm_Click(object sender, RoutedEventArgs e) => ResetSupplierForm();

    private void ResetSupplierForm()
    {
        _editingSupplierId = null;
        NameTextBox.Clear();
        PaymentTermsComboBox.SelectedValue = PaymentTerms.ON_DELIVERY;
        BlockModeComboBox.SelectedValue = BlockMode.NONE;
        CreditLimitTextBox.Text = DEFAULT_ZERO_TEXT;
        MaxOpenInvoicesTextBox.Text = DEFAULT_ZERO_TEXT;
        BlockReasonTextBox.Clear();
        LegalNameTextBox.Clear();
        TaxIdTextBox.Clear();
        PhoneTextBox.Clear();
        EmailTextBox.Clear();
        AddressTextBox.Clear();
        NotesTextBox.Clear();

        SupplierFormGroupBox.Header = LocalizationService.Get(WH_HEADER_SUPPLIERS);
        SaveSupplierButton.Content = LocalizationService.Get(WH_BTN_CREATE_SUPPLIER);
        ResetFormButton.Visibility = Visibility.Collapsed;
    }

    private async void ToggleSupplierActive_Click(object sender, RoutedEventArgs e)
    {
        if (!PermissionService.Instance.HasPermission(AppPermission.SUPPLIERS_MANAGE)) return;

        if (sender is Button btn && btn.Tag is SupplierGridDto supplier)
        {
            var (isSuccess, responseStr) = await ApiService.Instance.PutAndReadAsync(
                string.Format(TOGGLE_ACTIVE_FMT, ApiEndpoints.Purchasing.SUPPLIERS, supplier.Id),
                new { });

            if (isSuccess)
            {
                if (SuppliersChanged != null)
                    await SuppliersChanged.Invoke();
            }
            else
            {
                AlertWindow.ShowError(Window.GetWindow(this), responseStr);
            }
        }
    }

    private async void ShowInactiveSuppliers_Click(object sender, RoutedEventArgs e)
    {
        if (SuppliersChanged != null)
            await SuppliersChanged.Invoke();
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}