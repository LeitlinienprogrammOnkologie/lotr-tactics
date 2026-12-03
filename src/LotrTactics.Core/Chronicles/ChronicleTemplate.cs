using System.Runtime.CompilerServices;

namespace LotrTactics.Core.Chronicles;

/// <summary>
/// The wording of a chronicle entry, from scenario data, with slots such as <c>{date}</c> that a run fills
/// in. Which slots a template may use depends on the event it describes, and is checked when it is parsed.
/// </summary>
public sealed class ChronicleTemplate
{
    private readonly Part[] _parts;

    private ChronicleTemplate(string text, Part[] parts)
    {
        Text = text;
        _parts = parts;
    }

    /// <summary>The template as written in the data.</summary>
    public string Text { get; }

    /// <summary>
    /// What kind of event the template describes, which the entries it writes carry (<see cref="ChronicleEntry.Kind"/>):
    /// its key under <c>templates</c> in the scenario, such as <c>"departure"</c> or <c>"sightingAtPlace"</c>, or
    /// <c>"anchor"</c> for an anchor's and <c>"ending"</c> for an end condition's or the ending rule's. Empty until
    /// <see cref="As(string)"/> names it.
    /// </summary>
    public string Kind { get; private init; } = "";

    /// <summary>This template, as one that describes events of <paramref name="kind"/>.</summary>
    public ChronicleTemplate As(string kind)
    {
        ArgumentException.ThrowIfNullOrEmpty(kind);
        return new ChronicleTemplate(Text, _parts) { Kind = kind };
    }

    /// <exception cref="FormatException">The text has an unclosed or empty slot, or a slot that is not available.</exception>
    public static ChronicleTemplate Parse(string text, params IReadOnlyList<string> availableSlots)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(availableSlots);

        var parts = new List<Part>();
        int position = 0;
        while (position < text.Length)
        {
            int open = text.IndexOfAny(['{', '}'], position);
            if (open < 0)
            {
                parts.Add(new Part(text[position..], IsSlot: false));
                break;
            }

            if (text[open] == '}')
            {
                throw new FormatException($"The template \"{text}\" has a '}}' with no '{{' before it.");
            }

            int close = text.IndexOfAny(['{', '}'], open + 1);
            if (close < 0 || text[close] == '{')
            {
                throw new FormatException($"The template \"{text}\" has a '{{' that is never closed.");
            }

            string slot = text[(open + 1)..close];
            if (availableSlots.FirstOrDefault(s => string.Equals(s, slot, StringComparison.Ordinal)) is not { } available)
            {
                string others = string.Join(", ", availableSlots.Select(s => $"{{{s}}}"));
                throw new FormatException($"The template \"{text}\" uses the slot {{{slot}}}, but only {others} can be filled here.");
            }

            if (open > position)
            {
                parts.Add(new Part(text[position..open], IsSlot: false));
            }

            parts.Add(new Part(available, IsSlot: true));
            position = close + 1;
        }

        return new ChronicleTemplate(text, [.. parts]);
    }

    /// <exception cref="ArgumentException">A slot the template uses has no value.</exception>
    public string Render(params ReadOnlySpan<(string Slot, string Value)> values) => Render(date: null, values);

    /// <summary>Renders the template with <paramref name="date"/> in the <see cref="ChronicleSlots.Date"/> slot, if given, beside <paramref name="values"/>.</summary>
    /// <exception cref="ArgumentException">A slot the template uses has no value.</exception>
    internal string Render(string? date, ReadOnlySpan<(string Slot, string Value)> values)
    {
        var text = new DefaultInterpolatedStringHandler(0, 0, provider: null, stackalloc char[256]);
        foreach (var part in _parts)
        {
            text.AppendLiteral(part.IsSlot ? ValueOf(part.Text, date, values) : part.Text);
        }

        return text.ToStringAndClear();
    }

    private static string ValueOf(string slot, string? date, ReadOnlySpan<(string Slot, string Value)> values)
    {
        if (date is not null && string.Equals(slot, ChronicleSlots.Date, StringComparison.Ordinal))
        {
            return date;
        }

        foreach (var (name, value) in values)
        {
            if (string.Equals(name, slot, StringComparison.Ordinal))
            {
                return value;
            }
        }

        throw new ArgumentException($"No value was given for the slot {{{slot}}}.", nameof(values));
    }

    private readonly record struct Part(string Text, bool IsSlot);
}
