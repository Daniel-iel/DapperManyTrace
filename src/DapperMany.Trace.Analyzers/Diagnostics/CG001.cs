using Microsoft.CodeAnalysis;

namespace DapperMany.Trace.Analyzers.Diagnostics;

/// <summary>
/// Defines the diagnostic reported for Dapper calls that are not monitored.
/// </summary>
public static class CG001
{
    /// <summary>Gets the descriptor for the CG001 diagnostic.</summary>
    public static readonly DiagnosticDescriptor Descriptor = new(
        id: "CG001",
        title: "Dapper query is not monitored",
        messageFormat: "Dapper query is not monitored. Consider wrapping this invocation with QueryMonitor.",
        category: "DapperMany.Trace",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        customTags: WellKnownDiagnosticTags.Unnecessary);
}
