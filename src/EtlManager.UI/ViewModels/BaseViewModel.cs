using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace EtlManager.UI.ViewModels;

/// <summary>
/// Base class for all ViewModels, providing common MVVM infrastructure.
/// Uses CommunityToolkit.Mvvm for source-generated commands and properties.
/// </summary>
public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _busyMessage = string.Empty;

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private ObservableCollection<string> _validationErrors = new();

    protected void SetBusy(string message = "Chargement en cours...")
    {
        IsBusy = true;
        BusyMessage = message;
        HasError = false;
        ErrorMessage = string.Empty;
    }

    protected void ClearBusy()
    {
        IsBusy = false;
        BusyMessage = string.Empty;
    }

    protected void SetError(string message)
    {
        HasError = true;
        ErrorMessage = message;
        ClearBusy();
    }

    protected async Task ExecuteSafeAsync(Func<Task> action, string busyMessage = "Traitement en cours...")
    {
        try
        {
            SetBusy(busyMessage);
            await action();
        }
        catch (Exception ex)
        {
            SetError($"Erreur: {ex.Message}");
        }
        finally
        {
            ClearBusy();
        }
    }
}

/// <summary>
/// NavigationItem for the sidebar menu.
/// </summary>
public class NavigationItem
{
    public string Title { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public Type? ViewModelType { get; set; }
    public bool IsSelected { get; set; }
    public bool IsSeparator { get; set; }
    public List<NavigationItem> Children { get; set; } = new();
}
