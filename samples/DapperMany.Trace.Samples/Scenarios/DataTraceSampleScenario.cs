using DapperMany.Trace.Sample.Repositories;

namespace DapperMany.Trace.Sample.Scenarios;

/// <summary>Runs success, slow-query, and failure scenarios for the sample.</summary>
public sealed class DataTraceSampleScenario
{
    private readonly ICustomerRepository _repository;

    /// <summary>Initializes the sample scenario.</summary>
    /// <param name="repository">The repository used by the scenario.</param>
    public DataTraceSampleScenario(ICustomerRepository repository)
    {
        _repository = repository;
    }

    /// <summary>Executes the sample scenarios.</summary>
    /// <param name="slowQuerySql">SQL used to demonstrate a slow execution.</param>
    /// <param name="cancellationToken">A cancellation token for the scenario.</param>
    /// <returns>A task that completes after all scenarios run.</returns>
    public async Task RunAsync(
        string slowQuerySql,
        CancellationToken cancellationToken)
    {
        var customer = await _repository.GetByIdAsync(1, cancellationToken);
        Console.WriteLine($"Fast result: {customer?.Name}");

        var slow = await _repository.ExecuteSlowQueryAsync(
            slowQuerySql,
            cancellationToken);
        Console.WriteLine($"Slow result: {slow}");

        try
        {
            await _repository.GetMissingCustomersAsync(cancellationToken);
        }
        catch (Exception)
        {
            Console.WriteLine("Failure scenario recorded.");
        }
    }
}
