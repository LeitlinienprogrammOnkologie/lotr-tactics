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
/// other: a sighting goes to each of the searcher's factions that is on the side opposed to one of the other's. An army's
/// faction is the one it fights for; a company's are those of its members who act (<see cref="Detection.FactionsOf"/>).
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
    /// The sightings of one tick that involve an army, with companies and armies where they stand at its end: the
    /// companies armies sighted, and the armies anyone sighted. Searchers go in the order of
    /// <paramref name="companies"/>, then of <paramref name="armies"/>, and so do the ones each searches. The sightings of
    /// one detection follow each other in the scenario's faction order.
    /// </summary>
    /// <param name="states">Who acts, and the faction each character is in now.</param>
    public static (List<Sighting> Companies, List<ArmySighting> Armies) OneTick(
        IReadOnlyList<Company> companies,
        IReadOnlyList<Army> armies,
        Scenario scenario,
        KeyedRandom random,
        int tick,
        CalendarDate date,
        CharacterStates states)
    {
        List<Party> parties = [
            .. companies.Select(c => new Party(c.Id, c.Position, Detection.FactionsOf(c, scenario, states), c, null)),
            .. armies.Select(a => new Party(a.Id, SeenAt(a), [a.Faction], null, a))];
        var seenCompanies = new List<Sighting>();
        var seenArmies = new List<ArmySighting>();
        foreach (var searcher in parties)
        {
            foreach (var target in parties)
            {
                if ((searcher.Army is null && target.Army is null)
                    || string.Equals(searcher.Id, target.Id, StringComparison.Ordinal)
                    || !Detection.InSight(searcher.SeenAt, target.SeenAt, scenario.Map, scenario.DetectionReach))
                {
                    continue;
                }

                var learners = searcher.Factions
                    .Where(f => target.Factions.Any(t => SideOf(f, scenario).Opposes(SideOf(t, scenario))))
                    .ToList();
                if (learners.Count == 0)
                {
                    continue;
                }

                var key = new DrawKey(Stream, EntityKey.Of(searcher.Id), (ulong)tick, EntityKey.Of(target.Id));
                double bonus = target.Army is null ? 0 : scenario.Battles.ArmyDetectionBonus;
                if (!scenario.ContestCurve.Succeeds(random, key, Perception(searcher, scenario, states), Stealth(target, scenario, states), bonus))
                {
                    continue;
                }

                if (target.Army is { } army)
                {
                    seenArmies.AddRange(learners.Select(f => new ArmySighting(f, searcher.Id, army.Id, army.Faction, army.Strength, army.Position, tick, date)));
                }
                else
                {
                    var company = target.Company!;
                    seenCompanies.AddRange(learners.Select(f => new Sighting(f, searcher.Id, company.Id, company.Members, company.Position, tick, date)));
                }
            }
        }

        return (seenCompanies, seenArmies);
    }

    /// <summary>
    /// Where <paramref name="army"/> stands for seeing and being seen: on a route, how many of the route's travel days it
    /// has covered, rather than how many days it has marched.
    /// </summary>
    private static Position SeenAt(Army army) =>
        army.Position is OnRoute on ? on with { DaysTravelled = on.DaysTravelled / army.MarchPace } : army.Position;

    private static Side SideOf(string faction, Scenario scenario) =>
        Dispositions.SideOf(scenario.Factions.First(f => string.Equals(f.Id, faction, StringComparison.Ordinal)).Disposition);

    private static int Perception(Party party, Scenario scenario, CharacterStates states) =>
        party.Company is { } company ? Detection.BestPerception(company, scenario, states.Acts) : Ratings.Unrated;

    private static int Stealth(Party party, Scenario scenario, CharacterStates states) =>
        party.Company is { } company ? Detection.WeakestStealth(company, scenario, states.Acts) : Ratings.Unrated;

    /// <summary>
    /// A company or an army, as detection sees it: where it stands (<see cref="SeenAt"/>) and the factions it searches
    /// for, or whose enemies it hides from.
    /// </summary>
    private sealed record Party(string Id, Position SeenAt, List<string> Factions, Company? Company, Army? Army);
}
