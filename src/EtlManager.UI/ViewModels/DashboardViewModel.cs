using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using System.Collections.ObjectModel;

namespace EtlManager.UI.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly IProjectService _projectService;
    private readonly IExecutionRepository _executionRepo;

    [ObservableProperty]
    private int _totalProjects;

    [ObservableProperty]
    private int _activeProjects;

    [ObservableProperty]
    private int _totalExecutions;

    [ObservableProperty]
    private int _failedExecutions;

    [ObservableProperty]
    private ObservableCollection<EtlProject> _recentProjects = new();

    [ObservableProperty]
    private ObservableCollection<ExecutionRun> _recentExecutions = new();

    [ObservableProperty]
    private ObservableCollection<DashboardStatCard> _statCards = new();

    public DashboardViewModel(IProjectService projectService, IExecutionRepository executionRepo)
    {
        _projectService = projectService;
        _executionRepo = executionRepo;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            var projects = await _projectService.GetAllProjectsAsync();
            var runs = await _executionRepo.GetRecentAsync(10);

            TotalProjects = projects.Count;
            ActiveProjects = projects.Count(p => p.Status == Core.Enums.ProjectStatus.Active);

            TotalExecutions = runs.Count;
            FailedExecutions = runs.Count(r => r.Status == Core.Enums.ExecutionStatus.Failed);

            RecentProjects = new ObservableCollection<EtlProject>(projects.Take(5));
            RecentExecutions = new ObservableCollection<ExecutionRun>(runs.Take(5));

            RebuildStatCards(projects, runs);
        }, "Chargement du tableau de bord...");
    }

    private void RebuildStatCards(List<EtlProject> projects, List<ExecutionRun> runs)
    {
        StatCards.Clear();
        StatCards.Add(new DashboardStatCard
        {
            Title = "Projets ETL",
            Value = projects.Count.ToString(),
            Icon = "FolderMultiple",
            Color = "#3F51B5",
            SubText = $"{ActiveProjects} actifs"
        });
        StatCards.Add(new DashboardStatCard
        {
            Title = "Tables Staging",
            Value = projects.Count(p => p.Staging is not null).ToString(),
            Icon = "DatabaseArrowUp",
            Color = "#00BCD4",
            SubText = "tables de chargement brut"
        });
        StatCards.Add(new DashboardStatCard
        {
            Title = "Tables ODS",
            Value = projects.Count(p => p.OdsTransformation is not null).ToString(),
            Icon = "DatabaseSync",
            Color = "#4CAF50",
            SubText = "tables transformées"
        });
        StatCards.Add(new DashboardStatCard
        {
            Title = "Dimensions",
            Value = projects.Sum(p => p.Dimensions.Count).ToString(),
            Icon = "TableStar",
            Color = "#FF9800",
            SubText = "dimensions DWH"
        });
        StatCards.Add(new DashboardStatCard
        {
            Title = "Tables de faits",
            Value = projects.Count(p => p.FactTable is not null).ToString(),
            Icon = "ChartBar",
            Color = "#9C27B0",
            SubText = "tables de faits"
        });
        StatCards.Add(new DashboardStatCard
        {
            Title = "Exécutions (24h)",
            Value = runs.Count(r => r.StartedAt >= DateTime.UtcNow.AddDays(-1)).ToString(),
            Icon = "PlayCircle",
            Color = "#F44336",
            SubText = $"{FailedExecutions} erreur(s)"
        });
    }
}

public class DashboardStatCard
{
    public string Title { get; set; } = string.Empty;
    public string Value { get; set; } = "0";
    public string Icon { get; set; } = string.Empty;
    public string Color { get; set; } = "#3F51B5";
    public string SubText { get; set; } = string.Empty;
}
