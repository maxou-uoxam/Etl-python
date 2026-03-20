using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EtlManager.UI.ViewModels.Projects;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;

namespace EtlManager.UI.ViewModels;

public partial class MainWindowViewModel : BaseViewModel
{
    private readonly IServiceProvider _services;

    [ObservableProperty]
    private BaseViewModel? _currentView;

    [ObservableProperty]
    private NavigationItem? _selectedNavItem;

    [ObservableProperty]
    private bool _isDarkTheme = true;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isNavExpanded = true;

    public ObservableCollection<NavigationItem> NavItems { get; } = new();

    public MainWindowViewModel(IServiceProvider services)
    {
        _services = services;
        BuildNavigation();
        // Navigate to dashboard on startup
        NavigateTo(NavItems[0]);
    }

    private void BuildNavigation()
    {
        NavItems.Add(new NavigationItem
        {
            Title = "Tableau de bord",
            Icon = "ViewDashboard",
            ViewModelType = typeof(DashboardViewModel)
        });
        NavItems.Add(new NavigationItem
        {
            Title = "Projets ETL",
            Icon = "FolderMultiple",
            ViewModelType = typeof(ProjectListViewModel)
        });
        NavItems.Add(new NavigationItem { IsSeparator = true, Title = "Pipeline" });
        NavItems.Add(new NavigationItem
        {
            Title = "Ingestion CSV",
            Icon = "FileDelimited",
            ViewModelType = typeof(ProjectListViewModel) // placeholder
        });
        NavItems.Add(new NavigationItem
        {
            Title = "Staging",
            Icon = "DatabaseArrowUp",
            ViewModelType = typeof(ProjectListViewModel)
        });
        NavItems.Add(new NavigationItem
        {
            Title = "ODS",
            Icon = "DatabaseSync",
            ViewModelType = typeof(ProjectListViewModel)
        });
        NavItems.Add(new NavigationItem
        {
            Title = "Dimensions",
            Icon = "TableStar",
            ViewModelType = typeof(ProjectListViewModel)
        });
        NavItems.Add(new NavigationItem
        {
            Title = "Faits",
            Icon = "ChartBar",
            ViewModelType = typeof(ProjectListViewModel)
        });
        NavItems.Add(new NavigationItem { IsSeparator = true, Title = "Documentation" });
        NavItems.Add(new NavigationItem
        {
            Title = "Data Lineage",
            Icon = "Transit",
            ViewModelType = typeof(ProjectListViewModel)
        });
        NavItems.Add(new NavigationItem
        {
            Title = "Dictionnaire données",
            Icon = "BookOpenVariant",
            ViewModelType = typeof(ProjectListViewModel)
        });
        NavItems.Add(new NavigationItem
        {
            Title = "Schéma relationnel",
            Icon = "GraphOutline",
            ViewModelType = typeof(ProjectListViewModel)
        });
        NavItems.Add(new NavigationItem { IsSeparator = true, Title = "Système" });
        NavItems.Add(new NavigationItem
        {
            Title = "Historique exécutions",
            Icon = "History",
            ViewModelType = typeof(ProjectListViewModel)
        });
        NavItems.Add(new NavigationItem
        {
            Title = "Paramètres",
            Icon = "Cog",
            ViewModelType = typeof(ProjectListViewModel)
        });
    }

    [RelayCommand]
    private void NavigateTo(NavigationItem? item)
    {
        if (item is null || item.IsSeparator || item.ViewModelType is null) return;

        foreach (var nav in NavItems)
            nav.IsSelected = false;
        item.IsSelected = true;
        SelectedNavItem = item;

        CurrentView = (BaseViewModel)_services.GetRequiredService(item.ViewModelType);
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        // Material Design theme switch
        var paletteHelper = new MaterialDesignThemes.Wpf.PaletteHelper();
        var theme = paletteHelper.GetTheme();
        theme.SetBaseTheme(IsDarkTheme
            ? MaterialDesignThemes.Wpf.Theme.Dark
            : MaterialDesignThemes.Wpf.Theme.Light);
        paletteHelper.SetTheme(theme);
    }

    [RelayCommand]
    private void ToggleNav() => IsNavExpanded = !IsNavExpanded;

    [RelayCommand]
    private void NewProject()
    {
        var vm = _services.GetRequiredService<ProjectWizardViewModel>();
        CurrentView = vm;
    }

    partial void OnSearchTextChanged(string value)
    {
        // Global search triggered when user types
        if (string.IsNullOrWhiteSpace(value)) return;
        // TODO: implement global search overlay
    }
}
