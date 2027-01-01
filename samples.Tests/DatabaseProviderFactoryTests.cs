using DataTrace.Sample.Configuration;
using DataTrace.Sample.Database;
using DataTrace.Sample.Database.Providers;

namespace DataTrace.Sample.Tests;

public sealed class DatabaseProviderFactoryTests
{
    [Theory]
    [InlineData("sqlite", DatabaseProviderKind.Sqlite)]
    [InlineData("sqlserver", DatabaseProviderKind.SqlServer)]
    [InlineData("sql-server", DatabaseProviderKind.SqlServer)]
    [InlineData("mssql", DatabaseProviderKind.SqlServer)]
    [InlineData("postgres", DatabaseProviderKind.Postgres)]
    [InlineData("postgresql", DatabaseProviderKind.Postgres)]
    [InlineData("mysql", DatabaseProviderKind.MySql)]
    public void Resolve_KnownAliases_ReturnsExpectedProvider(
        string alias,
        DatabaseProviderKind expected)
    {
        var connectionStrings = new ConnectionStringsOptions();
        var factory = CreateFactory(connectionStrings);

        var provider = factory.Resolve(alias);

        Assert.Equal(expected, provider.Kind);
    }

    [Fact]
    public void Resolve_UnknownProvider_ThrowsUnsupportedException()
    {
        var factory = CreateFactory(new ConnectionStringsOptions());

        Assert.Throws<UnsupportedDatabaseProviderException>(
            () => factory.Resolve("oracle"));
    }

    private static DatabaseProviderFactory CreateFactory(
        ConnectionStringsOptions connectionStrings)
    {
        return new DatabaseProviderFactory(
            new IDatabaseProvider[]
            {
                new SqliteDatabaseProvider(connectionStrings),
                new SqlServerDatabaseProvider(connectionStrings),
                new PostgresDatabaseProvider(connectionStrings),
                new MySqlDatabaseProvider(connectionStrings)
            });
    }
}
