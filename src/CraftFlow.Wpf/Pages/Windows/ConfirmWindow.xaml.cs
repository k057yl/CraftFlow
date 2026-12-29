using System.Windows;
using static CraftFlow.Wpf.Services.LocalizationService;

namespace CraftFlow.Wpf.Windows;

public partial class ConfirmWindow : Window
{
    private const string KEY_DEFAULT_TITLE = "UI_TITLE_CONFIRM_ACTION";
    private const string STYLE_SUCCESS_BUTTON = "SuccessButtonStyle";

    public ConfirmWindow(string title, string message, bool isSuccess = false)
    {
        InitializeComponent();
        TitleTextBlock.Text = title;
        MessageTextBlock.Text = message;

        if (isSuccess && TryFindResource(STYLE_SUCCESS_BUTTON) is Style successStyle)
        {
            ConfirmButton.Style = successStyle;
        }
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    public static bool Show(Window owner, string messageKeyOrRaw, string? titleKeyOrRaw = null, bool isSuccess = false)
    {
        var title = titleKeyOrRaw != null ? Get(titleKeyOrRaw) : Get(KEY_DEFAULT_TITLE);
        var message = Get(messageKeyOrRaw);

        var win = new ConfirmWindow(title, message, isSuccess) { Owner = owner };
        return win.ShowDialog() == true;
    }
}