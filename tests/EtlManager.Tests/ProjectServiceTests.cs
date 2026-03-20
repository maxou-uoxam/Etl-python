using EtlManager.Business.Services;
using EtlManager.Core.Enums;
using EtlManager.Core.Interfaces;
using EtlManager.Core.Models;
using FluentAssertions;
using Moq;
using Xunit;
using Microsoft.Extensions.Logging.Abstractions;

namespace EtlManager.Tests;

public class ProjectServiceTests
{
    private readonly Mock<IProjectRepository> _repoMock = new();
    private readonly Mock<ICodeGeneratorService> _codeGenMock = new();
    private readonly YamlSerializationService _yaml = new();
    private readonly ProjectService _sut;

    public ProjectServiceTests()
    {
        _sut = new ProjectService(
            _repoMock.Object,
            _yaml,
            _codeGenMock.Object,
            NullLogger<ProjectService>.Instance);
    }

    [Fact]
    public async Task CreateProjectAsync_ShouldThrow_WhenNameIsEmpty()
    {
        var project = new EtlProject { Name = "" };
        var act = () => _sut.CreateProjectAsync(project);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*validation*");
    }

    [Fact]
    public async Task CreateProjectAsync_ShouldCallRepository_WhenValid()
    {
        var project = new EtlProject { Name = "Test ETL", CreatedBy = "user" };
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<EtlProject>(), default))
                 .ReturnsAsync(project);

        var result = await _sut.CreateProjectAsync(project);

        result.Should().NotBeNull();
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<EtlProject>(), default), Times.Once);
    }

    [Fact]
    public async Task ValidateProjectAsync_ShouldReturnError_WhenNoEnvironments()
    {
        var project = new EtlProject { Name = "Test", Environments = new() };

        var errors = await _sut.ValidateProjectAsync(project);

        errors.Should().Contain(e => e.PropertyName == "Environments" && e.Severity == "Warning");
    }

    [Fact]
    public async Task ValidateProjectAsync_ShouldReturnError_WhenMergeDimHasNoBusinessKey()
    {
        var project = new EtlProject
        {
            Name = "Test",
            Dimensions = new List<DimensionStep>
            {
                new()
                {
                    DimensionName = "dim_test",
                    LoadMode = DimensionLoadMode.Merge,
                    BusinessKeys = new List<string>()  // Empty!
                }
            }
        };

        var errors = await _sut.ValidateProjectAsync(project);

        errors.Should().Contain(e =>
            e.Severity == "Error" && e.Message.Contains("business key"));
    }

    [Fact]
    public void ExportToYaml_ShouldProduceValidYaml()
    {
        var project = new EtlProject
        {
            Name = "Projet Ventes",
            Description = "Pipeline ventes mensuel",
            SourceProduct = "CRM",
            Staging = new StagingStep { TableName = "sta_ventes", Schema = "sta" },
            Dimensions = new List<DimensionStep>
            {
                new() { DimensionName = "dim_clients", LoadMode = DimensionLoadMode.Merge }
            }
        };

        var yaml = _yaml.Serialize(project);

        yaml.Should().Contain("name: Projet Ventes");
        yaml.Should().Contain("sourceProduct: CRM");
        yaml.Should().Contain("tableName: sta_ventes");
        yaml.Should().NotContain("null");

        // Round-trip
        var deserialized = _yaml.Deserialize<EtlProject>(yaml);
        deserialized.Name.Should().Be("Projet Ventes");
        deserialized.Dimensions.Should().HaveCount(1);
    }
}
