# DataTrace Database Docker Environment

Start all databases:

```powershell
docker compose -f docker/docker-compose.yml up -d
docker compose -f docker/docker-compose.yml ps
```

Stop and remove containers while preserving data:

```powershell
docker compose -f docker/docker-compose.yml down
```

Reset all test data and volumes:

```powershell
docker compose -f docker/docker-compose.yml down -v
```

## DBeaver connections

| Database | Host | Port | Database | User | Password |
|---|---|---:|---|---|---|
| SQL Server | `localhost` | `1433` | `datatrace` | `sa` | `DataTrace!2026` |
| PostgreSQL | `localhost` | `5432` | `datatrace` | `datatrace` | `DataTrace2026` |
| MySQL | `localhost` | `3306` | `datatrace` | `datatrace` | `DataTrace2026` |

All databases initialize the `Customers` table with `Id` and `Name` columns and a test row `(1, Ada)`.

## Report locations

Each sample run creates a timestamped folder under the sample project:

```text
samples/DapperManyTrace/Reports/Executions_YYYY_MM_DD_HHMMSS/
```

The configured JSON, CSV, Excel, and HTML dashboard files are written inside that folder.

The sample always enables the console sink. It also creates the configured file
or dashboard sink according to `DataTrace.Output` and `DataTrace.Dashboard` in
`samples/appsettings.json`. These settings are read explicitly by
`SampleCompositionRoot`; they do not activate a sink by themselves.

## Run the sample

From the repository root:

```powershell
$env:DATATRACE_DB = "sqlite"
dotnet run --project samples/samples.csproj -c Release

$env:DATATRACE_DB = "sqlserver"
dotnet run --project samples/samples.csproj -c Release

$env:DATATRACE_DB = "postgres"
dotnet run --project samples/samples.csproj -c Release

$env:DATATRACE_DB = "mysql"
dotnet run --project samples/samples.csproj -c Release
```
