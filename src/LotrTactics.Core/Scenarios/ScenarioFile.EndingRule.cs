using LotrTactics.Core.Chronicles;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// The ending rule (design §10), which applies to every run. Its shape, all optional:
/// <code>
/// "endingRule": {
///   "lastStandDays": 90,     // 0 or more; 90 if left out
///   "stallDays": 365,        // 1 or more; 365 if left out
///   "templates": {           // each with the slot {date}
///     "goodWins": "{date}: ...",
///     "evilWins": "{date}: ...",
///     "draw": "{date}: ...",
///     "undecided": "{date}: ..."
///   }
/// }
/// </code>
/// A scenario needs the closing entries its runs can reach. The end conditions are checked before the ending rule, so a
/// date end condition that ends every run by the day the rule could first end one makes that ending unreachable:
/// <list type="bullet">
/// <item><c>goodWins</c>, <c>evilWins</c> and <c>draw</c> are needed once a character is on a side, or the scenario can
/// put one on a side by moving a disposition, unless a date end condition ends every run by the day a last stand opened
/// on the first day would close.</item>
/// <item><c>undecided</c> is needed unless a date end condition ends every run by the day the stall rule would end a run
/// in which no one ever changed state.</item>
/// </list>
/// No end condition may take the id of one of the rule's own endings (<see cref="Scenarios.EndingRule.Endings"/>), since
/// a run records either as how it ended.
/// </summary>
public static partial class ScenarioFile
{
    /// <param name="onSidesBy">
    /// Where the scenario first says something that can put a character on a side though none starts on one, or null
    /// (<see cref="WhatPutsCharactersOnASide"/>).
    /// </param>
    private static EndingRule EndingRule(EndingRuleData? data, Scenario scenario, string? onSidesBy)
    {
        CheckEndConditionIds(scenario.EndConditions);
        data ??= new EndingRuleData();
        var rule = new EndingRule(
            LastStandDays(data.LastStandDays ?? Scenarios.EndingRule.Default.LastStandDays),
            StallDays(data.StallDays ?? Scenarios.EndingRule.Default.StallDays));
        var templates = data.Templates ?? new EndingTemplatesData();
        bool onSides = scenario.Characters.Any(c => scenario.SideOf(c.Id) != Side.Neutral);
        bool sideEndingsReached = (onSides || onSidesBy is not null) && !DateEndsEveryRunBy(scenario, rule.LastStandDays);
        bool stallReached = !DateEndsEveryRunBy(scenario, rule.StallDays);
        string lastStand = $"{(onSides ? "the scenario has characters on sides" : $"{onSidesBy} can put characters on a side")}, and no date end condition ends its runs before a last stand of {rule.LastStandDays} days can close";
        string stall = $"no date end condition ends the scenario's runs before {rule.StallDays} days can pass without a change of state";
        return rule with
        {
            Templates = new EndingTemplates(
                Template("goodWins", templates.GoodWins, sideEndingsReached, lastStand),
                Template("evilWins", templates.EvilWins, sideEndingsReached, lastStand),
                Template("draw", templates.Draw, sideEndingsReached, lastStand),
                Template("undecided", templates.Undecided, stallReached, stall)),
        };

        static int LastStandDays(int days) =>
            days >= 0 ? days : throw new FormatException($"endingRule.lastStandDays must be 0 or more, but is {days}.");

        static int StallDays(int days) =>
            days >= 1 ? days : throw new FormatException($"endingRule.stallDays must be 1 or more, but is {days}.");

        static ChronicleTemplate? Template(string key, string? text, bool needed, string because) =>
            text is not null ? At($"endingRule.templates.{key}", () => ChronicleTemplate.Parse(text, ChronicleSlots.Date).As("ending"))
            : needed ? throw new FormatException($"endingRule.templates.{key} is needed, because {because}.")
            : null;
    }

    private static void CheckEndConditionIds(IReadOnlyList<EndCondition> conditions)
    {
        for (int i = 0; i < conditions.Count; i++)
        {
            if (Scenarios.EndingRule.Endings.Contains(conditions[i].Id, StringComparer.Ordinal))
            {
                throw new FormatException(
                    $"endConditions[{i}].id is '{conditions[i].Id}', which is one of the ending rule's own endings ({string.Join(", ", Scenarios.EndingRule.Endings)}).");
            }
        }
    }

    /// <summary>Whether a date end condition of <paramref name="scenario"/> holds on <paramref name="tick"/>, if not before.</summary>
    private static bool DateEndsEveryRunBy(Scenario scenario, int tick)
    {
        var dates = scenario.EndConditions.OfType<DateEndCondition>().Select(c => c.Date).ToList();
        if (dates.Count == 0)
        {
            return false;
        }

        var earliest = dates.Min();
        var date = scenario.Start;
        for (int day = 0; day < tick && date < earliest; day++)
        {
            date = scenario.Calendar.NextDay(date);
        }

        return date >= earliest;
    }

    private sealed record EndingRuleData(int? LastStandDays = null, int? StallDays = null, EndingTemplatesData? Templates = null);

    private sealed record EndingTemplatesData(string? GoodWins = null, string? EvilWins = null, string? Draw = null, string? Undecided = null);
}
