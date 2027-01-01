using DapperMany.Trace.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DapperMany.Trace.Tests;

public sealed class DapperCodeFixTests
{
    [Theory]
    [InlineData("Query", "Track")]
    [InlineData("QueryAsync", "TrackAsync")]
    [InlineData("Execute", "Track")]
    [InlineData("ExecuteAsync", "TrackAsync")]
    public void TryCreateReplacement_InstanceCall_CreatesExpectedWrapper(string operation, string expectedTrack)
    {
        var source = $$"""
            using Dapper;
            namespace Dapper
            {
                public static class SqlMapper
                {
                    public static void {{operation}}(this System.Data.IDbConnection connection, string sql, object? param = null) { }
                }
            }
            class Repository
            {
                void Run(System.Data.IDbConnection connection)
                {
                    connection.{{operation}}("SELECT 1", new { Id = 10 });
                }
            }
            """;

        var (invocation, semanticModel) = GetInvocation(source);

        var created = DapperQueryCodeFixProvider.TryCreateReplacement(
            invocation,
            semanticModel,
            out var replacement);

        Assert.True(created);
        Assert.Contains($"QueryMonitor.{expectedTrack}", replacement);
        Assert.Contains("operation: \"" + operation + "\"", replacement);
        Assert.Contains("parameters: new", replacement);
        Assert.Contains("connection." + operation, replacement);
    }

    [Fact]
    public void TryCreateReplacement_DynamicSql_ReturnsFalse()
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
                    connection.Query(BuildSql());
                }
                string BuildSql() => "SELECT 1";
            }
            """;

        var (invocation, semanticModel) = GetInvocation(source);

        var created = DapperQueryCodeFixProvider.TryCreateReplacement(
            invocation,
            semanticModel,
            out _);

        Assert.False(created);
    }

    [Fact]
    public void TryCreateReplacement_NamedArguments_PreservesNamedSqlAndParameters()
    {
        var source = """
            using Dapper;
            namespace Dapper
            {
                public static class SqlMapper
                {
                    public static void Query(this System.Data.IDbConnection connection, string sql, object? param = null) { }
                }
            }
            class Repository
            {
                void Run(System.Data.IDbConnection connection)
                {
                    connection.Query(param: new { Id = 10 }, sql: "SELECT 1");
                }
            }
            """;

        var (invocation, semanticModel) = GetInvocation(source);

        var created = DapperQueryCodeFixProvider.TryCreateReplacement(
            invocation,
            semanticModel,
            out var replacement);

        Assert.True(created);
        Assert.Contains("sql: \"SELECT 1\"", replacement);
        Assert.Contains("parameters: new", replacement);
    }

    private static (InvocationExpressionSyntax Invocation, SemanticModel SemanticModel) GetInvocation(string source)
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
        var tree = compilation.SyntaxTrees.Single();
        var invocation = tree.GetRoot()
            .DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .First(node => node.Expression.ToString().Contains("Query") ||
                           node.Expression.ToString().Contains("Execute"));
        var semanticModel = compilation.GetSemanticModel(tree);
        return (invocation, semanticModel);
    }
}
