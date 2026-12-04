using LotrTactics.Core.Anchors;

namespace LotrTactics.Core.Scenarios;

/// <summary>
/// What an anchor says of its part in the story (design §3, §4, ADR-0010):
/// <code>
/// "hinge": true,              // optional, false by default: whether the story swings on it
/// "source": "Appendix B",     // where the event comes from, in the scenario's own words; optional unless the scenario has "fate.odds"
/// "follows": "anchor-id"      // optional: the anchor it follows from, in any of the scenario's files
/// </code>
/// With "fate.odds" (ScenarioFile.Fate.cs), a hinge's probability is above 0 and below 1, since odds can't move either.
/// An anchor may follow one that follows another, but never round in a circle, since the viewer shows each under the one it
/// follows. Nothing in a run reads what an anchor follows, so its preconditions still say what must have happened first.
/// </summary>
public static partial class ScenarioFile
{
    /// <summary>Checks that each of the anchors of a scenario with the odds price has a source, and that its odds can be moved if it's a hinge.</summary>
    private static void CheckAnchorsForOdds(ScenarioList<Anchor> anchors)
    {
        for (int i = 0; i < anchors.Count; i++)
        {
            var anchor = anchors[i];
            if (string.IsNullOrWhiteSpace(anchor.Source))
            {
                throw new FormatException($"{anchors.WhereIs(i)}.source is needed, because the scenario has fate.odds.");
            }

            if (anchor is { Hinge: true, Probability: <= 0 or >= 1 })
            {
                throw new FormatException(
                    $"{anchors.WhereIs(i)}.probability must be more than 0 and less than 1 for a hinge, since fate.odds can't move either, but is {anchor.Probability}.");
            }
        }
    }

    /// <summary>Checks that each anchor that follows another names one of the scenario's, and that none follows itself in the end.</summary>
    private static void CheckFollows(ScenarioList<Anchor> anchors)
    {
        var followed = anchors.ToDictionary(a => a.Id, a => a.Follows, StringComparer.Ordinal);
        for (int i = 0; i < anchors.Count; i++)
        {
            if (anchors[i].Follows is { } follows && !followed.ContainsKey(follows))
            {
                throw new FormatException($"{anchors.WhereIs(i)}.follows names '{follows}', which is not one of the scenario's anchors.");
            }
        }

        for (int i = 0; i < anchors.Count; i++)
        {
            string id = anchors[i].Id;
            var chain = new List<string>();
            for (string? next = followed[id]; next is not null && !chain.Contains(next, StringComparer.Ordinal); next = followed[next])
            {
                chain.Add(next);
            }

            // A chain that runs into a circle it isn't part of stops there too. The circle is named at the first anchor on it.
            if (chain.Contains(id, StringComparer.Ordinal))
            {
                throw new FormatException(
                    $"{anchors.WhereIs(i)}.follows goes round in a circle: '{id}' follows {string.Join(", which follows ", chain.Select(c => $"'{c}'"))}.");
            }
        }
    }
}
