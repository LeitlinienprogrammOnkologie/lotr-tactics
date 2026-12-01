namespace LotrTactics.Core.Chronicles;

/// <summary>
/// One event in the chronicle: the tick and date it happened on, its text rendered from a template, and which factions
/// know about it (design §11).
/// </summary>
public sealed record ChronicleEntry(int Tick, string Date, string Text)
{
    /// <summary>The ids of the factions that know about the event, in the scenario's faction order.</summary>
    public IReadOnlyList<string> KnownTo { get; init; } = [];

    /// <summary>
    /// What kind of event it is: the kind of the template it was written from (<see cref="ChronicleTemplate.Kind"/>), so a
    /// viewer can tell travel from sightings, anchors and battles without reading the text.
    /// </summary>
    public string Kind { get; init; } = "";

    /// <summary>Entries are equal when their tick, date, text, kind and the factions that know about them are.</summary>
    public bool Equals(ChronicleEntry? other) =>
        other is not null
        && Tick == other.Tick
        && string.Equals(Date, other.Date, StringComparison.Ordinal)
        && string.Equals(Text, other.Text, StringComparison.Ordinal)
        && string.Equals(Kind, other.Kind, StringComparison.Ordinal)
        && KnownTo.SequenceEqual(other.KnownTo, StringComparer.Ordinal);

    /// <summary>Only the tick: string hash codes vary between processes, and nothing in a run hashes entries.</summary>
    public override int GetHashCode() => Tick;
}

/// <summary>
/// Chronicle entries a viewer has not read yet (<see cref="Chronicle.After(int)"/>), as plain data that serialises to
/// JSON (ADR-0004).
/// </summary>
/// <param name="Entries">The new entries, in the order they happened.</param>
/// <param name="Seen">How many entries the true chronicle holds now: what the viewer has seen, to ask after next time.</param>
public sealed record ChroniclePage(IReadOnlyList<ChronicleEntry> Entries, int Seen);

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

    /// <summary>
    /// The entries after the first <paramref name="seen"/> of the true chronicle, for a viewer that has already read
    /// those (design §11). Start from 0, and pass each page's <see cref="ChroniclePage.Seen"/> to the next call.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="seen"/> is below 0 or more than the chronicle holds.</exception>
    public ChroniclePage After(int seen) => new([.. New(seen)], _entries.Count);

    /// <summary>
    /// The entries after the first <paramref name="seen"/> of the true chronicle that <paramref name="faction"/> knows
    /// about: its view, read as <see cref="After(int)"/> reads the true chronicle, counting the true chronicle as seen.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="seen"/> is below 0 or more than the chronicle holds.</exception>
    public ChroniclePage After(int seen, string faction) =>
        new([.. New(seen).Where(e => e.KnownTo.Contains(faction, StringComparer.Ordinal))], _entries.Count);

    /// <summary>The true chronicle as text: each entry's text on its own line, every line ending in "\n" on every platform.</summary>
    public string ToText() => ToText(_entries);

    /// <summary><paramref name="faction"/>'s view of the chronicle as text, written as <see cref="ToText()"/> writes it.</summary>
    public string ToText(string faction) => ToText(ViewOf(faction));

    internal void Add(ChronicleEntry entry) => _entries.Add(entry);

    private IEnumerable<ChronicleEntry> New(int seen)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seen);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(seen, _entries.Count);
        return _entries.Skip(seen);
    }

    private static string ToText(IEnumerable<ChronicleEntry> entries) => string.Concat(entries.Select(e => e.Text + "\n"));
}
