using App;

namespace App.Tests;

public class CliTests
{
    [Fact]
    public void RunWritesTheGreetingForTheArguments()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var code = Cli.Run(["ada", "lovelace"], output, error);

        Assert.Equal(0, code);
        Assert.Equal($"hello, ada lovelace{Environment.NewLine}", output.ToString());
        Assert.Equal(string.Empty, error.ToString());
    }

    [Fact]
    public void RunWithNoNameFailsAndWritesNothing()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var code = Cli.Run([], output, error);

        Assert.Equal(1, code);
        Assert.Equal(string.Empty, output.ToString());
        Assert.NotEqual(string.Empty, error.ToString());
    }
}
