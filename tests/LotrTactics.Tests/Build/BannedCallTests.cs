using System.Diagnostics;
using System.Text.RegularExpressions;

namespace LotrTactics.Tests.Build;

/// <summary>
/// Non-deterministic APIs fail the build (ADR-0004). Builds tests/banned-call-probe, which calls every symbol in
/// BannedSymbols.txt on its own marked line, and checks that it fails with RS0030 on exactly those lines.
/// </summary>
[Trait("Category", "Build")]
public partial class BannedCallTests
{
    private static readonly string ProbeDirectory = RepoPaths.At("tests", "banned-call-probe");

    [Fact]
    public void TheProbeCallsEverySymbolInBannedSymbols()
    {
        var banned = File.ReadAllLines(RepoPaths.At("BannedSymbols.txt"))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Split(';')[0].Trim())
            .Order(StringComparer.Ordinal);

        Assert.Equal(banned, ProbeMarkers().Values.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task EveryBannedCallFailsTheBuild()
    {
        var (exit, output) = await Dotnet("build", Path.Combine(ProbeDirectory, "BannedCallProbe.csproj"), "-nologo", "--no-incremental");

        var errors = ProbeError().Matches(output).Select(m => (Line: int.Parse(m.Groups["line"].Value, System.Globalization.CultureInfo.InvariantCulture), Code: m.Groups["code"].Value)).Distinct().ToList();

        Assert.NotEqual(0, exit);
        Assert.All(errors, e => Assert.Equal("RS0030", e.Code));
        Assert.Equal(ProbeMarkers().Keys.Order(), errors.Select(e => e.Line).Distinct().Order());
    }

    /// <summary>Line number (1-based) to banned documentation ID, from the probe's "// RS0030: ID" markers.</summary>
    private static Dictionary<int, string> ProbeMarkers() =>
        File.ReadAllLines(Path.Combine(ProbeDirectory, "Probe.cs"))
            .Select((text, i) => (Line: i + 1, Match: ProbeMarker().Match(text)))
            .Where(x => x.Match.Success)
            .ToDictionary(x => x.Line, x => x.Match.Groups["id"].Value);

    private static async Task<(int ExitCode, string Output)> Dotnet(params string[] args)
    {
        var psi = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            WorkingDirectory = RepoPaths.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (string a in args)
        {
            psi.ArgumentList.Add(a);
        }

        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        psi.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        psi.Environment["MSBUILDDISABLENODEREUSE"] = "1";

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Could not start dotnet.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("Building the banned-call probe took longer than five minutes.");
        }

        return (process.ExitCode, await stdout + await stderr);
    }

    [GeneratedRegex(@";\s*//\s*RS0030:\s*(?<id>\S+)\s*$")]
    private static partial Regex ProbeMarker();

    [GeneratedRegex(@"Probe\.cs\((?<line>\d+),\d+\): error (?<code>[A-Z]+\d+)")]
    private static partial Regex ProbeError();
}
