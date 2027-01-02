using DapperMany.Trace.Sample.Configuration;
using DapperMany.Trace.Sample.Database;
using DapperMany.Trace.Sample.Database.Providers;
using DapperMany.Trace.Sample.Output;
using DapperMany.Trace.Sample.Reports;
using DapperMany.Trace.Sample.Repositories;
using DapperMany.Trace.Sample.Scenarios;
using Microsoft.Extensions.Configuration;

namespace DapperMany.Trace.Sample;

/// <summary>Composes and runs the DataTrace sample application.</summary>
public sealed class SampleCompositionRoot
{
    private readonly IConfiguration _configuration;

    /// <summary>Initializes the sample composition root.</summary>
    /// <param name="configuration">The application configuration.</param>
    public SampleCompositionRoot(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    /// <summary>Configures providers and executes the sample scenario.</summary>
    /// <param name="cancellationToken">A cancellation token for the application run.</param>
    /// <returns>A task that completes after the sample scenario finishes.</returns>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var dataTrace = new DataTraceOptions();
        _configuration.GetSection("DataTrace").Bind(dataTrace);

        var connectionStrings = new ConnectionStringsOptions();
        _configuration.GetSection("ConnectionStrings").Bind(connectionStrings);

        var reportDirectory = new ExecutionReportDirectory(DateTimeOffset.Now);
        QueryMonitor.Options = dataTrace.ToQueryMonitorOptions();
        QueryMonitor.Sink = new QueryMonitorSinkFactory(reportDirectory).Create(dataTrace);

        var providerName = Environment.GetEnvironmentVariable("DATATRACE_DB") ?? "sqlite";
        var providerFactory = new DatabaseProviderFactory(
            new IDatabaseProvider[]
            {
                new SqliteDatabaseProvider(connectionStrings),
                new SqlServerDatabaseProvider(connectionStrings),
                new PostgresDatabaseProvider(connectionStrings),
                new MySqlDatabaseProvider(connectionStrings)
            });
        var provider = providerFactory.Resolve(providerName);

        await using var connection = new DataTraceDbConnection(provider.CreateConnection());
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await provider
            .InitializeAsync(connection, cancellationToken)
            .ConfigureAwait(false);

        Console.WriteLine($"Provider: {providerName.Trim().ToLowerInvariant()}");
        Console.WriteLine($"Reports: {reportDirectory.Path}");

        var repository = new CustomerRepository(connection);
        var scenario = new DataTraceSampleScenario(repository);
        await scenario
            .RunAsync(provider.SlowQuerySql, cancellationToken)
            .ConfigureAwait(false);

        Console.WriteLine("DataTrace sample completed.");
    }
}
