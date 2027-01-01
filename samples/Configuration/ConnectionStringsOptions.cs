namespace DapperMany.Trace.Sample.Configuration;

public sealed class ConnectionStringsOptions
{
    public string Sqlite { get; init; } = "Data Source=:memory:";
    public string SqlServer { get; init; } = "";
    public string Postgres { get; init; } = "";
    public string MySql { get; init; } = "";
}
