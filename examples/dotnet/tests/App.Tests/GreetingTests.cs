using App;

namespace App.Tests;

public class GreetingTests
{
    [Theory]
    [InlineData("ada", "hello, ada")]
    [InlineData("  ada  ", "hello, ada")]
    [InlineData("\tada\n", "hello, ada")]
    public void AGreetingNamesTheTrimmedName(string name, string expected)
    {
        Assert.Equal(expected, Greeting.For(name));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\n")]
    public void ABlankNameIsRefusedNotGreeted(string name)
    {
        Assert.Null(Greeting.For(name));
    }
}
