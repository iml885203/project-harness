namespace App.Tests;

public class TimingTheoryProbe
{
    [Theory]
    [InlineData("fast case")]
    [InlineData("slow case")]
    public async Task MeasuresEachTheoryCase(string name)
    {
        if (name == "slow case" && Environment.GetEnvironmentVariable("TIMING_PROBE_SLOW") == "1")
        {
            await Task.Delay(TimeSpan.FromSeconds(7));
        }

        Assert.EndsWith(" case", name, StringComparison.Ordinal);
    }
}

public class TimingFactProbe
{
    [Fact]
    public async Task MeasuresFact()
    {
        if (Environment.GetEnvironmentVariable("TIMING_PROBE_SLOW") == "1")
        {
            await Task.Delay(TimeSpan.FromSeconds(7));
        }

        Assert.True(true);
    }
}
