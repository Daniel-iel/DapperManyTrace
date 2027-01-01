using System.Data;
using Dapper;
using DapperMany.Trace.Sample.Models;

namespace DapperMany.Trace.Sample.Repositories;

/// <summary>Uses Dapper to execute customer and failure-scenario queries.</summary>
public sealed class CustomerRepository : ICustomerRepository
{
    private readonly IDbConnection _connection;

    /// <summary>Initializes the customer repository.</summary>
    /// <param name="connection">The database connection used for queries.</param>
    public CustomerRepository(IDbConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc/>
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

    /// <inheritdoc/>
    public async Task<long> ExecuteSlowQueryAsync(
        string sql,
        CancellationToken cancellationToken)
    {
        return await _connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                sql,
                cancellationToken: cancellationToken));
    }

    /// <inheritdoc/>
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
