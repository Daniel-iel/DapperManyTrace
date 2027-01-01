using Microsoft.CodeAnalysis;

namespace DapperMany.Trace.Analyzers.Diagnostics;

public static class CG001
{
    public static readonly DiagnosticDescriptor Descriptor = new(
        id: "CG001",
        title: "Dapper query is not monitored",
        messageFormat: "Dapper query is not monitored. Consider wrapping this invocation with QueryMonitor.",
        category: "DapperMany.Trace",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        customTags: WellKnownDiagnosticTags.Unnecessary);
}
