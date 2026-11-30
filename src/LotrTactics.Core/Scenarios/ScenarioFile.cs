using System.Text.Json.Serialization;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Chronicles;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// Loads a scenario file. Its shape so far:
/// <code>
/// {
///   "name": "...",
///   "calendar": "../calendars/shire-reckoning.json",   // relative to the scenario file
///   "start": "23 September 3018",                       // a date on that calendar
///   "templates": { "start": "{date}: ..." },
///   "endConditions": [ { "kind": "date", "id": "...", "date": "30 October 3018", "template": "{date}: ..." } ]
/// }
/// </code>
/// </summary>
public static class ScenarioFile
{
    /// <exception cref="ScenarioException">The file, or a file it references, is missing or invalid.</exception>
    public static Scenario Load(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var data = DataFile.Read<ScenarioData>(path, "scenario");
        var calendar = CalendarFile.Load(DataFile.Resolve(path, data.Calendar));
        try
        {
            return new Scenario(
                data.Name,
                calendar,
                At("start", () => calendar.Parse(data.Start)),
                new ScenarioTemplates(At("templates.start", () => ChronicleTemplate.Parse(data.Templates.Start, ChronicleSlots.Date))),
                EndConditions(data.EndConditions, calendar));
        }
        catch (FormatException e)
        {
            throw new ScenarioException($"The scenario file '{path}' is not valid: {e.Message}", e);
        }
    }

    private static List<EndCondition> EndConditions(IReadOnlyList<EndConditionData> data, Calendar calendar)
    {
        if (data.Count == 0)
        {
            throw new FormatException("endConditions must list at least one end condition, or the run would never end.");
        }

        var conditions = new List<EndCondition>();
        for (int i = 0; i < data.Count; i++)
        {
            string where = $"endConditions[{i}]";
            var condition = data[i] switch
            {
                DateEndConditionData date => new DateEndCondition(
                    date.Id,
                    At($"{where}.date", () => calendar.Parse(date.Date)),
                    At($"{where}.template", () => ChronicleTemplate.Parse(date.Template, ChronicleSlots.Date))),
                _ => throw new FormatException($"{where} has a kind this version cannot read."),
            };

            if (string.IsNullOrWhiteSpace(condition.Id) || conditions.Exists(c => string.Equals(c.Id, condition.Id, StringComparison.Ordinal)))
            {
                throw new FormatException($"{where}.id must be present and unique, but is '{condition.Id}'.");
            }

            conditions.Add(condition);
        }

        return conditions;
    }

    /// <summary>Runs <paramref name="read"/>, prefixing any format error with where in the file it happened.</summary>
    private static T At<T>(string where, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (FormatException e)
        {
            throw new FormatException($"{where}: {e.Message}", e);
        }
    }

    private sealed record ScenarioData(
        string Name,
        string Calendar,
        string Start,
        TemplatesData Templates,
        IReadOnlyList<EndConditionData> EndConditions);

    private sealed record TemplatesData(string Start);

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(DateEndConditionData), "date")]
    private abstract record EndConditionData(string Id, string Template);

    private sealed record DateEndConditionData(string Id, string Date, string Template) : EndConditionData(Id, Template);
}
