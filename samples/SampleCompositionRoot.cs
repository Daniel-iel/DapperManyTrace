using CodeGenerator.QueryMonitor;
using DataTrace.Sample.Configuration;
using DataTrace.Sample.Database;
using DataTrace.Sample.Database.Providers;
using DataTrace.Sample.Models;
using DataTrace.Sample.Output;
using DataTrace.Sample.Repositories;
using DataTrace.Sample.Reports;
using DataTrace.Sample.Scenarios;
using Microsoft.Extensions.Configuration;

namespace DataTrace.Sample;

public sealed class SampleCompositionRoot
{
    private readonly IConfiguration _configuration;

    public SampleCompositionRoot(IConfiguration configuration)
    {
        _configuration = configuration;
    }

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
        await connection.OpenAsync(cancellationToken);
        await provider.InitializeAsync(connection, cancellationToken);

        Console.WriteLine($"Provider: {providerName.Trim().ToLowerInvariant()}");
        Console.WriteLine($"Reports: {reportDirectory.Path}");

        var repository = new CustomerRepository(connection);
        var scenario = new DataTraceSampleScenario(repository);
        await scenario.RunAsync(provider.SlowQuerySql, cancellationToken);

        Console.WriteLine("DataTrace sample completed.");
    }
}
