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

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DapperQueryCodeFixProvider))]
[Shared]
public sealed class DapperQueryCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(CG001.Descriptor.Id);

    public override FixAllProvider GetFixAllProvider() =>
        WellKnownFixAllProviders.BatchFixer;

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

    private static bool IsSafeSqlExpression(ExpressionSyntax expression)
    {
        return expression is LiteralExpressionSyntax ||
               expression is IdentifierNameSyntax ||
               expression is MemberAccessExpressionSyntax;
    }
}
