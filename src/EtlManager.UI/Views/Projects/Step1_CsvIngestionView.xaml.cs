using Ookii.Dialogs.Wpf;
using System.Windows;
using System.Windows.Controls;

namespace EtlManager.UI.Views.Projects;

public partial class Step1_CsvIngestionView : UserControl
{
    public Step1_CsvIngestionView() => InitializeComponent();

    private async void BrowseCsvFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new VistaOpenFileDialog
        {
            Title = "Sélectionner un fichier CSV",
            Filter = "Fichiers CSV (*.csv)|*.csv|Fichiers texte (*.txt)|*.txt|Tous les fichiers (*.*)|*.*",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            if (DataContext is ViewModels.Projects.ProjectWizardViewModel vm)
            {
                vm.CsvFilePath = dialog.FileName;
                await vm.AnalyzeCsvCommand.ExecuteAsync(null);
            }
        }
    }
}
