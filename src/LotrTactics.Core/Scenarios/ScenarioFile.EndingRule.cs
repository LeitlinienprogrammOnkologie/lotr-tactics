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
///     "draw": "{date}: ...",
///     "undecided": "{date}: ..."
///   }
/// },
/// "sides": [ { "id": "...", "name": "...", "templates": {
///   "wins": "{date}: ..." } } ]   // each side's own closing entry for its win, with the slot {date}
/// </code>
/// A scenario needs the closing entries its runs can reach. The end conditions are checked before the ending rule, so a
/// date end condition that ends every run by the day the rule could first end one makes that ending unreachable:
/// <list type="bullet">
/// <item>each side's <c>wins</c> and <c>draw</c> are needed once a character is on a side, or the scenario can put one
/// on a side by moving a disposition or corrupting them, unless a date end condition ends every run by the day a last
/// stand opened on the first day would close.</item>
/// <item><c>undecided</c> is needed unless a date end condition ends every run by the day the stall rule would end a run
/// in which no one ever changed state.</item>
/// </list>
/// No end condition may take the id of one of the rule's own endings (<see cref="Scenarios.EndingRule.Endings"/>), such as a
/// side's win, <c>west-wins</c>, since
/// a run records either as how it ended.
/// </summary>
public static partial class ScenarioFile
{
    /// <param name="onSidesBy">
    /// Where the scenario first says something that can put a character on a side though none starts on one, or null
    /// (<see cref="WhatPutsCharactersOnASide"/>).
    /// </param>
    /// <param name="declared">The sides as the scenario declares them, each with its own templates.</param>
    private static EndingRule EndingRule(EndingRuleData? data, IReadOnlyList<SideData> declared, Scenario scenario, string? onSidesBy)
    {
        data ??= new EndingRuleData();
        var rule = new EndingRule(
            LastStandDays(data.LastStandDays ?? Scenarios.EndingRule.Default.LastStandDays),
            StallDays(data.StallDays ?? Scenarios.EndingRule.Default.StallDays))
        {
            Sides = scenario.Sides.Declared,
        };
        CheckEndConditionIds(scenario.EndConditions, rule);
        var templates = data.Templates ?? new EndingTemplatesData();
        bool onSides = scenario.Characters.Any(c => !scenario.SideOf(c.Id).IsNeutral);
        bool sideEndingsReached = (onSides || onSidesBy is not null) && !DateEndsEveryRunBy(scenario, rule.LastStandDays);
        bool stallReached = !DateEndsEveryRunBy(scenario, rule.StallDays);
        string lastStand = $"{(onSides ? "the scenario has characters on sides" : $"{onSidesBy} can put characters on a side")}, and no date end condition ends its runs before a last stand of {rule.LastStandDays} days can close";
        string stall = $"no date end condition ends the scenario's runs before {rule.StallDays} days can pass without a change of state";
        var wins = new Dictionary<string, ChronicleTemplate>(StringComparer.Ordinal);
        for (int i = 0; i < declared.Count; i++)
        {
            if (Template($"sides[{i}].templates.wins", declared[i].Templates?.Wins, sideEndingsReached, lastStand) is { } win)
            {
                wins[declared[i].Id] = win;
            }
        }

        return rule with
        {
            Templates = new EndingTemplates(
                Template("endingRule.templates.draw", templates.Draw, sideEndingsReached, lastStand),
                Template("endingRule.templates.undecided", templates.Undecided, stallReached, stall))
            {
                Wins = wins,
            },
        };

        static int LastStandDays(int days) =>
            days >= 0 ? days : throw new FormatException($"endingRule.lastStandDays must be 0 or more, but is {days}.");

        static int StallDays(int days) =>
            days >= 1 ? days : throw new FormatException($"endingRule.stallDays must be 1 or more, but is {days}.");

        static ChronicleTemplate? Template(string where, string? text, bool needed, string because) =>
            text is not null ? At(where, () => ChronicleTemplate.Parse(text, ChronicleSlots.Date).As("ending"))
            : needed ? throw new FormatException($"{where} is needed, because {because}.")
            : null;
    }

    private static void CheckEndConditionIds(IReadOnlyList<EndCondition> conditions, EndingRule rule)
    {
        for (int i = 0; i < conditions.Count; i++)
        {
            if (rule.Endings.Contains(conditions[i].Id, StringComparer.Ordinal))
            {
                throw new FormatException(
                    $"endConditions[{i}].id is '{conditions[i].Id}', which is one of the ending rule's own endings ({string.Join(", ", rule.Endings)}).");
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

    private sealed record EndingTemplatesData(string? Draw = null, string? Undecided = null);
}
