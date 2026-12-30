using CodeGenerator.QueryMonitor;

namespace CodeGenerator.QueryMonitor.Tests;

public sealed class DataTraceOptionsTests
{
    [Fact]
    public void ToQueryMonitorOptions_DefaultValues_PreservesPrivacyAndThresholdDefaults()
    {
        var options = new DataTraceOptions().ToQueryMonitorOptions();

        Assert.True(options.Enabled);
        Assert.True(options.CaptureSql);
        Assert.False(options.CaptureParameters);
        Assert.Equal(TimeSpan.FromMilliseconds(500), options.SlowQueryThreshold);
    }

    [Fact]
    public void ToQueryMonitorOptions_CustomValues_MapsEveryDataTraceField()
    {
        var dataTrace = new DataTraceOptions
        {
            Enable = false,
            CaptureSql = false,
            CaptureParameters = true,
            SlowQueryThresholdMs = 1250.5
        };

        var options = dataTrace.ToQueryMonitorOptions();

        Assert.False(options.Enabled);
        Assert.False(options.CaptureSql);
        Assert.True(options.CaptureParameters);
        Assert.Equal(TimeSpan.FromMilliseconds(1250.5), options.SlowQueryThreshold);
    }

    [Fact]
    public void ToQueryMonitorOptions_NegativeThreshold_ThrowsArgumentOutOfRangeException()
    {
        var dataTrace = new DataTraceOptions
        {
            SlowQueryThresholdMs = -1
        };

        Assert.Throws<ArgumentOutOfRangeException>(
            dataTrace.ToQueryMonitorOptions);
    }
}
