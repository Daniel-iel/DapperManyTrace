namespace DapperMany.Trace.Sample.Configuration;

public sealed class DataTraceSampleSettings
{
    public string Provider { get; init; } = "sqlite";
    public ConnectionStringsOptions ConnectionStrings { get; init; } = new();
}
