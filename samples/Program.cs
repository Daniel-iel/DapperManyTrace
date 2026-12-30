using System.Data.Common;
using CodeGenerator.QueryMonitor;
using CodeGenerator.QueryMonitor.Sinks;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using Npgsql;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

var dataTrace = new DataTraceOptions();
configuration.GetSection("DataTrace").Bind(dataTrace);
QueryMonitor.Options = dataTrace.ToQueryMonitorOptions();

var sinks = new List<IQueryMonitorSink>
{
    new ConsoleQueryMonitorSink()
};

switch (dataTrace.Output.Trim().ToLowerInvariant())
{
    case "csv":
        sinks.Add(new CsvFileQueryMonitorSink("datatrace.csv"));
        break;
    case "excel":
        sinks.Add(new ExcelHtmlQueryMonitorSink("datatrace.xls"));
        break;
    default:
        sinks.Add(new JsonFileQueryMonitorSink("datatrace.jsonl"));
        break;
}

if (dataTrace.Dashboard)
{
    sinks.Add(new HtmlDashboardQueryMonitorSink("datatrace-dashboard.html"));
}

QueryMonitor.Sink = new CompositeSink(sinks);

var provider = (Environment.GetEnvironmentVariable("DATATRACE_DB") ?? "sqlite")
    .Trim()
    .ToLowerInvariant();

var (innerConnection, slowSql) = CreateConnection(provider, configuration);
await using var connection = new DataTraceDbConnection(innerConnection);
await connection.OpenAsync();

Console.WriteLine($"Provider: {provider}");

if (provider == "mysql")
{
    await connection.ExecuteAsync("SET SESSION cte_max_recursion_depth = 10000000");
}

if (provider == "sqlite")
{
    await connection.ExecuteAsync(
        "CREATE TABLE Customers (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL)");
    await connection.ExecuteAsync(
        "INSERT INTO Customers (Id, Name) VALUES (@Id, @Name)",
        new { Id = 1, Name = "Ada" });
}

var fast = await connection.QueryFirstOrDefaultAsync<Customer>(
    "SELECT Id, Name FROM Customers WHERE Id = @Id",
    new { Id = 1 });
Console.WriteLine($"Fast result: {fast?.Name}");

var slow = await connection.ExecuteScalarAsync<long>(slowSql);
Console.WriteLine($"Slow result: {slow}");

try
{
    await connection.QueryAsync<Customer>("SELECT * FROM MissingTable");
}
catch (Exception)
{
    Console.WriteLine("Failure scenario recorded.");
}

Console.WriteLine("DataTrace sample completed.");

static (DbConnection Connection, string SlowSql) CreateConnection(
    string provider,
    IConfiguration configuration)
{
    var connectionStrings = configuration.GetSection("ConnectionStrings");

    return provider switch
    {
        "sqlserver" or "sql-server" or "mssql" =>
        (
            new SqlConnection(connectionStrings["SqlServer"]),
            """
            WITH N AS (
                SELECT CAST(1 AS BIGINT) AS x
                UNION ALL
                SELECT x + 1 FROM N WHERE x < 5000000
            )
            SELECT SUM(x) FROM N
            OPTION (MAXRECURSION 0)
            """
        ),
        "postgres" or "postgresql" =>
        (
            new NpgsqlConnection(connectionStrings["Postgres"]),
            "SELECT COALESCE(SUM(x), 0) FROM generate_series(1, 5000000) AS x"
        ),
        "mysql" =>
        (
            new MySqlConnection(connectionStrings["MySql"]),
            """
            WITH RECURSIVE cnt(x) AS (
                SELECT 1
                UNION ALL
                SELECT x + 1 FROM cnt WHERE x < 5000000
            )
            SELECT SUM(x) FROM cnt
            """
        ),
        "sqlite" =>
        (
            new SqliteConnection(connectionStrings["Sqlite"]),
            """
            WITH RECURSIVE cnt(x) AS (
                SELECT 1
                UNION ALL
                SELECT x + 1 FROM cnt WHERE x < 5000000
            )
            SELECT sum(x) FROM cnt
            """
        ),
        _ => throw new ArgumentException(
            $"Unsupported DATATRACE_DB provider '{provider}'. Use sqlite, sqlserver, postgres, or mysql.",
            nameof(provider))
    };
}

public sealed class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

sealed class CompositeSink : IQueryMonitorSink
{
    private readonly IReadOnlyList<IQueryMonitorSink> _sinks;

    public CompositeSink(IReadOnlyList<IQueryMonitorSink> sinks)
    {
        _sinks = sinks;
    }

    public void Record(QueryExecution execution)
    {
        foreach (var sink in _sinks)
        {
            sink.Record(execution);
        }
    }
}
