using LotrTactics.Core.Armies;
using LotrTactics.Core.Calendars;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Runs;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// Detection of and by armies (spec, "Beliefs about armies"; design §9), beside <see cref="Detection"/>, which settles
/// companies searching companies. Each day, every company and every army searches every army, and every army searches
/// every company, that is in sight as <see cref="Detection"/> has it, at the scenario's reach. Only enemies search each
/// other: a sighting goes to each of the searcher's factions that is on a side hostile to one of the other's, each on
/// its side as it is now. An army's faction is the one it fights for; a company's are those of its members who act
/// (<see cref="Detection.FactionsOf"/>).
/// </summary>
/// <remarks>
/// <para>
/// The search is the usual contest: the searcher's perception against the other's stealth. An army has no ratings of
/// its own, so it searches and hides as a character with every rating at <see cref="Ratings.Unrated"/> would. A search
/// for an army adds the scenario's army detection bonus (<see cref="BattleRules.ArmyDetectionBonus"/>), so an army within
/// reach is in practice always seen; an army searching a company does not, and has to beat the company's weakest
/// stealth like anyone else. How far an army on a route is from a place is counted in the route's travel days, whatever
/// its march pace.
/// </para>
/// <para>
/// Each contest draws from the "detection" stream at (searcher id, tick, searched id), keyed by <see cref="EntityKey"/>,
/// as <see cref="Detection"/> does. Army ids differ from company ids, so these draws never meet a company's.
/// </para>
/// </remarks>
internal static class ArmyDetection
{
    private static readonly RandomStream Stream = RandomStream.Named("detection");

    /// <summary>
    /// <paramref name="searcher"/> searches <paramref name="target"/>, which is in its sight. At least one of them is an army.
    /// The sightings follow each other in the order of the searcher's factions.
    /// </summary>
    /// <param name="sightings">Takes the sightings made.</param>
    public static void Search(Party searcher, Party target, TickContext context, DaysSightings sightings)
    {
        var (scenario, states, sides, tick, date) = (context.Scenario, context.States, context.Dispositions, context.Tick, context.Date);
        var learners = searcher.Factions
            .Where(f => target.Factions.Any(t => sides.AreHostile(sides.SideOf(f), sides.SideOf(t))))
            .ToList();
        if (learners.Count == 0)
        {
            return;
        }

        var key = new DrawKey(Stream, context.Random.KeyOf(searcher.Id), (ulong)tick, context.Random.KeyOf(target.Id));
        double bonus = target.Army is null ? 0 : scenario.Battles.ArmyDetectionBonus;
        if (!scenario.ContestCurve.Succeeds(context.Random, key, Perception(searcher, scenario, states), Stealth(target, scenario, states), bonus))
        {
            return;
        }

        if (target.Army is { } army)
        {
            sightings.OfArmies.AddRange(
                learners.Select(f => new ArmySighting(f, searcher.Id, army.Id, army.Faction, army.Strength, army.Position, tick, date)));
        }
        else
        {
            var company = target.Company!;
            sightings.ByArmies.AddRange(learners.Select(f => new Sighting(f, searcher.Id, company.Id, company.Members, company.Position, tick, date)));
        }
    }

    private static int Perception(Party party, Scenario scenario, CharacterStates states) =>
        party.Company is { } company ? Detection.BestPerception(company, scenario, states.Acts) : Ratings.Unrated;

    private static int Stealth(Party party, Scenario scenario, CharacterStates states) =>
        party.Company is { } company ? Detection.WeakestStealth(company, scenario, states.Acts) : Ratings.Unrated;
}
