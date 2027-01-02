namespace DapperMany.Trace.Sample.Configuration;

/// <summary>Contains connection strings for the database providers supported by the sample.</summary>
public sealed class ConnectionStringsOptions
{
    /// <summary>Gets or initializes the SQLite connection string.</summary>
    public string Sqlite { get; init; } = "Data Source=:memory:";
    /// <summary>Gets or initializes the SQL Server connection string.</summary>
    public string SqlServer { get; init; } = "";
    /// <summary>Gets or initializes the PostgreSQL connection string.</summary>
    public string Postgres { get; init; } = "";
    /// <summary>Gets or initializes the MySQL connection string.</summary>
    public string MySql { get; init; } = "";
}
