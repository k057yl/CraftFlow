using CraftFlow.SharedKernel.Constants.Endpoints;
using CraftFlow.SharedKernel.Dtos.Accounts;
using CraftFlow.SharedKernel.Dtos.Subscriptions;
using CraftFlow.Wpf.Pages.Admin.Windows;
using CraftFlow.Wpf.Services;
using CraftFlow.Wpf.Windows;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Pages.Admin;

public partial class AdminPage : Page
{
    public AdminPage()
    {
        InitializeComponent();

        if (!PermissionService.Instance.IsSuperAdmin)
        {
            MessageBox.Show(
                Get("ADMIN_ERR_ACCESS_DENIED_MSG"),
                Get("ADMIN_ERR_ACCESS_DENIED_TITLE"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        await Task.WhenAll(LoadOrganizationsAsync(), LoadPendingInvoicesAsync());
    }

    private async Task LoadOrganizationsAsync()
    {
        var orgs = await ApiService.Instance.GetAsync<List<OrganizationAdminDto>>(ApiEndpoints.Accounts.ORGANIZATIONS);
        if (orgs != null)
        {
            OrganizationsDataGrid.ItemsSource = orgs;
        }
    }

    private async Task LoadPendingInvoicesAsync()
    {
        var invoices = await ApiService.Instance.GetAsync<List<PendingInvoiceDto>>(ApiEndpoints.Subscriptions.PENDING_INVOICES);
        if (invoices != null)
        {
            PendingInvoicesDataGrid.ItemsSource = invoices;
        }
    }

    private async void ApproveInvoice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Guid invoiceId)
        {
            button.IsEnabled = false;

            var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(
                ApiEndpoints.Subscriptions.ApproveInvoice(invoiceId),
                new { });

            if (isSuccess)
            {
                MessageBox.Show(
                    Get("ADMIN_MSG_INVOICE_APPROVED"),
                    Get("ADMIN_MSG_SUCCESS_TITLE"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                await LoadDataAsync();
            }
            else
            {
                MessageBox.Show(
                    Get(contentOrError),
                    Get("ADMIN_ERR_ACTIVATION_TITLE"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                button.IsEnabled = true;
            }
        }
    }

    private async void RejectInvoice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Guid invoiceId)
        {
            var confirm = MessageBox.Show(
                Get("ADMIN_CONFIRM_REJECT_MSG"),
                Get("ADMIN_CONFIRM_REJECT_TITLE"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            button.IsEnabled = false;

            var (isSuccess, contentOrError) = await ApiService.Instance.PostAndReadAsync(
                ApiEndpoints.Subscriptions.RejectInvoice(invoiceId),
                new { });

            if (isSuccess)
            {
                await LoadDataAsync();
            }
            else
            {
                MessageBox.Show(
                    Get(contentOrError),
                    Get("ADMIN_ERR_REJECTION_TITLE"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                button.IsEnabled = true;
            }
        }
    }

    private async void OrganizationsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!PermissionService.Instance.IsSuperAdmin) return;

        if (OrganizationsDataGrid.SelectedItem is OrganizationAdminDto selectedOrg)
        {
            var modal = new OrganizationAdminWindow(selectedOrg)
            {
                Owner = Application.Current.MainWindow
            };

            if (modal.ShowDialog() == true)
            {
                await LoadOrganizationsAsync();
            }
        }
    }
}