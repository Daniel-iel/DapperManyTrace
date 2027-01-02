using DapperMany.Trace.Sample.Models;
using DapperMany.Trace.Sample.Repositories;
using DapperMany.Trace.Sample.Scenarios;

namespace DapperMany.Trace.Sample.Tests;

public sealed class DataTraceSampleScenarioTests
{
    [Fact]
    public async Task RunAsync_AllQueriesSucceed_PrintsNoFailureAndCompletes()
    {
        var repository = new RecordingCustomerRepository
        {
            Customer = new Customer { Id = 1, Name = "Ada" },
            SlowValue = 42
        };
        var originalOut = Console.Out;

        try
        {
            using var output = new StringWriter();
            Console.SetOut(output);
            var scenario = new DataTraceSampleScenario(repository);

            await scenario.RunAsync("SELECT 42", CancellationToken.None);

            Assert.Contains("Fast result: Ada", output.ToString());
            Assert.Contains("Slow result: 42", output.ToString());
            Assert.Equal("SELECT 42", repository.SlowSql);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task RunAsync_MissingTableQueryThrows_CatchesAndReportsFailure()
    {
        var repository = new RecordingCustomerRepository
        {
            ThrowForMissingCustomers = true
        };
        var originalOut = Console.Out;

        try
        {
            using var output = new StringWriter();
            Console.SetOut(output);
            var scenario = new DataTraceSampleScenario(repository);

            await scenario.RunAsync("SELECT 42", CancellationToken.None);

            Assert.Contains("Failure scenario recorded.", output.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    private sealed class RecordingCustomerRepository : ICustomerRepository
    {
        public Customer? Customer { get; init; }
        public long SlowValue { get; init; }
        public string? SlowSql { get; private set; }
        public bool ThrowForMissingCustomers { get; init; }

        public Task<Customer?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Customer);
        }

        public Task<long> ExecuteSlowQueryAsync(
            string sql,
            CancellationToken cancellationToken)
        {
            SlowSql = sql;
            return Task.FromResult(SlowValue);
        }

        public Task<IReadOnlyList<Customer>> GetMissingCustomersAsync(
            CancellationToken cancellationToken)
        {
            if (ThrowForMissingCustomers)
            {
                throw new InvalidOperationException("MissingTable");
            }

            return Task.FromResult<IReadOnlyList<Customer>>(Array.Empty<Customer>());
        }
    }
}
