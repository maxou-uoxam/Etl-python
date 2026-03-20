using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EtlManager.Core.Enums;
using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using System.Collections.ObjectModel;

namespace EtlManager.UI.ViewModels.Projects;

/// <summary>
/// Multi-step wizard ViewModel for creating/editing an ETL project.
/// Manages the 6-step pipeline configuration.
/// </summary>
public partial class ProjectWizardViewModel : BaseViewModel
{
    private readonly IProjectService _projectService;
    private readonly ICsvAnalysisService _csvAnalysis;

    // Wizard state
    [ObservableProperty]
    private int _currentStep = 0;

    [ObservableProperty]
    private bool _canGoPrevious;

    [ObservableProperty]
    private bool _canGoNext = true;

    [ObservableProperty]
    private bool _isLastStep;

    [ObservableProperty]
    private string _currentStepTitle = string.Empty;

    // The project being configured
    [ObservableProperty]
    private EtlProject _project = new();

    // Step 1 - CSV
    [ObservableProperty]
    private string _csvFilePath = string.Empty;

    [ObservableProperty]
    private ObservableCollection<string[]> _csvPreviewRows = new();

    [ObservableProperty]
    private ObservableCollection<CsvColumnDefinition> _csvColumns = new();

    [ObservableProperty]
    private bool _isAnalyzingCsv;

    [ObservableProperty]
    private string _csvAnalysisStatus = string.Empty;

    // Step 2 - Staging
    [ObservableProperty]
    private string _stagingTableName = string.Empty;

    [ObservableProperty]
    private ObservableCollection<StagingColumnMapping> _stagingColumns = new();

    // Step 3 - ODS
    [ObservableProperty]
    private string _odsTableName = string.Empty;

    [ObservableProperty]
    private ObservableCollection<OdsColumnMapping> _odsColumns = new();

    [ObservableProperty]
    private string _filterExpression = string.Empty;

    [ObservableProperty]
    private ObservableCollection<CalculatedColumn> _calculatedColumns = new();

    [ObservableProperty]
    private ObservableCollection<IndexDefinition> _indexes = new();

    // Step 4 - Dimensions
    [ObservableProperty]
    private ObservableCollection<DimensionStep> _dimensions = new();

    [ObservableProperty]
    private DimensionStep? _currentDimension;

    // Step 5 - Fact Table
    [ObservableProperty]
    private string _factTableName = string.Empty;

    [ObservableProperty]
    private ObservableCollection<DimensionJoin> _dimensionJoins = new();

    [ObservableProperty]
    private ObservableCollection<FactColumnMapping> _factColumns = new();

    // Step 6 - Post Processing
    [ObservableProperty]
    private bool _moveToOutputOnSuccess = true;

    [ObservableProperty]
    private bool _rollbackOnError = true;

    // Environments
    [ObservableProperty]
    private ObservableCollection<EnvironmentConfig> _environments = new();

    public ObservableCollection<WizardStep> Steps { get; } = new()
    {
        new WizardStep { Index = 0, Title = "Projet", Icon = "FolderPlus", Description = "Informations générales" },
        new WizardStep { Index = 1, Title = "Ingestion CSV", Icon = "FileDelimited", Description = "Source de données" },
        new WizardStep { Index = 2, Title = "Staging", Icon = "DatabaseArrowUp", Description = "Chargement brut" },
        new WizardStep { Index = 3, Title = "ODS", Icon = "DatabaseSync", Description = "Transformation" },
        new WizardStep { Index = 4, Title = "Dimensions", Icon = "TableStar", Description = "Tables de dimensions" },
        new WizardStep { Index = 5, Title = "Faits", Icon = "ChartBar", Description = "Table de faits" },
        new WizardStep { Index = 6, Title = "Post-traitement", Icon = "CheckAll", Description = "Finalisation" },
    };

    public List<string> DelimiterOptions { get; } = new() { "Virgule (,)", "Point-virgule (;)", "Tabulation", "Pipe (|)", "Personnalisé" };
    public List<string> EncodingOptions { get; } = new() { "UTF-8", "UTF-8 BOM", "Latin-1", "Windows-1252", "ASCII" };
    public List<string> EnvironmentTypes { get; } = Enum.GetNames<Core.Enums.Environment>().ToList();
    public static List<string> StatusList { get; } = Enum.GetNames<Core.Enums.ProjectStatus>().ToList();
    public List<string> FilterLanguageOptions { get; } = new() { "SQL", "Python" };
    public string SelectedDelimiter { get; set; } = "Point-virgule (;)";
    public string SelectedEncoding { get; set; } = "UTF-8";
    public string SelectedFilterLanguage { get; set; } = "SQL";

    public ProjectWizardViewModel(IProjectService projectService, ICsvAnalysisService csvAnalysis)
    {
        _projectService = projectService;
        _csvAnalysis = csvAnalysis;
        UpdateStepState();
    }

    public void LoadProject(EtlProject project)
    {
        Project = project;
        // Populate step VMs from project
        if (project.CsvIngestion is not null)
        {
            CsvColumns = new ObservableCollection<CsvColumnDefinition>(project.CsvIngestion.DetectedColumns);
        }
        if (project.Staging is not null)
        {
            StagingTableName = project.Staging.TableName;
            StagingColumns = new ObservableCollection<StagingColumnMapping>(project.Staging.Columns);
        }
        if (project.OdsTransformation is not null)
        {
            OdsTableName = project.OdsTransformation.TableName;
            OdsColumns = new ObservableCollection<OdsColumnMapping>(project.OdsTransformation.Columns);
            FilterExpression = project.OdsTransformation.FilterExpression ?? string.Empty;
            CalculatedColumns = new ObservableCollection<CalculatedColumn>(project.OdsTransformation.CalculatedColumns);
            Indexes = new ObservableCollection<IndexDefinition>(project.OdsTransformation.Indexes);
        }
        Dimensions = new ObservableCollection<DimensionStep>(project.Dimensions);
        if (project.FactTable is not null)
        {
            FactTableName = project.FactTable.TableName;
            DimensionJoins = new ObservableCollection<DimensionJoin>(project.FactTable.DimensionJoins);
            FactColumns = new ObservableCollection<FactColumnMapping>(project.FactTable.Columns);
        }
        Environments = new ObservableCollection<EnvironmentConfig>(project.Environments);
    }

    [RelayCommand]
    private void GoNext()
    {
        if (!ValidateCurrentStep()) return;
        if (CurrentStep < Steps.Count - 1)
        {
            CurrentStep++;
            UpdateStepState();
        }
    }

    [RelayCommand]
    private void GoPrevious()
    {
        if (CurrentStep > 0)
        {
            CurrentStep--;
            UpdateStepState();
        }
    }

    [RelayCommand]
    private void GoToStep(int step)
    {
        if (step >= 0 && step < Steps.Count)
        {
            CurrentStep = step;
            UpdateStepState();
        }
    }

    [RelayCommand]
    private async Task BrowseCsvFileAsync()
    {
        // File open dialog - handled in View code-behind using Ookii.Dialogs
        // This command is called from view after file is selected
    }

    [RelayCommand]
    private async Task AnalyzeCsvAsync()
    {
        if (string.IsNullOrWhiteSpace(CsvFilePath)) return;

        IsAnalyzingCsv = true;
        CsvAnalysisStatus = "Analyse du fichier CSV...";

        try
        {
            var config = BuildCsvConfig();
            var result = await _csvAnalysis.AnalyzeAsync(CsvFilePath, config);

            if (result.Success)
            {
                CsvColumns = new ObservableCollection<CsvColumnDefinition>(result.Columns);
                CsvPreviewRows = new ObservableCollection<string[]>(result.SampleRows.Take(20));
                CsvAnalysisStatus = $"Analyse terminée: {result.RowCount:N0} lignes, {result.Columns.Count} colonnes";

                // Auto-populate staging columns
                AutoPopulateStagingColumns(result.Columns);
            }
            else
            {
                CsvAnalysisStatus = "Erreur lors de l'analyse";
            }
        }
        catch (Exception ex)
        {
            CsvAnalysisStatus = $"Erreur: {ex.Message}";
        }
        finally
        {
            IsAnalyzingCsv = false;
        }
    }

    [RelayCommand]
    private void AddCalculatedColumn()
    {
        CalculatedColumns.Add(new CalculatedColumn
        {
            Name = $"col_calculee_{CalculatedColumns.Count + 1}",
            Language = TransformationLanguage.SQL,
            Expression = "-- Saisir l'expression SQL ou Python ici"
        });
    }

    [RelayCommand]
    private void RemoveCalculatedColumn(CalculatedColumn? col)
    {
        if (col is not null) CalculatedColumns.Remove(col);
    }

    [RelayCommand]
    private void AddDimension()
    {
        var dim = new DimensionStep
        {
            DimensionName = $"dim_nouvelle_{Dimensions.Count + 1}",
            LoadMode = DimensionLoadMode.Merge,
            HasSurrogateKey = true,
            SurrogateKeyName = "SK"
        };
        Dimensions.Add(dim);
        CurrentDimension = dim;
    }

    [RelayCommand]
    private void RemoveDimension(DimensionStep? dim)
    {
        if (dim is not null)
        {
            Dimensions.Remove(dim);
            if (CurrentDimension == dim)
                CurrentDimension = Dimensions.FirstOrDefault();
        }
    }

    [RelayCommand]
    private void AddDimensionJoin()
    {
        DimensionJoins.Add(new DimensionJoin
        {
            DimensionName = "nouvelle_dimension",
            IsRequired = true
        });
    }

    [RelayCommand]
    private void RemoveDimensionJoin(DimensionJoin? join)
    {
        if (join is not null) DimensionJoins.Remove(join);
    }

    [RelayCommand]
    private void AddEnvironment()
    {
        Environments.Add(new EnvironmentConfig
        {
            EnvironmentType = Core.Enums.Environment.DEV,
            SqlServerConnection = new SqlServerConnection
            {
                Server = "localhost",
                Database = "DataWarehouse_DEV",
                UseWindowsAuth = true
            }
        });
    }

    [RelayCommand]
    private void RemoveEnvironment(EnvironmentConfig? env)
    {
        if (env is not null) Environments.Remove(env);
    }

    [RelayCommand]
    private async Task SaveProjectAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            BuildProjectFromSteps();
            var validations = await _projectService.ValidateProjectAsync(Project);
            var errors = validations.Where(v => v.Severity == "Error").ToList();
            if (errors.Any())
            {
                ValidationErrors = new System.Collections.ObjectModel.ObservableCollection<string>(
                    errors.Select(e => e.Message));
                return;
            }

            if (Project.Id == Guid.Empty || !(await ExistsAsync(Project.Id)))
                Project = await _projectService.CreateProjectAsync(Project);
            else
                Project = await _projectService.UpdateProjectAsync(Project);

            // Raise saved event
            ProjectSaved?.Invoke(this, Project);
        }, "Sauvegarde du projet...");
    }

    [RelayCommand]
    private void SuggestIndexes()
    {
        // Auto-suggest indexes based on business keys and join columns
        var suggested = new List<IndexDefinition>();

        foreach (var bk in Dimensions.SelectMany(d => d.BusinessKeys).Distinct())
        {
            suggested.Add(new IndexDefinition
            {
                Name = $"IX_{OdsTableName}_{bk}",
                Type = IndexType.NonClustered,
                Columns = new List<string> { bk },
                IsSuggested = true
            });
        }

        foreach (var idx in suggested.Where(s => Indexes.All(i => i.Name != s.Name)))
            Indexes.Add(idx);
    }

    public event EventHandler<EtlProject>? ProjectSaved;

    private CsvIngestionStep BuildCsvConfig() => new()
    {
        FilePattern = Path.GetFileName(CsvFilePath),
        Delimiter = Project.CsvIngestion?.Delimiter ?? CsvDelimiter.Semicolon,
        Encoding = Project.CsvIngestion?.Encoding ?? Core.Enums.FileEncoding.UTF8,
        HasHeaders = Project.CsvIngestion?.HasHeaders ?? true
    };

    private void AutoPopulateStagingColumns(List<CsvColumnDefinition> columns)
    {
        StagingColumns.Clear();
        for (int i = 0; i < columns.Count; i++)
        {
            StagingColumns.Add(new StagingColumnMapping
            {
                SourceColumnName = columns[i].Name,
                TargetColumnName = columns[i].Name.Replace(" ", "_").Replace("-", "_"),
                DataType = "VARCHAR(4000)",
                IsSelected = true,
                SortOrder = i
            });
        }

        if (string.IsNullOrWhiteSpace(StagingTableName))
            StagingTableName = $"sta_{Path.GetFileNameWithoutExtension(CsvFilePath).ToLower().Replace(" ", "_")}";
    }

    private void BuildProjectFromSteps()
    {
        Project.Environments = Environments.ToList();

        Project.CsvIngestion = new CsvIngestionStep
        {
            FilePattern = Path.GetFileName(CsvFilePath),
            DetectedColumns = CsvColumns.ToList(),
            HasHeaders = true
        };

        Project.Staging = new StagingStep
        {
            TableName = StagingTableName,
            Schema = "sta",
            Columns = StagingColumns.ToList(),
            TruncateBeforeLoad = true
        };

        Project.OdsTransformation = new OdsStep
        {
            TableName = OdsTableName,
            Schema = "ods",
            Columns = OdsColumns.ToList(),
            FilterExpression = FilterExpression,
            CalculatedColumns = CalculatedColumns.ToList(),
            Indexes = Indexes.ToList()
        };

        Project.Dimensions = Dimensions.ToList();

        if (!string.IsNullOrWhiteSpace(FactTableName))
        {
            Project.FactTable = new FactStep
            {
                TableName = FactTableName,
                Schema = "fact",
                SourceSchema = "ods",
                SourceTable = OdsTableName,
                DimensionJoins = DimensionJoins.ToList(),
                Columns = FactColumns.ToList()
            };
        }

        Project.PostProcessing = new PostProcessingStep
        {
            MoveToOutputOnSuccess = MoveToOutputOnSuccess,
            RollbackOnError = RollbackOnError
        };
    }

    private void UpdateStepState()
    {
        CanGoPrevious = CurrentStep > 0;
        IsLastStep = CurrentStep == Steps.Count - 1;
        CanGoNext = !IsLastStep;
        CurrentStepTitle = Steps[CurrentStep].Title;

        foreach (var step in Steps)
            step.IsActive = step.Index == CurrentStep;
    }

    private bool ValidateCurrentStep()
    {
        ValidationErrors.Clear();

        return CurrentStep switch
        {
            0 => ValidateStep0(),
            1 => true, // CSV is optional
            2 => ValidateStep2(),
            _ => true
        };
    }

    private bool ValidateStep0()
    {
        if (string.IsNullOrWhiteSpace(Project.Name))
        {
            ValidationErrors.Add("Le nom du projet est obligatoire.");
            return false;
        }
        return true;
    }

    private bool ValidateStep2()
    {
        if (string.IsNullOrWhiteSpace(StagingTableName))
        {
            ValidationErrors.Add("Le nom de la table staging est obligatoire.");
            return false;
        }
        return true;
    }

    private async Task<bool> ExistsAsync(Guid id)
    {
        try
        {
            var p = await _projectService.GetProjectAsync(id);
            return p is not null;
        }
        catch { return false; }
    }
}

public class WizardStep : ObservableObject
{
    public int Index { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    private bool _isActive;
    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    private bool _isCompleted;
    public bool IsCompleted
    {
        get => _isCompleted;
        set => SetProperty(ref _isCompleted, value);
    }
}
