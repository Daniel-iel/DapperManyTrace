using DapperMany.Trace.Sample.Reports;

namespace DapperMany.Trace.Sample.Tests;

public sealed class ExecutionReportDirectoryTests
{
    [Fact]
    public void Create_ExecutionTimestamp_CreatesExpectedFolderHierarchy()
    {
        var timestamp = new DateTimeOffset(
            2027,
            1,
            1,
            9,
            31,
            25,
            TimeSpan.Zero);
        var directory = new ExecutionReportDirectory(timestamp);

        directory.Create();

        Assert.True(Directory.Exists(directory.Path));
        Assert.EndsWith(
            "Executions_2027_01_01_093125",
            directory.Path);
        Assert.Contains(
            $"{System.IO.Path.DirectorySeparatorChar}DapperManyTrace{System.IO.Path.DirectorySeparatorChar}Reports",
            directory.Path);
    }
}
