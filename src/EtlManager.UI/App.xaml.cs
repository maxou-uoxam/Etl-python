using EtlManager.Business.Services;
using EtlManager.Core.Interfaces;
using EtlManager.UI.ViewModels.Projects;
using EtlManager.Data.Context;
using EtlManager.Data.Repositories;
using EtlManager.UI.ViewModels;
using EtlManager.UI.ViewModels.Projects;
using EtlManager.UI.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using System.IO;
using System.Windows;

namespace EtlManager.UI;

public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        // Configure Serilog
        var logPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EtlManager", "logs", "etl-.log");

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(logPath, rollingInterval: RollingInterval.Day,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        _host = Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                // Database
                var dbPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "EtlManager", "etl-manager.db");
                Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

                services.AddDbContext<EtlDbContext>(opts =>
                    opts.UseSqlite($"Data Source={dbPath}"));

                // Repositories
                services.AddScoped<IProjectRepository, ProjectRepository>();
                services.AddScoped<IExecutionRepository, ExecutionRepository>();

                // Business Services
                services.AddSingleton<IYamlSerializationService, YamlSerializationService>();
                services.AddSingleton<IEncryptionService, EncryptionService>();
                services.AddSingleton<ICodeGeneratorService, CodeGeneratorService>();
                services.AddScoped<IProjectService, ProjectService>();
                services.AddScoped<IDocumentationService, DocumentationService>();
                services.AddScoped<ICsvAnalysisService, CsvAnalysisService>();
                services.AddScoped<IConnectionService, ConnectionService>();

                // ViewModels
                services.AddTransient<MainWindowViewModel>();
                services.AddTransient<ProjectListViewModel>();
                services.AddTransient<ProjectWizardViewModel>();
                services.AddTransient<DashboardViewModel>();

                // Main Window
                services.AddSingleton<MainWindow>();
            })
            .Build();

        await _host.StartAsync();

        // Apply database migrations
        using var scope = _host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EtlDbContext>();
        await db.Database.EnsureCreatedAsync();

        // Show main window
        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.DataContext = _host.Services.GetRequiredService<MainWindowViewModel>();
        mainWindow.Show();

        base.OnStartup(e);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }
        Log.CloseAndFlush();
        base.OnExit(e);
    }

    public static T GetService<T>() where T : notnull
    {
        var host = ((App)Current)._host!;
        return host.Services.GetRequiredService<T>();
    }
}
