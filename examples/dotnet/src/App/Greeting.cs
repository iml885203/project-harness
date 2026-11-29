namespace App;

/// <summary>Decides what greeting a name gets. A rule with no I/O, tested exhaustively beside the code.</summary>
public static class Greeting
{
    /// <summary>Returns the greeting for <paramref name="name"/>, or null when it is blank once trimmed.</summary>
    public static string? For(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var trimmed = name.Trim();
        return trimmed.Length == 0 ? null : $"hello, {trimmed}";
    }
}
