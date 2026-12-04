using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using LotrTactics.Core.Batches;

namespace LotrTactics.Cli;

/// <summary>
/// Plays a batch's runs in several processes of this CLI (ADR-0004, amended December 2026). Each process has one block of
/// the seeds, plays them as a batch in one process would, and hands over what the report tallies of each run. The runs are
/// then tallied in seed order, by the same code as the runs of one process, so the report is the same.
/// </summary>
internal static partial class BatchProcesses
{
    /// <summary>
    /// The option of batch that makes it play a block of another process's batch and hand its runs over
    /// (<see cref="HandOver"/>), instead of printing a report. It names that process, and is only for this class to give,
    /// so the usage says it is not for use by hand rather than offering it.
    /// </summary>
    public const string BlockOption = "--block-of";

    /// <summary>Plays each of <paramref name="blocks"/> in a process of its own, all at once, and gives their runs in seed order.</summary>
    /// <param name="args">
    /// The batch's own arguments, after its name. Each process is given them as they are, followed by the seeds of its
    /// block: the last --runs and --first-seed count.
    /// </param>
    /// <exception cref="BatchProcessException">
    /// A process failed. It is the first in seed order, so the error is the same each time, and no other is left running.
    /// </exception>
    public static IReadOnlyList<BatchedRun> Play(IReadOnlyList<string> args, IReadOnlyList<SeedRange> blocks)
    {
        var processes = new List<BlockProcess>();
        try
        {
            foreach (var seeds in blocks)
            {
                processes.Add(new BlockProcess(args, seeds));
            }

            return [.. processes.SelectMany(p => p.Runs())];
        }
        finally
        {
            processes.ForEach(p => p.Dispose());
        }
    }

    /// <summary>
    /// Plays <paramref name="runs"/> and writes each as a line of JSON, for the process <paramref name="batchProcess"/>,
    /// whose batch they are. It stops after the run being played if that process has ended: nothing else would tell it, as
    /// the console's streams take a pipe nobody reads for a success.
    /// </summary>
    public static void HandOver(IEnumerable<BatchedRun> runs, int batchProcess, TextWriter output)
    {
        using var batch = Process.GetProcessById(batchProcess);
        foreach (var run in runs)
        {
            if (batch.HasExited)
            {
                return;
            }

            output.WriteLine(JsonSerializer.Serialize(run, BlockJson.Default.BatchedRun));
        }
    }

    /// <summary>One process of the CLI, playing the runs of one block of seeds.</summary>
    private sealed class BlockProcess : IDisposable
    {
        private readonly SeedRange _seeds;
        private readonly Process _process;
        private readonly List<string> _output = [];
        private readonly StringBuilder _error = new();

        public BlockProcess(IReadOnlyList<string> args, SeedRange seeds)
        {
            _seeds = seeds;
            var start = ThisProgram();
            start.UseShellExecute = false;
            start.RedirectStandardOutput = true;
            start.RedirectStandardError = true;
            start.StandardOutputEncoding = Encoding.UTF8;
            start.StandardErrorEncoding = Encoding.UTF8;
            string[] ofBlock =
            [
                "--runs", seeds.Count.ToString(CultureInfo.InvariantCulture),
                "--first-seed", seeds.First.ToString(CultureInfo.InvariantCulture),
                BlockOption, Environment.ProcessId.ToString(CultureInfo.InvariantCulture),
            ];
            foreach (string arg in (string[])["batch", .. args, .. ofBlock])
            {
                start.ArgumentList.Add(arg);
            }

            _process = new Process { StartInfo = start };
            _process.OutputDataReceived += (_, line) =>
            {
                if (line.Data is not null)
                {
                    _output.Add(line.Data);
                }
            };
            _process.ErrorDataReceived += (_, line) =>
            {
                if (line.Data is not null)
                {
                    _error.AppendLine(line.Data);
                }
            };
            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
        }

        /// <summary>Waits for the process to end, and gives its runs, in seed order.</summary>
        /// <exception cref="BatchProcessException">The process failed.</exception>
        public IEnumerable<BatchedRun> Runs()
        {
            _process.WaitForExit();
            return _process.ExitCode == Program.Success
                ? _output.Select(line => JsonSerializer.Deserialize(line, BlockJson.Default.BatchedRun)!)
                : throw new BatchProcessException(_seeds, _process.ExitCode, _error.ToString());
        }

        /// <summary>Stops the process, if it is still running.</summary>
        public void Dispose()
        {
            _process.Kill();
            _process.Dispose();
        }

        /// <summary>
        /// Starts this CLI anew: its executable, or where it was built without one, its assembly through dotnet. Not
        /// <see cref="Environment.ProcessPath"/>, which is another program where one hosts the CLI, as the tests do.
        /// </summary>
        private static ProcessStartInfo ThisProgram()
        {
            string assembly = typeof(Program).Assembly.Location;
            string executable = Path.ChangeExtension(assembly, OperatingSystem.IsWindows() ? ".exe" : null);
            return File.Exists(executable) ? new ProcessStartInfo(executable) : new ProcessStartInfo("dotnet") { ArgumentList = { assembly } };
        }
    }

    /// <summary>The source-generated metadata for the runs handed over.</summary>
    [JsonSerializable(typeof(BatchedRun))]
    private sealed partial class BlockJson : JsonSerializerContext;
}

/// <summary>A process playing a block of a batch's seeds failed. The message names the seeds it had, and gives the error it wrote.</summary>
internal sealed class BatchProcessException(SeedRange seeds, int exitCode, string error)
    : Exception(string.Create(
        CultureInfo.InvariantCulture,
        $"The process with {(seeds.Count == 1 ? $"seed {seeds.First}" : $"seeds {seeds.First} to {seeds.Last}")} failed, with exit code {exitCode}:{Environment.NewLine}{error}"))
{
    /// <summary>The process's exit code, which becomes the batch's.</summary>
    public int ExitCode { get; } = exitCode;
}
