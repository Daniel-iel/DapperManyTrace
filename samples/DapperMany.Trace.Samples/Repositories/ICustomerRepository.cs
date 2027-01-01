using DapperMany.Trace.Sample.Models;

namespace DapperMany.Trace.Sample.Repositories;

/// <summary>Defines customer operations used by the sample scenario.</summary>
public interface ICustomerRepository
{
    /// <summary>Gets a customer by identifier.</summary>
    /// <param name="id">The customer identifier.</param>
    /// <param name="cancellationToken">A cancellation token for the operation.</param>
    /// <returns>The customer when found; otherwise <see langword="null"/>.</returns>
    Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken);
    /// <summary>Executes SQL used to demonstrate a slow query.</summary>
    /// <param name="sql">The SQL statement to execute.</param>
    /// <param name="cancellationToken">A cancellation token for the operation.</param>
    /// <returns>The scalar result returned by the database.</returns>
    Task<long> ExecuteSlowQueryAsync(string sql, CancellationToken cancellationToken);
    /// <summary>Executes a query that demonstrates an application failure.</summary>
    /// <param name="cancellationToken">A cancellation token for the operation.</param>
    /// <returns>A list of matching customers.</returns>
    Task<IReadOnlyList<Customer>> GetMissingCustomersAsync(CancellationToken cancellationToken);
}
