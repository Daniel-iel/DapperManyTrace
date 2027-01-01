namespace DapperMany.Trace.Sample.Reports;

public sealed class ExecutionReportDirectory
{
    private readonly DateTimeOffset _startedAt;

    public ExecutionReportDirectory(DateTimeOffset startedAt)
    {
        _startedAt = startedAt;
    }

    public string Path { get; private set; } = "";

    public void Create()
    {
        var projectRoot = FindExecutingProjectRoot();
        var folderName = "Executions_" + _startedAt.ToString("yyyy_MM_dd_HHmmss");
        Path = System.IO.Path.Combine(projectRoot, "DapperManyTrace", "Reports", folderName);
        Directory.CreateDirectory(Path);
    }

    private static string FindExecutingProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(System.IO.Path.Combine(directory.FullName, "samples.csproj")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
