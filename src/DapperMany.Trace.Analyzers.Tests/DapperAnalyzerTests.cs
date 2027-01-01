using System.Collections.Immutable;
using DapperMany.Trace.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DapperMany.Trace.Tests;

public sealed class DapperAnalyzerTests
{
    [Theory]
    [InlineData("Query")]
    [InlineData("QueryAsync")]
    [InlineData("QueryFirst")]
    [InlineData("QueryFirstOrDefaultAsync")]
    [InlineData("Execute")]
    [InlineData("ExecuteAsync")]
    [InlineData("ExecuteScalar")]
    [InlineData("ExecuteScalarAsync")]
    public void DapperOperation_ReportsCG001(string operation)
    {
        var source = $$"""
            using Dapper;

            namespace Dapper
            {
                public static class SqlMapper
                {
                    public static void {{operation}}(this System.Data.IDbConnection connection, string sql) { }
                }
            }

            class Repository
            {
                void Run(System.Data.IDbConnection connection)
                {
                    connection.{{operation}}("SELECT 1");
                }
            }
            """;

        var diagnostics = Analyze(source);

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "CG001");
    }

    [Fact]
    public void LookalikeNamespace_DoesNotReportCG001()
    {
        var source = """
            namespace NotDapper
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

        var diagnostics = Analyze(source);

        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == "CG001");
    }

    [Fact]
    public void InstrumentedCall_DoesNotReportCG001()
    {
        var source = """
            class QueryMonitor
            {
                public static void Track(System.Data.IDbConnection connection, string sql, string operation, System.Func<int> execution) { }
            }

            class Repository
            {
                void Run(System.Data.IDbConnection connection)
                {
                    QueryMonitor.Track(connection, "SELECT 1", "ExecuteScalar", () => 1);
                }
            }
            """;

        var diagnostics = Analyze(source);

        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == "CG001");
    }

    private static ImmutableArray<Diagnostic> Analyze(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
            .Select(assembly => MetadataReference.CreateFromFile(assembly.Location))
            .Cast<MetadataReference>()
            .ToArray();

        var compilation = CSharpCompilation.Create(
            assemblyName: "Dapper",
            syntaxTrees: new[] { syntaxTree },
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var compilationWithAnalyzers = compilation.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(new DapperQueryAnalyzer()));

        return compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult();
    }
}
