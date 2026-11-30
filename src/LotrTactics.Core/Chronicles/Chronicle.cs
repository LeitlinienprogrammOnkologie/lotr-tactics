namespace LotrTactics.Core.Chronicles;

/// <summary>
/// One event in the chronicle: the tick and date it happened on, its text rendered from a template, and which factions
/// know about it (design §11).
/// </summary>
public sealed record ChronicleEntry(int Tick, string Date, string Text)
{
    /// <summary>The ids of the factions that know about the event, in the scenario's faction order.</summary>
    public IReadOnlyList<string> KnownTo { get; init; } = [];

    /// <summary>Entries are equal when their tick, date, text and the factions that know about them are.</summary>
    public bool Equals(ChronicleEntry? other) =>
        other is not null
        && Tick == other.Tick
        && string.Equals(Date, other.Date, StringComparison.Ordinal)
        && string.Equals(Text, other.Text, StringComparison.Ordinal)
        && KnownTo.SequenceEqual(other.KnownTo, StringComparer.Ordinal);

    /// <summary>Only the tick: string hash codes vary between processes, and nothing in a run hashes entries.</summary>
    public override int GetHashCode() => Tick;
}

/// <summary>
/// The dated record of the notable events of a run, in the order they happened. The true chronicle holds every entry;
/// a faction's view holds only the entries that faction knows about.
/// </summary>
public sealed class Chronicle
{
    private readonly List<ChronicleEntry> _entries = [];

    public IReadOnlyList<ChronicleEntry> Entries => _entries;

    /// <summary>The entries <paramref name="faction"/> knows about, in the order they happened.</summary>
    public IReadOnlyList<ChronicleEntry> ViewOf(string faction) =>
        _entries.Where(e => e.KnownTo.Contains(faction, StringComparer.Ordinal)).ToList();

    /// <summary>The true chronicle as text: each entry's text on its own line, every line ending in "\n" on every platform.</summary>
    public string ToText() => ToText(_entries);

    /// <summary><paramref name="faction"/>'s view of the chronicle as text, written as <see cref="ToText()"/> writes it.</summary>
    public string ToText(string faction) => ToText(ViewOf(faction));

    internal void Add(ChronicleEntry entry) => _entries.Add(entry);

    private static string ToText(IEnumerable<ChronicleEntry> entries) => string.Concat(entries.Select(e => e.Text + "\n"));
}
