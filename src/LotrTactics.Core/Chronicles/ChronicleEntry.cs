using LotrTactics.Core.Calendars;

namespace LotrTactics.Core.Chronicles;

/// <summary>
/// One event in the chronicle: the tick and date it happened on, its text rendered from a template, and which factions
/// know about it (design §11).
/// </summary>
/// <remarks>
/// An entry a run writes keeps its template and what fills it, and puts its date and text into words when they are first read,
/// so a batch, which reads none of them, doesn't render thousands of entries a run. What fills it never changes.
/// </remarks>
public sealed record ChronicleEntry
{
    private readonly DateInWords _date;
    private readonly ChronicleTemplate? _template;
    private readonly SlotValues _values;
    private string? _text;

    public ChronicleEntry(int tick, string date, string text)
    {
        ArgumentNullException.ThrowIfNull(date);
        ArgumentNullException.ThrowIfNull(text);
        Tick = tick;
        _date = new DateInWords(date);
        _text = text;
    }

    /// <summary>An entry with the text <paramref name="template"/> has with <paramref name="values"/> in its slots, and the date.</summary>
    /// <exception cref="ArgumentException">A slot the template uses has no value.</exception>
    internal ChronicleEntry(int tick, DateInWords date, ChronicleTemplate template, ReadOnlySpan<(string Slot, string Value)> values)
    {
        Tick = tick;
        _date = date;
        Kind = template.Kind;
        if (template.TryFill(values, ref _values))
        {
            _template = template;
        }
        else
        {
            _text = template.Render([(ChronicleSlots.Date, date.Text), .. values]);
        }
    }

    public int Tick { get; init; }

    public string Date
    {
        get => _date.Text;
        init => _date = new DateInWords(value);
    }

    public string Text
    {
        get => _text ??= _template!.Render(Date, in _values);
        init => _text = value;
    }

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

/// <summary>A date as the chronicle writes it, put into words once it is first read, for all the entries that have it.</summary>
internal sealed class DateInWords
{
    private readonly Calendar? _calendar;
    private readonly CalendarDate _date;
    private string? _text;

    public DateInWords(Calendar calendar, CalendarDate date)
    {
        _calendar = calendar;
        _date = date;
    }

    public DateInWords(string text) => _text = text;

    public string Text => _text ??= _calendar!.Format(_date);
}
