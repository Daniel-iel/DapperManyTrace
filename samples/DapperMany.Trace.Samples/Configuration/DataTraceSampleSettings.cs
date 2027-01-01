namespace DapperMany.Trace.Sample.Configuration;

/// <summary>Contains the sample-specific DataTrace configuration section.</summary>
public sealed class DataTraceSampleSettings
{
    /// <summary>Gets or initializes the database provider name.</summary>
    public string Provider { get; init; } = "sqlite";
    /// <summary>Gets or initializes the connection string settings.</summary>
    public ConnectionStringsOptions ConnectionStrings { get; init; } = new();
}
