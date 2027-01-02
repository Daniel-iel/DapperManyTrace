using Dapper;
using DapperMany.Trace.Sample.Configuration;
using DapperMany.Trace.Sample.Database;
using DapperMany.Trace.Sample.Database.Providers;
using DapperMany.Trace.Sample.Models;
using DapperMany.Trace.Sample.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using Npgsql;

namespace DapperMany.Trace.Sample.Tests;

public sealed class ProviderAndRepositoryTests
{
    [Fact]
    public async Task SqliteProvider_CreateAndInitialize_CreatesCustomerRecord()
    {
        var provider = new SqliteDatabaseProvider(
            new ConnectionStringsOptions { Sqlite = "Data Source=:memory:" });
        await using var connection = provider.CreateConnection();
        await connection.OpenAsync();

        await provider.InitializeAsync(connection, CancellationToken.None);
        var customer = (await connection.QueryAsync<Customer>(
            "SELECT Id, Name FROM Customers WHERE Id = @Id",
            new { Id = 1 })).Single();

        Assert.Equal(DatabaseProviderKind.Sqlite, provider.Kind);
        Assert.IsType<SqliteConnection>(connection);
        Assert.Equal(1, customer.Id);
        Assert.Equal("Ada", customer.Name);
    }

    [Theory]
    [InlineData(DatabaseProviderKind.SqlServer, typeof(SqlConnection))]
    [InlineData(DatabaseProviderKind.Postgres, typeof(NpgsqlConnection))]
    [InlineData(DatabaseProviderKind.MySql, typeof(MySqlConnection))]
    public void ExternalProviders_CreateConnection_ReturnExpectedProviderType(
        DatabaseProviderKind kind,
        Type expectedType)
    {
        var connectionStrings = new ConnectionStringsOptions();
        IDatabaseProvider provider = kind switch
        {
            DatabaseProviderKind.SqlServer => new SqlServerDatabaseProvider(connectionStrings),
            DatabaseProviderKind.Postgres => new PostgresDatabaseProvider(connectionStrings),
            DatabaseProviderKind.MySql => new MySqlDatabaseProvider(connectionStrings),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        using var connection = provider.CreateConnection();

        Assert.Equal(expectedType, connection.GetType());
    }

    [Fact]
    public async Task CustomerRepository_GetByIdAsync_ReturnsMappedCustomer()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            "CREATE TABLE Customers (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL)");
        await connection.ExecuteAsync(
            "INSERT INTO Customers (Id, Name) VALUES (@Id, @Name)",
            new { Id = 7, Name = "Ada" });
        var repository = new CustomerRepository(connection);

        var customer = await repository.GetByIdAsync(7, CancellationToken.None);

        Assert.NotNull(customer);
        Assert.Equal(7, customer.Id);
        Assert.Equal("Ada", customer.Name);
    }

    [Fact]
    public async Task CustomerRepository_GetMissingCustomersAsync_ThrowsSqliteException()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var repository = new CustomerRepository(connection);

        await Assert.ThrowsAsync<SqliteException>(
            () => repository.GetMissingCustomersAsync(CancellationToken.None));
    }

    [Fact]
    public async Task CustomerRepository_ExecuteSlowQueryAsync_ReturnsScalar()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var repository = new CustomerRepository(connection);

        var value = await repository.ExecuteSlowQueryAsync(
            "SELECT 42",
            CancellationToken.None);

        Assert.Equal(42, value);
    }

    [Fact]
    public void DatabaseProviderFactory_MissingProviderForAlias_ThrowsUnsupportedException()
    {
        var factory = new DatabaseProviderFactory(
            new IDatabaseProvider[]
            {
                new SqliteDatabaseProvider(new ConnectionStringsOptions())
            });

        Assert.Throws<UnsupportedDatabaseProviderException>(
            () => factory.Resolve("postgres"));
    }

}
