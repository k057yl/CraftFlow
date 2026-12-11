using CraftFlow.SharedKernel.Enums.Identity;
using CraftFlow.Wpf.Services;
using System.Windows;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Profile.Windows;

public enum AccountDeleteAction
{
    None,
    Deactivate,
    HardDelete
}

public partial class ConfirmDeleteAccountWindow : Window
{
    private const string KEY_ERR_EMAIL_MISMATCH = "PROFILE_DEL_WIN_ERR_EMAIL_MISMATCH";
    private const string KEY_CAPTION_ERROR = "UI_CAPTION_ERROR";

    private readonly string _expectedEmail;
    public string EnteredEmail { get; private set; } = string.Empty;
    public AccountDeleteAction ActionType { get; private set; } = AccountDeleteAction.None;

    public ConfirmDeleteAccountWindow(string expectedEmail)
    {
        InitializeComponent();
        _expectedEmail = expectedEmail;

        if (IsCurrentUserSuperAdmin())
        {
            Loaded += (_, _) =>
            {
                DialogResult = false;
                Close();
            };
            return;
        }

        RequiredEmailTextBlock.Text = expectedEmail;
    }

    private static bool IsCurrentUserSuperAdmin()
    {
        var user = ApiService.Instance.CurrentUser;
        return PermissionService.Instance.IsSuperAdmin || user?.Role == TenantRole.SUPER_ADMIN;
    }

    private bool ValidateEmail()
    {
        if (IsCurrentUserSuperAdmin())
        {
            DialogResult = false;
            Close();
            return false;
        }

        EnteredEmail = EmailInputTextBox.Text.Trim();

        if (!string.Equals(EnteredEmail, _expectedEmail, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(
                Get(KEY_ERR_EMAIL_MISMATCH),
                Get(KEY_CAPTION_ERROR),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return false;
        }

        return true;
    }

    private void Deactivate_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateEmail()) return;

        ActionType = AccountDeleteAction.Deactivate;
        DialogResult = true;
        Close();
    }

    private void Purge_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateEmail()) return;

        ActionType = AccountDeleteAction.HardDelete;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        ActionType = AccountDeleteAction.None;
        DialogResult = false;
        Close();
    }
}