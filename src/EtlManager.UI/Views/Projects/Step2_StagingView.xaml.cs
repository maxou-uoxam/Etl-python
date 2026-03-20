using EtlManager.Core.Models;
using System.Windows;
using System.Windows.Controls;

namespace EtlManager.UI.Views.Projects;

public partial class Step2_StagingView : UserControl
{
    public Step2_StagingView() => InitializeComponent();

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is ViewModels.Projects.ProjectWizardViewModel vm)
            foreach (var col in vm.StagingColumns) col.IsSelected = true;
    }

    private void DeselectAll_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is ViewModels.Projects.ProjectWizardViewModel vm)
            foreach (var col in vm.StagingColumns) col.IsSelected = false;
    }
}
