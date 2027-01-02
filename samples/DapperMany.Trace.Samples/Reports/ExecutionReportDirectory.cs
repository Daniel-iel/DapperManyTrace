namespace DapperMany.Trace.Sample.Reports;

/// <summary>Creates and identifies the report directory for one sample execution.</summary>
public sealed class ExecutionReportDirectory
{
    private readonly DateTimeOffset _startedAt;

    /// <summary>Initializes the report directory descriptor.</summary>
    /// <param name="startedAt">The timestamp used in the directory name.</param>
    public ExecutionReportDirectory(DateTimeOffset startedAt)
    {
        _startedAt = startedAt;
    }

    /// <summary>Gets or sets the absolute report directory path.</summary>
    public string Path { get; private set; } = "";

    /// <summary>Creates the report directory and assigns <see cref="Path"/>.</summary>
    public void Create()
    {
        var projectRoot = FindExecutingProjectRoot();
        var folderName = "Executions_" + _startedAt.ToString("yyyy_MM_dd_HHmmss");
        Path = System.IO.Path.Combine(projectRoot, "DapperManyTrace", "Reports", folderName);
        Directory.CreateDirectory(Path);
    }

    /// <summary>Finds the repository project root by searching ancestor directories.</summary>
    /// <returns>The project root directory, or the current directory when it cannot be found.</returns>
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
