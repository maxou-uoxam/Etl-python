using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using System.Collections.ObjectModel;

namespace EtlManager.UI.ViewModels.Projects;

public partial class ProjectListViewModel : BaseViewModel
{
    private readonly IProjectService _projectService;
    private List<EtlProject> _allProjects = new();

    [ObservableProperty]
    private ObservableCollection<EtlProject> _projects = new();

    [ObservableProperty]
    private EtlProject? _selectedProject;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedStatusFilter = "Tous";

    public List<string> StatusFilters { get; } = new() { "Tous", "Active", "Draft", "Archived" };

    public event EventHandler<EtlProject>? EditRequested;
    public event EventHandler? CreateRequested;

    public ProjectListViewModel(IProjectService projectService)
    {
        _projectService = projectService;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            _allProjects = await _projectService.GetAllProjectsAsync();
            ApplyFilters();
        }, "Chargement des projets...");
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();

    private void ApplyFilters()
    {
        var filtered = _allProjects.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(SearchText))
            filtered = filtered.Where(p =>
                p.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                p.SourceProduct.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

        if (SelectedStatusFilter != "Tous")
            filtered = filtered.Where(p => p.Status.ToString() == SelectedStatusFilter);

        Projects = new ObservableCollection<EtlProject>(filtered.OrderByDescending(p => p.UpdatedAt));
    }

    [RelayCommand]
    private void CreateProject() => CreateRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void EditProject(EtlProject? project)
    {
        if (project is not null)
            EditRequested?.Invoke(this, project);
    }

    [RelayCommand]
    private async Task DeleteProjectAsync(EtlProject? project)
    {
        if (project is null) return;
        await ExecuteSafeAsync(async () =>
        {
            await _projectService.DeleteProjectAsync(project.Id);
            _allProjects.Remove(project);
            ApplyFilters();
        }, "Suppression du projet...");
    }

    [RelayCommand]
    private async Task ExportProjectAsync(EtlProject? project)
    {
        if (project is null) return;
        await ExecuteSafeAsync(async () =>
        {
            var yaml = await _projectService.ExportToYamlAsync(project.Id);
            // File save dialog handled in code-behind / view
        }, "Export YAML...");
    }

    [RelayCommand]
    private async Task DuplicateProjectAsync(EtlProject? project)
    {
        if (project is null) return;
        await ExecuteSafeAsync(async () =>
        {
            var copy = System.Text.Json.JsonSerializer.Deserialize<EtlProject>(
                System.Text.Json.JsonSerializer.Serialize(project))!;
            copy.Id = Guid.NewGuid();
            copy.Name = $"{project.Name} (copie)";
            copy.Status = Core.Enums.ProjectStatus.Draft;
            await _projectService.CreateProjectAsync(copy);
            _allProjects.Insert(0, copy);
            ApplyFilters();
        }, "Duplication du projet...");
    }
}
