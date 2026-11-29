// `dotnet run build.cs -- <task>` is the definition of done for this project; the
// task names are fixed by harness principle 2 (docs/principles.md). Every quality
// property is enforced here or in the pipeline, never by asking for care: if a
// rule matters and no task checks it, it is not enforced.
//
// The rules themselves live in MSBuild (Directory.Build.props, analyzers, lockfile);
// this file only sequences them, so it repeats none of them.
// Directory.Build.props applies to this file too. It asks for a lockfile per project, but
// a file-based app has no project directory to keep one in, so it would land beside
// this file; build.cs references no packages, so there is nothing to pin.
#:property RestorePackagesWithLockFile=false
// The verification runner executes on the SDK and is never published as native code.
#:property PublishAot=false
#pragma warning disable RS0030 // the entry point owns the real console, like Program.cs in src/App

using System.Diagnostics;
using System.Globalization;
using System.Xml.Linq;

// The language-neutral scripts and hooks (project/common). In a project of its
// own they sit at the root: COMMON=.
// There is no setup task: the SDK is pinned by global.json (dotnet refuses another
// one), and Husky.Net installs the hooks when the solution is restored.
var common = Environment.GetEnvironmentVariable("COMMON") ?? "../../common";
const string Solution = "App.slnx";
const string TestTimingPrefix = "verify-test-time: ";

var tasks = new Dictionary<string, Func<int>>
{
    ["build"] = Build,
    ["test"] = Test,
    ["verify-fmt"] = VerifyFmt,
    ["verify-suppressions"] = VerifySuppressions,
    ["verify-deps"] = VerifyDeps,
    ["verify-docs"] = VerifyDocs,
    ["verify-size"] = VerifySize,
    ["verify-tracked"] = VerifyTracked,
    ["verify-agents-md"] = VerifyAgentsMd,
    ["verify-precommit"] = PreCommit,
    ["verify-prepush"] = PrePush,
    ["verify-fast"] = () => First(PreCommit, PrePush),
    // The definition of done: the same steps as verify-fast, held to the time
    // budgets. One budget implementation for every language, so it stays in sh.
    ["verify"] = () => Run("sh", $"{common}/scripts/verify-budget.sh"),
    ["verify-slowest"] = VerifySlowest,
};

var name = args.Length == 1 ? args[0] : "";
if (!tasks.TryGetValue(name, out var task))
{
    Console.Error.WriteLine($"usage: dotnet run build.cs -- <task>\ntasks: {string.Join(", ", tasks.Keys)}");
    return 2;
}
return task();

// What the hooks run. A hook is a convenience, not a gate: `git commit -n`
// skips it, so the pipeline runs every one of these again.
// VerifyDeps goes first because it is the locked restore: on a cold cache nothing else
// can build, and Build and Test run with --no-restore.
int PreCommit() => First(VerifyDeps, VerifyFmt, VerifySuppressions, VerifyDocs, VerifySize, VerifyTracked, VerifyAgentsMd);

int PrePush() => First(Build, Test);

// Stops at the first failing step, as make did with its prerequisites.
static int First(params Func<int>[] steps)
{
    foreach (var step in steps)
    {
        var code = step();
        if (code != 0)
        {
            return code;
        }
    }
    return 0;
}

// Inherits stdout/stderr so the tool's own messages reach the developer unchanged.
static int Run(string file, params string[] arguments)
{
    var info = new ProcessStartInfo(file);
    foreach (var a in arguments)
    {
        info.ArgumentList.Add(a);
    }
    using var p = Process.Start(info) ?? throw new InvalidOperationException($"cannot start {file}");
    p.WaitForExit();
    return p.ExitCode;
}

static int Dotnet(params string[] arguments) => Run("dotnet", arguments);

// Runs a check quietly and prints how to fix it when it fails.
static int Check(string name, string fix, string file, params string[] arguments)
{
    var info = new ProcessStartInfo(file) { RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var a in arguments)
    {
        info.ArgumentList.Add(a);
    }
    using var p = Process.Start(info) ?? throw new InvalidOperationException($"cannot start {file}");
    var output = p.StandardOutput.ReadToEndAsync();
    var error = p.StandardError.ReadToEndAsync();
    p.WaitForExit();
    if (p.ExitCode == 0)
    {
        return 0;
    }
    Console.Error.Write(output.Result + error.Result);
    Console.Error.WriteLine($"{name}: {fix}");
    return 1;
}

// Whitespace formatting needs no compilation, so it stays in the fast pre-commit
// step. Style and analyzer rules need the compiler and are enforced by the build
// (TreatWarningsAsErrors + EnforceCodeStyleInBuild in Directory.Build.props).
int VerifyFmt() => Check("verify-fmt", $"run 'dotnet format whitespace {Solution}'", "dotnet", "format", "whitespace", Solution, "--verify-no-changes");

int VerifySuppressions() => Run("sh", "scripts/verify-suppressions.sh");

int VerifyDeps() => Check("verify-deps", $"packages.lock.json is out of date; run 'dotnet restore {Solution} --force-evaluate'", "dotnet", "restore", Solution, "--locked-mode");

int VerifyDocs() => Run("sh", $"{common}/scripts/verify-docs.sh");

int VerifySize() => Run("sh", $"{common}/scripts/verify-size.sh", "*.cs", ":!*Tests*/**");

int VerifyTracked() => Run("sh", $"{common}/scripts/verify-tracked.sh", "bin", "obj");

int VerifyAgentsMd() => Run("sh", $"{common}/scripts/verify-agents-md.sh");

int Build() => Dotnet("build", Solution, "--no-restore", "-c", "Release");

int Test()
{
    var results = Directory.CreateTempSubdirectory("harness-test-");
    try
    {
        var code = Dotnet("test", Solution, "--no-build", "-c", "Release",
            "--logger", "console;verbosity=normal", "--logger", "trx", "--results-directory", results.FullName);
        return code == 0 ? ReportTestTimings(results.FullName) : code;
    }
    finally
    {
        results.Delete(recursive: true);
    }
}

// VSTest's TRX logger supplies an unrounded duration and display name per case.
static int ReportTestTimings(string directory)
{
    var count = 0;
    foreach (var file in Directory.EnumerateFiles(directory, "*.trx"))
    {
        var root = XDocument.Load(file).Root!;
        foreach (var result in root.Descendants(root.Name.Namespace + "UnitTestResult"))
        {
            if ((string?)result.Attribute("outcome") == "NotExecuted")
            {
                continue;
            }
            var name = (string?)result.Attribute("testName");
            if (string.IsNullOrWhiteSpace(name) ||
                !TimeSpan.TryParseExact((string?)result.Attribute("duration"), "c", CultureInfo.InvariantCulture, out var duration) ||
                duration < TimeSpan.Zero)
            {
                Console.Error.WriteLine($"test: missing or invalid TRX timing for {name ?? "(unnamed result)"}");
                return 1;
            }
            name = name.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
            Console.WriteLine(FormattableString.Invariant($"{TestTimingPrefix}{duration.TotalSeconds:F7} {name}"));
            count++;
        }
    }
    if (count == 0)
    {
        Console.Error.WriteLine("test: no executed test timings in VSTest TRX results");
        return 1;
    }
    return 0;
}

// Called by verify-budget.sh with the captured output of the test command.
int VerifySlowest()
{
    var log = Environment.GetEnvironmentVariable("LOG");
    if (string.IsNullOrEmpty(log))
    {
        Console.Error.WriteLine("verify-slowest: set LOG to the captured test output");
        return 2;
    }
    var slowest = File.ReadLines(log)
        .Where(line => line.StartsWith(TestTimingPrefix, StringComparison.Ordinal))
        .Select(line => line[TestTimingPrefix.Length..])
        .OrderByDescending(line => double.Parse(line.AsSpan(0, line.IndexOf(' ')), CultureInfo.InvariantCulture))
        .Take(5)
        .ToArray();
    if (slowest.Length == 0)
    {
        Console.Error.WriteLine("verify-slowest: no test timing records in captured output");
        return 1;
    }
    foreach (var timing in slowest)
    {
        Console.WriteLine(timing);
    }
    return 0;
}
