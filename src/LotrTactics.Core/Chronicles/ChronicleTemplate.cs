using System.Text;

namespace LotrTactics.Core.Chronicles;

/// <summary>
/// The wording of a chronicle entry, from scenario data, with slots such as <c>{date}</c> that a run fills
/// in. Which slots a template may use depends on the event it describes, and is checked when it is parsed.
/// </summary>
public sealed class ChronicleTemplate
{
    private readonly IReadOnlyList<Part> _parts;

    private ChronicleTemplate(string text, IReadOnlyList<Part> parts)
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
            if (!availableSlots.Contains(slot, StringComparer.Ordinal))
            {
                string available = string.Join(", ", availableSlots.Select(s => $"{{{s}}}"));
                throw new FormatException($"The template \"{text}\" uses the slot {{{slot}}}, but only {available} can be filled here.");
            }

            if (open > position)
            {
                parts.Add(new Part(text[position..open], IsSlot: false));
            }

            parts.Add(new Part(slot, IsSlot: true));
            position = close + 1;
        }

        return new ChronicleTemplate(text, parts);
    }

    /// <exception cref="ArgumentException">A slot the template uses has no value.</exception>
    public string Render(params ReadOnlySpan<(string Slot, string Value)> values)
    {
        var text = new StringBuilder();
        foreach (var part in _parts)
        {
            text.Append(part.IsSlot ? ValueOf(part.Text, values) : part.Text);
        }

        return text.ToString();
    }

    private static string ValueOf(string slot, ReadOnlySpan<(string Slot, string Value)> values)
    {
        foreach (var (name, value) in values)
        {
            if (string.Equals(name, slot, StringComparison.Ordinal))
            {
                return value;
            }
        }

        throw new ArgumentException($"No value was given for the slot {{{slot}}}.", nameof(values));
    }

    private sealed record Part(string Text, bool IsSlot);
}
