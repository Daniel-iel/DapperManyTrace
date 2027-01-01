using System;
using System.Collections.Immutable;
using DapperMany.Trace.Analyzers.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DapperMany.Trace.Analyzers;

/// <summary>
/// Reports Dapper invocations that are not wrapped with the DataTrace query monitor.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DapperQueryAnalyzer : DiagnosticAnalyzer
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
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(CG001.Descriptor);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    /// <summary>Analyzes an invocation and reports it when it is an uninstrumented Dapper query.</summary>
    /// <param name="context">The Roslyn syntax-node analysis context.</param>
    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (IsInsideQueryMonitor(invocation))
        {
            return;
        }

        var symbol = context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol as IMethodSymbol;
        if (symbol is null || !SupportedOperations.Contains(symbol.Name))
        {
            return;
        }

        var containingType = symbol.ContainingType;
        if (containingType is null ||
            containingType.ContainingNamespace?.ToDisplayString() != "Dapper")
        {
            return;
        }

        var assemblyName = containingType.ContainingAssembly?.Name;
        if (!string.Equals(assemblyName, "Dapper", StringComparison.Ordinal))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            CG001.Descriptor,
            invocation.GetLocation()));
    }

    /// <summary>Determines whether an invocation is already inside a QueryMonitor tracking call.</summary>
    /// <param name="invocation">The invocation to inspect.</param>
    /// <returns><see langword="true"/> when the invocation is already instrumented; otherwise <see langword="false"/>.</returns>
    private static bool IsInsideQueryMonitor(InvocationExpressionSyntax invocation)
    {
        foreach (var ancestor in invocation.Ancestors())
        {
            if (ancestor is InvocationExpressionSyntax outerInvocation &&
                outerInvocation.Expression.ToString().Contains("QueryMonitor.Track"))
            {
                return true;
            }
        }

        return false;
    }
}
