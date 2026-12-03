using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The sets of factions that know of the entries a run writes, each in the scenario's faction order. Only a few are ever
/// needed, so each is listed once, and all the entries known to the same factions share it.
/// </summary>
/// <param name="work">Counts the sets listed.</param>
internal sealed class Knowers(Scenario scenario, WorkCounter work)
{
    /// <summary>With more factions than these, sets are listed anew each time.</summary>
    private const int MostFactions = 128;

    /// <summary>Each set by the factions in it, the bit at each one's index.</summary>
    private readonly Dictionary<UInt128, IReadOnlyList<string>> _sets = [];

    /// <summary>The set with <paramref name="faction"/> alone in it, one of the scenario's.</summary>
    public IReadOnlyList<string> Only(string faction) => Listed(Bit(faction)) ?? List([faction]);

    /// <summary>The set with those of <paramref name="factions"/> and <paramref name="others"/> in it, each one of the scenario's.</summary>
    public IReadOnlyList<string> Of(IReadOnlyList<string> factions, IReadOnlyList<string> others) =>
        Listed(Bits(factions) | Bits(others)) ?? List([.. factions, .. others]);

    private IReadOnlyList<string>? Listed(UInt128 factions) =>
        scenario.Factions.Count <= MostFactions ? _sets.GetValueOrDefault(factions) : null;

    private List<string> List(List<string> factions)
    {
        work.ListedKnowers();
        var listed = scenario.InFactionOrder(factions);
        if (scenario.Factions.Count <= MostFactions)
        {
            _sets[Bits(listed)] = listed;
        }

        return listed;
    }

    private UInt128 Bits(IReadOnlyList<string> factions)
    {
        UInt128 bits = 0;
        for (int i = 0; i < factions.Count; i++)
        {
            bits |= Bit(factions[i]);
        }

        return bits;
    }

    private UInt128 Bit(string faction) => UInt128.One << scenario.IndexOfFaction(faction);
}
