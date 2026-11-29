namespace App;

/// <summary>The command's behaviour. Output goes through the injected writers, so tests need no process.</summary>
public static class Cli
{
    /// <summary>Writes the greeting for <paramref name="args"/> to <paramref name="output"/>; returns the exit code.</summary>
    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var greeting = Greeting.For(string.Join(' ', args));
        if (greeting is null)
        {
            error.WriteLine("app: no name given");
            return 1;
        }

        output.WriteLine(greeting);
        return 0;
    }
}
