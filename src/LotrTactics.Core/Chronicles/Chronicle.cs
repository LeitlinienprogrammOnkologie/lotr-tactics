namespace LotrTactics.Core.Chronicles;

/// <summary>One event in the chronicle: the tick and date it happened on, and its text rendered from a template.</summary>
public sealed record ChronicleEntry(int Tick, string Date, string Text);

/// <summary>The dated record of the notable events of a run, in the order they happened.</summary>
public sealed class Chronicle
{
    private readonly List<ChronicleEntry> _entries = [];

    public IReadOnlyList<ChronicleEntry> Entries => _entries;

    /// <summary>The chronicle as text: each entry's text on its own line, every line ending in "\n" on every platform.</summary>
    public string ToText() => string.Concat(_entries.Select(e => e.Text + "\n"));

    internal void Add(ChronicleEntry entry) => _entries.Add(entry);
}
