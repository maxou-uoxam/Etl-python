using System.Windows.Controls;

namespace EtlManager.UI.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is ViewModels.DashboardViewModel vm)
                await vm.LoadCommand.ExecuteAsync(null);
        };
    }
}
