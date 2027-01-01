namespace DapperMany.Trace.Sample.Configuration;

public sealed class UnsupportedDatabaseProviderException : ArgumentException
{
    public UnsupportedDatabaseProviderException(string provider)
        : base(
            $"Unsupported DATATRACE_DB provider '{provider}'. Use sqlite, sqlserver, postgres, or mysql.",
            nameof(provider))
    {
    }
}
