using DapperMany.Trace.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace DapperMany.Trace.Tests;

public sealed class QueryGeneratorTests
{
    [Fact]
    public void Generate_OneDapperInvocation_ProducesCatalogAndMetadata()
    {
        var source = """
            using Dapper;
            namespace Dapper
            {
                public static class SqlMapper
                {
                    public static void Query(this System.Data.IDbConnection connection, string sql) { }
                }
            }
            class Repository
            {
                void Run(System.Data.IDbConnection connection)
                {
                    connection.Query("SELECT 1");
                }
            }
            """;

        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
            .Select(assembly => MetadataReference.CreateFromFile(assembly.Location))
            .Cast<MetadataReference>()
            .Append(MetadataReference.CreateFromFile(
                typeof(System.Data.IDbConnection).Assembly.Location))
            .Distinct()
            .ToArray();
        var compilation = CSharpCompilation.Create(
            assemblyName: "Dapper",
            syntaxTrees: new[] { syntaxTree },
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new QueryMonitorGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out var outputCompilation,
            out var diagnostics);

        var runResult = driver.GetRunResult();
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Assert.Equal(2, runResult.Results.Single().GeneratedSources.Length);
        Assert.Contains(
            runResult.Results.Single().GeneratedSources,
            generated => generated.HintName == "QueryMonitorCatalog.g.cs");
        Assert.Contains(
            runResult.Results.Single().GeneratedSources,
            generated => generated.HintName == "QueryMonitorCallMetadata.g.cs");
        Assert.DoesNotContain(outputCompilation.GetDiagnostics(), diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void Generate_NoDapperInvocation_ProducesEmptyMetadataAndCatalog()
    {
        var syntaxTree = CSharpSyntaxTree.ParseText("class Repository { void Run() { } }");
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
            .Select(assembly => MetadataReference.CreateFromFile(assembly.Location))
            .Cast<MetadataReference>()
            .Append(MetadataReference.CreateFromFile(
                typeof(System.Data.IDbConnection).Assembly.Location))
            .Distinct()
            .ToArray();
        var compilation = CSharpCompilation.Create(
            assemblyName: "Test",
            syntaxTrees: new[] { syntaxTree },
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new QueryMonitorGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var metadataSource = driver.GetRunResult().Results.Single().GeneratedSources
            .Single(generated => generated.HintName == "QueryMonitorCallMetadata.g.cs");
        Assert.DoesNotContain(metadataSource.SourceText.ToString(), "Query|");
        Assert.DoesNotContain(outputCompilation.GetDiagnostics(), diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    }
}
