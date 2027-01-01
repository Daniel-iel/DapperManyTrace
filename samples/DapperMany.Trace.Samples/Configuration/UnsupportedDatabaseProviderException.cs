namespace DapperMany.Trace.Sample.Configuration;

/// <summary>Raised when the sample application cannot resolve a database provider.</summary>
public sealed class UnsupportedDatabaseProviderException : ArgumentException
{
    /// <summary>Initializes an unsupported-provider exception.</summary>
    /// <param name="provider">The unsupported provider name.</param>
    public UnsupportedDatabaseProviderException(string provider)
        : base(
            $"Unsupported DATATRACE_DB provider '{provider}'. Use sqlite, sqlserver, postgres, or mysql.",
            nameof(provider))
    {
    }
}
