using DataTrace.Sample.Models;

namespace DataTrace.Sample.Repositories;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<long> ExecuteSlowQueryAsync(string sql, CancellationToken cancellationToken);
    Task<IReadOnlyList<Customer>> GetMissingCustomersAsync(CancellationToken cancellationToken);
}
