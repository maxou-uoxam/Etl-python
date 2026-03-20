using EtlManager.Business.Services;
using EtlManager.Core.Enums;
using EtlManager.Core.Models;
using FluentAssertions;
using Xunit;

namespace EtlManager.Tests;

public class CodeGeneratorTests
{
    private readonly CodeGeneratorService _sut = new();

    [Fact]
    public void GenerateStagingCreateTable_ShouldIncludeAllSelectedColumns()
    {
        // Arrange
        var step = new StagingStep
        {
            TableName = "sta_clients",
            Schema = "sta",
            Columns = new List<StagingColumnMapping>
            {
                new() { TargetColumnName = "id_client", DataType = "VARCHAR(4000)", IsSelected = true, SortOrder = 0 },
                new() { TargetColumnName = "nom", DataType = "VARCHAR(4000)", IsSelected = true, SortOrder = 1 },
                new() { TargetColumnName = "email", DataType = "VARCHAR(4000)", IsSelected = false, SortOrder = 2 }
            }
        };

        // Act
        var sql = _sut.GenerateStagingCreateTable(step, "[sta].[sta_clients]");

        // Assert
        sql.Should().Contain("[id_client]");
        sql.Should().Contain("[nom]");
        sql.Should().NotContain("[email]");  // Not selected
        sql.Should().Contain("CREATE TABLE [sta].[sta_clients]");
    }

    [Fact]
    public void GenerateStagingCreateTable_ShouldIncludeTruncateWhenEnabled()
    {
        var step = new StagingStep { TableName = "t", Schema = "sta", TruncateBeforeLoad = true };
        var sql = _sut.GenerateStagingCreateTable(step, "[sta].[t]");
        sql.Should().Contain("TRUNCATE TABLE");
    }

    [Fact]
    public void GenerateStagingCreateTable_ShouldNotIncludeTruncateWhenDisabled()
    {
        var step = new StagingStep { TableName = "t", Schema = "sta", TruncateBeforeLoad = false };
        var sql = _sut.GenerateStagingCreateTable(step, "[sta].[t]");
        sql.Should().NotContain("TRUNCATE TABLE");
    }

    [Fact]
    public void GenerateDimensionMerge_InsertMode_ShouldGenerateInsertStatement()
    {
        var dim = new DimensionStep
        {
            DimensionName = "dim_clients",
            Schema = "dim",
            SourceSchema = "ods",
            SourceTable = "ods_clients",
            LoadMode = DimensionLoadMode.Insert,
            HasSurrogateKey = true,
            SurrogateKeyName = "SK_client",
            BusinessKeys = new List<string> { "id_client" },
            Columns = new List<DimensionColumnMapping>
            {
                new() { SourceColumn = "id_client", TargetColumn = "id_client", IsSelected = true },
                new() { SourceColumn = "nom_client", TargetColumn = "nom_client", IsSelected = true }
            }
        };

        var sql = _sut.GenerateDimensionMerge(dim);

        sql.Should().Contain("INSERT INTO");
        sql.Should().Contain("[dim].[dim_clients]");
        sql.Should().Contain("NOT EXISTS");
        sql.Should().NotContain("MERGE INTO");
    }

    [Fact]
    public void GenerateDimensionMerge_MergeMode_ShouldGenerateMergeStatement()
    {
        var dim = new DimensionStep
        {
            DimensionName = "dim_produits",
            Schema = "dim",
            SourceSchema = "ods",
            SourceTable = "ods_produits",
            LoadMode = DimensionLoadMode.Merge,
            HasSurrogateKey = true,
            SurrogateKeyName = "SK_produit",
            BusinessKeys = new List<string> { "code_produit" },
            MonitoredColumns = new List<string> { "libelle", "prix" },
            Columns = new List<DimensionColumnMapping>
            {
                new() { SourceColumn = "code_produit", TargetColumn = "code_produit", IsSelected = true },
                new() { SourceColumn = "libelle", TargetColumn = "libelle", IsSelected = true },
                new() { SourceColumn = "prix", TargetColumn = "prix", IsSelected = true }
            }
        };

        var sql = _sut.GenerateDimensionMerge(dim);

        sql.Should().Contain("MERGE INTO");
        sql.Should().Contain("[dim].[dim_produits]");
        sql.Should().Contain("WHEN MATCHED");
        sql.Should().Contain("WHEN NOT MATCHED BY TARGET");
        sql.Should().Contain("code_produit");
    }

    [Fact]
    public void GenerateFactInsert_ShouldIncludeAllDimensionJoins()
    {
        var fact = new FactStep
        {
            TableName = "fait_ventes",
            Schema = "fact",
            SourceSchema = "ods",
            SourceTable = "ods_ventes",
            DimensionJoins = new List<DimensionJoin>
            {
                new()
                {
                    DimensionName = "dim_clients",
                    DimensionSchema = "dim",
                    SurrogateKeyColumn = "SK_client",
                    IsRequired = true,
                    JoinKeys = new List<JoinKeyPair> { new() { SourceColumn = "id_client", DimensionColumn = "id_client" } }
                },
                new()
                {
                    DimensionName = "dim_produits",
                    DimensionSchema = "dim",
                    SurrogateKeyColumn = "SK_produit",
                    IsRequired = false,
                    JoinKeys = new List<JoinKeyPair> { new() { SourceColumn = "code_produit", DimensionColumn = "code_produit" } }
                }
            },
            Columns = new List<FactColumnMapping>
            {
                new() { SourceColumn = "montant_ht", TargetColumn = "montant_ht", DataType = DataType.Decimal, IsSelected = true }
            }
        };

        var sql = _sut.GenerateFactInsert(fact);

        sql.Should().Contain("INNER JOIN [dim].[dim_clients]");
        sql.Should().Contain("LEFT JOIN [dim].[dim_produits]");
        sql.Should().Contain("[SK_client]");
        sql.Should().Contain("[SK_produit]");
        sql.Should().Contain("[montant_ht]");
    }

    [Fact]
    public void GenerateOdsTransformation_ShouldApplyTypeCasting()
    {
        var ods = new OdsStep
        {
            TableName = "ods_clients",
            Schema = "ods",
            Columns = new List<OdsColumnMapping>
            {
                new() { SourceColumn = "id", TargetColumn = "id_client", DetectedType = DataType.Int, IsSelected = true },
                new() { SourceColumn = "montant", TargetColumn = "montant_ht", DetectedType = DataType.Decimal, Precision = 18, Scale = 2, IsSelected = true },
                new() { SourceColumn = "date_commande", TargetColumn = "date_commande", DetectedType = DataType.DateTime, IsSelected = true }
            }
        };

        var sql = _sut.GenerateOdsTransformation(ods, "[sta].[sta_clients]", "[ods].[ods_clients]");

        sql.Should().Contain("TRY_CAST");
        sql.Should().Contain("INT");
        sql.Should().Contain("DECIMAL(18,2)");
        sql.Should().Contain("DATETIME2");
    }
}
