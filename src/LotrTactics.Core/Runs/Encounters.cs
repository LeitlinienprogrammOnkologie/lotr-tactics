using LotrTactics.Core.Characters;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Two companies on opposite sides met, and at least one spotted the other. <paramref name="Searcher"/> made the first of
/// those sightings and <paramref name="Spotted"/> is the company it spotted, both as they stood before the encounter.
/// </summary>
/// <param name="Changes">The characters subdued or killed, in the order they were settled.</param>
/// <param name="KnownTo">The factions of both companies' active characters, in the scenario's faction order.</param>
/// <param name="Transfers">The items the winners took from those they overcame, in the order of <paramref name="Changes"/>.</param>
internal sealed record Encounter(
    Company Searcher, Company Spotted, IReadOnlyList<StateChange> Changes, IReadOnlyList<string> KnownTo, IReadOnlyList<ItemTransfer> Transfers)
{
    /// <summary>The items those at risk put on to get away (<see cref="Wearing"/>), in the order they were settled.</summary>
    public IReadOnlyList<PutOn> PutOns { get; init; } = [];

    /// <summary>The name of the company a change was brought about by: one of the two in the encounter.</summary>
    public string NameOf(string company) =>
        string.Equals(company, Searcher.Id, StringComparison.Ordinal) ? Searcher.Name : Spotted.Name;
}

/// <summary>
/// Encounters (design §9): when a company spots a company of the other side, it falls upon it. Two companies are
/// enemies when an active character of one is on the side opposing an active character of the other. Here, as
/// everywhere characters act, "active" means those who act (<see cref="StateRules.Acts"/>), so a corrupted character
/// acts for the side they switched to.
/// </summary>
/// <remarks>
/// <para>
/// Each active character of a company the enemy spotted makes a prowess contest against the best prowess among the
/// enemy's active characters. The bonus is the difference between the best leadership in their company and in the
/// enemy's, times <see cref="LeadershipBonus"/>. Winning, they escape and stay as they were. Losing, the enemy's best
/// prowess is set against theirs in a second contest, with the bonus the other way: if the enemy wins it, they are
/// overpowered and taken, subdued and held by the enemy company; if not, they hold out until they are killed. So an
/// outmatched character is mostly taken alive, and an even contest is the deadliest. If both companies spotted each other,
/// the characters of both are at risk. Every outcome is settled against the companies as they stood before the
/// encounter, then applied. Once all are applied, the winners take what those they overcame carried
/// (<see cref="ItemHolders.TakeFrom"/>).
/// </para>
/// <para>
/// Before any of that, a character at risk who holds an item they can wear decides whether to put it on
/// (<see cref="Wearing"/>). Wearing it, they first try to slip away: their stealth with the item's bonus against the
/// best perception among the enemy's active characters. Slipping away, they escape; failing, they make the contests above.
/// </para>
/// <para>
/// A company that spotted more than one enemy meets them one after the other, in the order of the sightings, as it
/// stands after the encounters before. The contests draw from the streams "encounter", "encounter capture" and
/// "encounter slip" at (the character's id, the tick, the enemy company's id), so no draw depends on the order of
/// companies in a scenario.
/// </para>
/// </remarks>
internal static class Encounters
{
    /// <summary>How many points of prowess each point of leadership difference is worth. A tuning value (design §16).</summary>
    public const double LeadershipBonus = 0.5;

    private static readonly RandomStream EscapeStream = RandomStream.Named("encounter");
    private static readonly RandomStream CaptureStream = RandomStream.Named("encounter capture");
    private static readonly RandomStream SlipStream = RandomStream.Named("encounter slip");

    /// <summary>Settles the encounters that <paramref name="sightings"/>, the day's detections, bring about.</summary>
    /// <param name="companies">The companies where they stand at the end of the tick, which the encounters change.</param>
    /// <param name="items">
    /// Who holds each item, which changes as the winners take what those they overcame carried, and which items are worn.
    /// </param>
    /// <param name="pools">The wills that holders weigh the cost of wearing an item against.</param>
    public static List<Encounter> OneTick(
        IReadOnlyList<Sighting> sightings,
        List<Company> companies,
        CharacterStates states,
        ItemHolders items,
        CharacterPools pools,
        Scenario scenario,
        KeyedRandom random,
        int tick)
    {
        var detections = sightings.Select(s => (s.Searcher, Spotted: s.Company)).Distinct().ToList();
        var pairs = new List<(string Searcher, string Spotted)>();
        foreach (var detection in detections)
        {
            if (!pairs.Exists(p => SamePair(p, detection)))
            {
                pairs.Add(detection);
            }
        }

        var encounters = new List<Encounter>();
        foreach (var (first, second) in pairs)
        {
            if (Find(companies, first) is not { } searcher || Find(companies, second) is not { } spotted || !AreEnemies(searcher, spotted, states))
            {
                continue;
            }

            var atRisk = new List<(string Character, Company Own, Company Enemy)>();
            if (detections.Contains((searcher.Id, spotted.Id)))
            {
                atRisk.AddRange(spotted.Members.Where(states.Acts).Select(c => (c, spotted, searcher)));
            }

            if (detections.Contains((spotted.Id, searcher.Id)))
            {
                atRisk.AddRange(searcher.Members.Where(states.Acts).Select(c => (c, searcher, spotted)));
            }

            var involved = Detection.FactionsOf(searcher, scenario, states.Acts).Concat(Detection.FactionsOf(spotted, scenario, states.Acts)).ToList();
            var knownTo = scenario.Factions.Select(f => f.Id).Where(f => involved.Contains(f, StringComparer.Ordinal)).ToList();
            var putOns = new List<PutOn>();
            var outcomes = new List<(string Character, CharacterState Outcome, string By)>();
            foreach (var (character, own, enemy) in atRisk)
            {
                double escape = Contest.Chance(Prowess(character, scenario), BestProwess(enemy, states, scenario), Bonus(own, enemy, states, scenario));
                string? item = Wearing.ToEscape(character, enemy, escape, scenario, states, pools, items, tick);
                var worn = item is null ? null : Wearing.EffectOf(scenario.Item(item));
                if (item is not null && items.Wear(item, tick) is { } use)
                {
                    var factions = Detection.FactionsOf(own, scenario, states.Acts).Append(worn!.SignalTo).ToList();
                    putOns.Add(new PutOn(use, own, scenario.Factions.Select(f => f.Id).Where(f => factions.Contains(f, StringComparer.Ordinal)).ToList()));
                }

                outcomes.Add((character, Outcome(character, own, enemy, worn, states, scenario, random, tick), enemy.Id));
            }

            var changes = new List<StateChange>();
            foreach (var (character, outcome, by) in outcomes)
            {
                if (outcome != CharacterState.Active && states.Change(character, outcome, tick, companies, by) is { } change)
                {
                    changes.Add(change);
                }
            }

            var transfers = changes.SelectMany(change => items.TakeFrom(change, companies, states, tick)).ToList();
            encounters.Add(new Encounter(searcher, spotted, changes, knownTo, transfers) { PutOns = putOns });
        }

        return encounters;
    }

    /// <summary>
    /// What becomes of <paramref name="character"/> of <paramref name="own"/>, fallen upon by <paramref name="enemy"/>,
    /// wearing the item whose effect is <paramref name="worn"/>, if any.
    /// </summary>
    private static CharacterState Outcome(
        string character, Company own, Company enemy, Worn? worn, CharacterStates states, Scenario scenario, KeyedRandom random, int tick)
    {
        if (worn is not null)
        {
            var slip = new DrawKey(SlipStream, EntityKey.Of(character), (ulong)tick, EntityKey.Of(enemy.Id));
            var (perception, hidden) = Wearing.SharpestEyes(enemy, worn, scenario, states);
            if (Contest.Succeeds(random, slip, scenario.Character(character).Ratings.Stealth, perception, hidden))
            {
                return CharacterState.Active;
            }
        }

        int prowess = Prowess(character, scenario);
        int enemyProwess = BestProwess(enemy, states, scenario);
        double bonus = Bonus(own, enemy, states, scenario);

        var escape = new DrawKey(EscapeStream, EntityKey.Of(character), (ulong)tick, EntityKey.Of(enemy.Id));
        if (Contest.Succeeds(random, escape, prowess, enemyProwess, bonus))
        {
            return CharacterState.Active;
        }

        var capture = new DrawKey(CaptureStream, EntityKey.Of(character), (ulong)tick, EntityKey.Of(enemy.Id));
        return Contest.Succeeds(random, capture, enemyProwess, prowess, -bonus) ? CharacterState.Subdued : CharacterState.Killed;
    }

    private static int Prowess(string character, Scenario scenario) => scenario.Character(character).Ratings.Prowess;

    private static int BestProwess(Company company, CharacterStates states, Scenario scenario) =>
        company.Members.Where(states.Acts).Max(m => Prowess(m, scenario));

    /// <summary>The leadership bonus of <paramref name="own"/> against <paramref name="enemy"/>.</summary>
    private static double Bonus(Company own, Company enemy, CharacterStates states, Scenario scenario) =>
        LeadershipBonus * (BestLeadership(own, states, scenario) - BestLeadership(enemy, states, scenario));

    private static int BestLeadership(Company company, CharacterStates states, Scenario scenario) =>
        company.Members.Where(states.Acts).Max(m => scenario.Character(m).Ratings.Leadership);

    private static bool AreEnemies(Company a, Company b, CharacterStates states) =>
        a.Members.Where(states.Acts).Any(x => b.Members.Where(states.Acts).Any(y => states.SideOf(x).Opposes(states.SideOf(y))));

    private static bool SamePair((string A, string B) one, (string A, string B) other) =>
        (string.Equals(one.A, other.A, StringComparison.Ordinal) && string.Equals(one.B, other.B, StringComparison.Ordinal))
        || (string.Equals(one.A, other.B, StringComparison.Ordinal) && string.Equals(one.B, other.A, StringComparison.Ordinal));

    private static Company? Find(List<Company> companies, string id) => companies.Find(c => string.Equals(c.Id, id, StringComparison.Ordinal));
}
