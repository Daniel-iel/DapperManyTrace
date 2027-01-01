using DapperMany.Trace.Sample.Repositories;

namespace DapperMany.Trace.Sample.Scenarios;

public sealed class DataTraceSampleScenario
{
    private readonly ICustomerRepository _repository;

    public DataTraceSampleScenario(ICustomerRepository repository)
    {
        _repository = repository;
    }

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
