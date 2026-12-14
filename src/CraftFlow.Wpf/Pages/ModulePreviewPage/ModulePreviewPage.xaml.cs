using System.Windows.Controls;
using CraftFlow.SharedKernel.Enums;

namespace CraftFlow.Wpf.Pages.Subscriptions;

// TODO: TEST_LOGO_SHOWCASE - удалить тестовую витрину логотипов после утверждения дизайна
public partial class ModulePreviewPage : Page
{
    public ModulePreviewPage()
    {
        InitializeComponent();
    }

    public ModulePreviewPage(AppModule module) : this()
    {
    }
}