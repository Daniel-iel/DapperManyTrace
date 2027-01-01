<div align="center">
  <img src="./docs/public/datatrace-mark.svg" width="96" alt="DapperMany.Trace logo">
</div>

<div align="center">

[![Documentation](https://github.com/Daniel-iel/DapperManyTrace/actions/workflows/deploy-docs.yml/badge.svg)](https://daniel-iel.github.io/DapperManyTrace/)
[![CI](https://github.com/Daniel-iel/DapperManyTrace/actions/workflows/ci.yml/badge.svg)](https://github.com/Daniel-iel/DapperManyTrace/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/DapperMany.Trace)](https://www.nuget.org/packages/DapperMany.Trace/)
[![Downloads](https://img.shields.io/nuget/dt/DapperMany.Trace)](https://www.nuget.org/packages/DapperMany.Trace/)
[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

[Documentation](https://daniel-iel.github.io/DapperManyTrace/) | [Getting Started](https://daniel-iel.github.io/DapperManyTrace/pt-BR/quickstart/) | [API Reference](https://daniel-iel.github.io/DapperManyTrace/pt-BR/api/)

</div>

# DapperMany.Trace

DapperMany.Trace is a .NET observability library for Dapper and `DbConnection` query executions.
It captures duration, SQL, parameters, success, failures and calling context, then sends the execution
records to configurable sinks.

## Table of Contents

- [Overview](#overview)
- [Installation](#installation)
- [Quick Start](#quick-start)
- [Automatic Connection Capture](#automatic-connection-capture)
- [Manual Tracking](#manual-tracking)
- [Sinks](#sinks)
- [Database Providers](#database-providers)
- [Running the Sample](#running-the-sample)
- [Docker Setup](#docker-setup)
- [Running Tests](#running-tests)
- [Documentation](#documentation)
- [Contributing and License](#contributing-and-license)

## Overview

DapperMany.Trace supports two explicit capture modes:

- **Automatic capture** with `DataTraceDbConnection`
- **Manual capture** with `QueryMonitor.Track` or `QueryMonitor.TrackAsync`

Runtime capabilities include:

- Query duration and execution status
- SQL and optional parameter capture
- Success and exception records
- Configurable slow-query threshold
- Console, JSONL, CSV, Excel-compatible HTML and dashboard sinks
- SQL Server, PostgreSQL, MySQL and SQLite support
- Optional Roslyn analyzer and source-generator metadata

The runtime does not execute query-plan commands or intercept Dapper globally.
Capture is activated only through the installed connection wrapper or the `QueryMonitor` API.

## Installation

```powershell
dotnet add package DapperMany.Trace
```

The library targets .NET 6 through .NET 10.

## Quick Start

Configure the runtime explicitly in the composition root:

```csharp
var dataTrace = new DataTraceOptions();
configuration.GetSection("DataTrace").Bind(dataTrace);

QueryMonitor.Options = dataTrace.ToQueryMonitorOptions();
QueryMonitor.Sink = new ConsoleQueryMonitorSink();
```

Example `appsettings.json`:

```json
{
  "DataTrace": {
    "Enable": true,
    "CaptureSql": true,
    "CaptureParameters": false,
    "SlowQueryThresholdMs": 500,
    "Dashboard": false,
    "Output": "json"
  }
}
```

The application must assign `QueryMonitor.Sink`; configuration alone does not construct or select a sink.

## Automatic Connection Capture

Wrap an existing connection to capture Dapper queries automatically:

```csharp
await using var connection = new DataTraceDbConnection(innerConnection);

var customer = await connection.QueryFirstOrDefaultAsync<Customer>(
    "SELECT Id, Name FROM Customers WHERE Id = @Id",
    new { Id = id });
```

An optional SQL filter can exclude commands before they are recorded:

```csharp
var connection = new DataTraceDbConnection(
    innerConnection,
    sql => !sql.StartsWith("SELECT 1", StringComparison.OrdinalIgnoreCase));
```

## Manual Tracking

Use manual tracking when the operation needs an explicit SQL statement or operation name:

```csharp
var customer = await QueryMonitor.TrackAsync(
    connection,
    "SELECT Id, Name FROM Customers WHERE Id = @Id",
    "QueryFirstOrDefaultAsync",
    () => connection.QueryFirstOrDefaultAsync<Customer>(
        "SELECT Id, Name FROM Customers WHERE Id = @Id",
        new { Id = id }),
    new { Id = id });
```

Sink failures do not affect the original query result or exception.

## Sinks

DapperMany.Trace includes:

- `ConsoleQueryMonitorSink`
- `JsonFileQueryMonitorSink`
- `CsvFileQueryMonitorSink`
- `ExcelHtmlQueryMonitorSink`
- `HtmlDashboardQueryMonitorSink`

The output mode can produce JSON, CSV or Excel-compatible HTML depending on the selected configuration.
The dashboard can also be used to inspect query executions while running the sample.

<div align="center">
  <img src="./assets/dashboard_queries.jpg" width="900" alt="DapperMany.Trace dashboard sample">
</div>

## Database Providers

The sample project includes providers for:

- SQLite
- SQL Server
- PostgreSQL
- MySQL

Provider selection is handled by the sample composition root through `DATATRACE_DB`.

## Running the Sample

The default provider is SQLite:

```powershell
dotnet run --project samples/samples.csproj -c Release
```

Select another provider:

```powershell
$env:DATATRACE_DB = "sqlserver" # sqlserver, postgres, mysql or sqlite
dotnet run --project samples/samples.csproj -c Release
```

## Docker Setup

Start the database containers from the repository root:

```powershell
docker compose -f docker/docker-compose.yml up -d
docker compose -f docker/docker-compose.yml ps
```

Stop the containers:

```powershell
docker compose -f docker/docker-compose.yml down
```

Connection details and report locations are documented in [docker/README.md](docker/README.md).

## Running Tests

Build the solution and run the test projects:

```powershell
dotnet restore src/DapperMany.Trace.sln
dotnet build src/DapperMany.Trace.sln -c Release
dotnet test src/DapperMany.Trace.sln -c Release
```

The documentation site also includes local validation:

```powershell
cd docs
npm install
npm test
npm run lint
npm run build
```

## Documentation

- [Documentation site](https://daniel-iel.github.io/DapperManyTrace/)
- [Documentation project](docs/README.md)
- [Docker environment](docker/README.md)
- [Project specification](specs/spec.md)

## Contributing and License

Contributions are welcome. Create a branch, make the change, run the relevant tests and open a pull request.

## Releases

Create a NuGet release by pushing a semantic version tag:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

The NuGet workflow builds and tests the solution, verifies the package version and publishes
`DapperMany.Trace` to NuGet. Configure the `NUGET_API_KEY` repository secret before publishing.

Create a documentation release with a `doc*` tag:

```powershell
git tag doc1
git push origin doc1
```

This repository is licensed under the [MIT License](LICENSE).
