using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DapperMany.Trace.Analyzers.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DapperMany.Trace.Analyzers;

/// <summary>
/// Provides code fixes that wrap Dapper invocations with QueryMonitor tracking calls.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DapperQueryCodeFixProvider))]
[Shared]
public sealed class DapperQueryCodeFixProvider : CodeFixProvider
{
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(CG001.Descriptor.Id);

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() =>
        WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics.First();
        var invocation = root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<InvocationExpressionSyntax>();
        if (invocation is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Instrument with QueryMonitor",
                createChangedDocument: cancellationToken =>
                    ApplyFixAsync(context.Document, invocation, cancellationToken),
                equivalenceKey: "Instrument with QueryMonitor"),
            diagnostic);
    }

    /// <summary>Creates a document in which the selected Dapper invocation is instrumented.</summary>
    /// <param name="document">The source document to update.</param>
    /// <param name="invocation">The invocation to replace.</param>
    /// <param name="cancellationToken">A cancellation token for the operation.</param>
    /// <returns>The updated document, or the original document when no safe replacement is available.</returns>
    private static async Task<Document> ApplyFixAsync(
        Document document,
        InvocationExpressionSyntax invocation,
        CancellationToken cancellationToken)
    {
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (semanticModel is null || root is null)
        {
            return document;
        }

        if (!TryCreateReplacement(invocation, semanticModel, out var replacement))
        {
            return document;
        }

        var replacementExpression = SyntaxFactory.ParseExpression(replacement)
            .WithTriviaFrom(invocation);
        var newRoot = root.ReplaceNode(invocation, replacementExpression);
        return document.WithSyntaxRoot(newRoot);
    }

    /// <summary>
    /// Creates a QueryMonitor replacement expression for a Dapper invocation.
    /// </summary>
    /// <param name="invocation">The Dapper invocation to replace.</param>
    /// <param name="semanticModel">The semantic model for the source document.</param>
    /// <param name="replacement">The replacement expression when creation succeeds.</param>
    /// <returns><see langword="true"/> when a replacement can be created safely; otherwise <see langword="false"/>.</returns>
    public static bool TryCreateReplacement(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        out string replacement)
    {
        replacement = "";

        var symbol = semanticModel.GetSymbolInfo(invocation).Symbol as IMethodSymbol;
        if (symbol is null)
        {
            return false;
        }

        var operation = symbol.Name;
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count == 0)
        {
            return false;
        }

        var memberAccess = invocation.Expression as MemberAccessExpressionSyntax;
        ExpressionSyntax? connection;
        ExpressionSyntax? sql;
        ExpressionSyntax? parameters = null;

        if (memberAccess is not null)
        {
            connection = memberAccess.Expression;
            sql = FindArgument(arguments, "sql", "commandText", 0);
            parameters = FindArgument(arguments, "param", "parameters", 1);
        }
        else
        {
            connection = FindArgument(arguments, "connection", null, 0);
            sql = FindArgument(arguments, "sql", "commandText", 1);
            parameters = FindArgument(arguments, "param", "parameters", 2);
        }

        if (connection is null || sql is null || !IsSafeSqlExpression(sql))
        {
            return false;
        }

        var trackMethod = operation.EndsWith("Async", System.StringComparison.Ordinal)
            ? "TrackAsync"
            : "Track";
        var original = invocation.ToFullString();
        var parameterSuffix = parameters is null
            ? ""
            : $", parameters: {parameters.WithoutTrivia().ToFullString()}";

        replacement =
            $"QueryMonitor.{trackMethod}(" +
            $"connection: {connection.WithoutTrivia().ToFullString()}, " +
            $"sql: {sql.WithoutTrivia().ToFullString()}, " +
            $"operation: \"{operation}\", " +
            $"execution: () => {original}" +
            parameterSuffix +
            ")";
        return true;
    }

    /// <summary>Finds a named invocation argument or falls back to a positional argument.</summary>
    /// <param name="arguments">The argument list to search.</param>
    /// <param name="primaryName">The preferred argument name.</param>
    /// <param name="secondaryName">An optional secondary argument name.</param>
    /// <param name="fallbackIndex">The positional argument index to use as fallback.</param>
    /// <returns>The matching argument expression, or <see langword="null"/>.</returns>
    private static ExpressionSyntax? FindArgument(
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        string primaryName,
        string? secondaryName,
        int fallbackIndex)
    {
        foreach (var argument in arguments)
        {
            var name = argument.NameColon?.Name.Identifier.ValueText;
            if (string.Equals(name, primaryName, System.StringComparison.Ordinal) ||
                (secondaryName is not null &&
                 string.Equals(name, secondaryName, System.StringComparison.Ordinal)))
            {
                return argument.Expression;
            }
        }

        return fallbackIndex >= 0 && fallbackIndex < arguments.Count
            ? arguments[fallbackIndex].Expression
            : null;
    }

    /// <summary>Determines whether an SQL expression is safe to reuse without rewriting.</summary>
    /// <param name="expression">The SQL expression to inspect.</param>
    /// <returns><see langword="true"/> for supported literal or member expressions; otherwise <see langword="false"/>.</returns>
    private static bool IsSafeSqlExpression(ExpressionSyntax expression)
    {
        return expression is LiteralExpressionSyntax ||
               expression is IdentifierNameSyntax ||
               expression is MemberAccessExpressionSyntax;
    }
}
