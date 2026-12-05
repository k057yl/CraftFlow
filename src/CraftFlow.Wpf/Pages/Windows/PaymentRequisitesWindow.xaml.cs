using System.Windows;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Windows;

public partial class PaymentRequisitesWindow : Window
{
    public PaymentRequisitesWindow(string planCode, string orgName)
    {
        InitializeComponent();
        PaymentCommentTextBox.Text = string.Format(Get("PAY_REQ_COMMENT_FMT"), planCode, orgName);
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}