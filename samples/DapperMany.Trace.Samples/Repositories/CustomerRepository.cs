using System.Data;
using Dapper;
using DapperMany.Trace.Sample.Models;

namespace DapperMany.Trace.Sample.Repositories;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly IDbConnection _connection;

    public CustomerRepository(IDbConnection connection)
    {
        _connection = connection;
    }

    public async Task<Customer?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return await _connection.QueryFirstOrDefaultAsync<Customer>(
            new CommandDefinition(
                "SELECT Id, Name FROM Customers WHERE Id = @Id",
                new { Id = id },
                cancellationToken: cancellationToken));
    }

    public async Task<long> ExecuteSlowQueryAsync(
        string sql,
        CancellationToken cancellationToken)
    {
        return await _connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                sql,
                cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<Customer>> GetMissingCustomersAsync(
        CancellationToken cancellationToken)
    {
        var rows = await _connection.QueryAsync<Customer>(
            new CommandDefinition(
                "SELECT * FROM MissingTable",
                cancellationToken: cancellationToken));
        return rows.ToArray();
    }
}
