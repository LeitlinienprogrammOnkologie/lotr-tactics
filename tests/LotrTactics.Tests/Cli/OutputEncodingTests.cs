using System.Diagnostics;
using System.Text;
using LotrTactics.Cli;
using LotrTactics.Tests.GoldenRuns;

namespace LotrTactics.Tests.Cli;

/// <summary>
/// The command line writes UTF-8 whatever the console's code page, so names such as Théoden and Éomer survive when the
/// chronicle is redirected into a file, as the golden runs are.
/// </summary>
public class OutputEncodingTests
{
    [Fact]
    public async Task ARunRedirectedToAFileWritesTheChronicleAsUtf8WithoutAByteOrderMark()
    {
        using var expected = new StringWriter();
        Program.Run(["run", HelmsDeep.ScenarioPath, "--seed", "1"], expected, TextWriter.Null);

        byte[] written = await RunInAnotherProcess("run", HelmsDeep.ScenarioPath, "--seed", "1");

        Assert.Contains("Théoden", expected.ToString(), StringComparison.Ordinal);
        Assert.Equal(Encoding.UTF8.GetBytes(expected.ToString()), written);
    }

    private static async Task<byte[]> RunInAnotherProcess(params string[] args)
    {
        var psi = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "lotr-tactics.dll"));
        foreach (string arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Could not start dotnet.");
        using var stdout = new MemoryStream();
        var copying = process.StandardOutput.BaseStream.CopyToAsync(stdout);
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await process.WaitForExitAsync(timeout.Token);
        await copying;
        Assert.Equal((Program.Success, ""), (process.ExitCode, await stderr));
        return stdout.ToArray();
    }
}
