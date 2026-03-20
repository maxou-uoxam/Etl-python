using System.Windows.Controls;

namespace EtlManager.UI.Views.Projects;

public partial class ProjectListView : UserControl
{
    public ProjectListView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is ViewModels.Projects.ProjectListViewModel vm)
                await vm.LoadCommand.ExecuteAsync(null);
        };
    }
}
