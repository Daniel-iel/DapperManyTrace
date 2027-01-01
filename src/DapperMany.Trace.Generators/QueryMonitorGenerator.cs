using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DapperMany.Trace.Generators;

/// <summary>
/// Generates metadata catalogs for Dapper operations recognized by the DataTrace solution.
/// </summary>
[Generator]
public sealed class QueryMonitorGenerator : IIncrementalGenerator
{
    private static readonly ImmutableHashSet<string> SupportedOperations =
        ImmutableHashSet.Create(
            "Query", "QueryAsync",
            "QueryFirst", "QueryFirstAsync",
            "QueryFirstOrDefault", "QueryFirstOrDefaultAsync",
            "QuerySingle", "QuerySingleAsync",
            "QuerySingleOrDefault", "QuerySingleOrDefaultAsync",
            "Execute", "ExecuteAsync",
            "ExecuteScalar", "ExecuteScalarAsync");

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var calls = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is InvocationExpressionSyntax,
            static (syntaxContext, cancellationToken) =>
            {
                var invocation = (InvocationExpressionSyntax)syntaxContext.Node;
                var symbol = syntaxContext.SemanticModel
                    .GetSymbolInfo(invocation, cancellationToken).Symbol as IMethodSymbol;

                if (symbol is null ||
                    !SupportedOperations.Contains(symbol.Name))
                {
                    return null;
                }

                var containingType = symbol.ContainingType;
                if (containingType is null ||
                    containingType.ContainingNamespace.ToDisplayString() != "Dapper" ||
                    !string.Equals(containingType.ContainingAssembly?.Name, "Dapper",
                        System.StringComparison.Ordinal))
                {
                    return null;
                }

                var location = invocation.GetLocation();
                var lineSpan = location.GetLineSpan();
                return $"{symbol.Name}|{lineSpan.StartLinePosition.Line + 1}";
            }).Where(static item => item is not null).Collect();

        context.RegisterSourceOutput(calls, static (productionContext, collected) =>
        {
            var catalog = new StringBuilder();
            catalog.AppendLine("namespace DapperMany.Trace.Generated;");
            catalog.AppendLine();
            catalog.AppendLine("internal static class QueryMonitorCatalog");
            catalog.AppendLine("{");
            catalog.AppendLine("    public static readonly string[] Methods =");
            catalog.AppendLine("    [");

            foreach (var operation in SupportedOperations.OrderBy(static item => item))
            {
                catalog.AppendLine($"        \"{operation}\",");
            }

            catalog.AppendLine("    ];");
            catalog.AppendLine("}");
            productionContext.AddSource("QueryMonitorCatalog.g.cs", catalog.ToString());

            var metadata = new StringBuilder();
            metadata.AppendLine("namespace DapperMany.Trace.Generated;");
            metadata.AppendLine();
            metadata.AppendLine("internal static class QueryMonitorCallMetadata");
            metadata.AppendLine("{");
            metadata.AppendLine("    public static readonly string[] Calls =");
            metadata.AppendLine("    [");
            foreach (var call in collected)
            {
                if (call is not null)
                {
                    metadata.AppendLine($"        \"{call}\",");
                }
            }

            metadata.AppendLine("    ];");
            metadata.AppendLine("}");
            productionContext.AddSource("QueryMonitorCallMetadata.g.cs", metadata.ToString());
        });
    }
}
