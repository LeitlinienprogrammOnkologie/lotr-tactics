using System.Buffers;
using System.Globalization;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using LotrTactics.Core.Placements;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;
using LotrTactics.Core.Snapshots;

namespace LotrTactics.Web.Engine;

/// <summary>
/// What JavaScript can do with runs (ADR-0004): start one from a scenario's text and a seed, step it, let Fate place and
/// withdraw on its current tick, and read its snapshot and the chronicle entries after a given one. Strings in and out,
/// JSON where they carry records. Each run is known to JavaScript by a number <see cref="Start"/> gives. A call the core
/// rejects throws, and JavaScript gets an <c>Error</c> with the core's message.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class RunExports
{
    private static readonly Dictionary<int, Run> Runs = [];
    private static int _lastId;

    /// <summary>
    /// Starts a run of the scenario file <paramref name="scenario"/> with <paramref name="seed"/>, reading it and the
    /// files it references from <paramref name="files"/>: a JSON object whose keys are full paths, such as
    /// <c>"/data/scenarios/helms-deep.json"</c>, and whose values are the files' texts.
    /// </summary>
    /// <param name="seed">The seed as a decimal string, since a JavaScript number cannot hold every 64-bit seed.</param>
    /// <returns>The number that names the run in the other calls.</returns>
    [JSExport]
    public static int Start(string scenario, string files, string seed)
    {
        var texts = Texts(files);
        var run = Run.Start(ScenarioFile.Parse(scenario, path => texts.GetValueOrDefault(path)), ulong.Parse(seed, NumberStyles.None, CultureInfo.InvariantCulture));
        Runs.Add(++_lastId, run);
        return _lastId;
    }

    /// <summary>
    /// Simulates up to <paramref name="ticks"/> ticks of the run, fewer if it ends first, and says where it stands:
    /// <c>{"tick": 3, "endedBy": null}</c>, with the id of its ending once it has one.
    /// </summary>
    [JSExport]
    public static string Step(int run, int ticks)
    {
        var r = Of(run);
        for (int i = 0; i < ticks && !r.IsOver; i++)
        {
            r.SimulateTick();
        }

        return Json(w =>
        {
            w.WriteNumber("tick", r.Tick);
            w.WriteString("endedBy", r.EndedBy);
        });
    }

    /// <summary>Fate places on <paramref name="anchor"/> now (<see cref="Run.Place"/>): <c>{"anchor", "shift", "tick"}</c>.</summary>
    [JSExport]
    public static string Place(int run, string anchor, int shift)
    {
        var placement = Of(run).Place(anchor, shift);
        return Json(w =>
        {
            w.WriteString("anchor", placement.Anchor);
            w.WriteNumber("shift", placement.Shift);
            w.WriteNumber("tick", placement.Tick);
        });
    }

    /// <summary>Fate withdraws from <paramref name="anchor"/> now (<see cref="Run.Withdraw"/>): <c>{"anchor", "tick"}</c>.</summary>
    [JSExport]
    public static string Withdraw(int run, string anchor)
    {
        var withdrawal = Of(run).Withdraw(anchor);
        return Json(w =>
        {
            w.WriteString("anchor", withdrawal.Anchor);
            w.WriteNumber("tick", withdrawal.Tick);
        });
    }

    /// <summary>The run's state now, as <see cref="RunJson.Write(Core.Snapshots.RunSnapshot)"/> writes it.</summary>
    [JSExport]
    public static string Snapshot(int run) => RunJson.Write(Of(run).Snapshot());

    /// <summary>
    /// The chronicle entries after the first <paramref name="seen"/>, all of them or those <paramref name="faction"/>
    /// knows of, as <see cref="RunJson.Write(Core.Chronicles.ChroniclePage)"/> writes the page.
    /// </summary>
    [JSExport]
    public static string ChronicleAfter(int run, int seen, string? faction)
    {
        var chronicle = Of(run).Chronicle;
        return RunJson.Write(faction is null ? chronicle.After(seen) : chronicle.After(seen, faction));
    }

    /// <summary>Forgets the run, so its number names nothing.</summary>
    [JSExport]
    public static void End(int run) => Runs.Remove(run);

    private static Run Of(int run) =>
        Runs.TryGetValue(run, out var r) ? r : throw new ArgumentException($"No run is numbered {run}.", nameof(run));

    private static Dictionary<string, string> Texts(string files)
    {
        using var document = JsonDocument.Parse(files);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("The files must be a JSON object of paths and texts.", nameof(files));
        }

        return document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "", StringComparer.Ordinal);
    }

    private static string Json(Action<Utf8JsonWriter> write)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            write(writer);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}
