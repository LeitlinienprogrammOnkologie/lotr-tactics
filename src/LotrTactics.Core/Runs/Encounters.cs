using LotrTactics.Core.Characters;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Two companies on hostile sides met, and at least one spotted the other and fell upon it. <paramref name="Searcher"/>
/// is the one that fell upon the other, the one that made the first of those sightings if both did, and
/// <paramref name="Spotted"/> is the company it fell upon, both as they stood before the encounter.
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
/// Encounters (design §9): when a company spots a company of a hostile side that it wants to fall upon, such as one it
/// hunts (<see cref="CompanyDecisions.FallsUpon"/>), it falls upon it. A company that spots an enemy it wants nothing of,
/// such as its hunters, only learns where they are, and so does one that sees an enemy from afar: they must meet, at
/// the same place or on the same route, to fall upon each other. Two companies are enemies when an active character of one is on a
/// side hostile to an active character's of the other; companies of allied sides never fall upon each other. Here, as everywhere characters act, "active" means those who act
/// (<see cref="StateRules.Acts"/>), so a corrupted character acts for the side they switched to.
/// </summary>
/// <remarks>
/// <para>
/// Each active character of a company the enemy spotted makes a prowess contest against the best prowess among the
/// enemy's active characters. The bonus is the difference between the best leadership in their company and in the
/// enemy's, times <see cref="LeadershipBonus"/>. Winning, they escape and stay as they were. Losing, the enemy's best
/// prowess is set against theirs in a second contest, with the bonus the other way: if the enemy wins it, they are
/// overpowered and taken, subdued and held by the enemy company; if not, they hold out until they are killed. So an
/// outmatched character is mostly taken alive, and an even contest is the deadliest. If both companies spotted each
/// other and each wants to fall upon the other, the characters of both are at risk. Every outcome is settled against the
/// companies as they stood before the encounter, then applied. Once all are applied, the winners take what those they
/// overcame carried (<see cref="ItemHolders.TakeFrom"/>). Whether a company wants to fall upon another goes by its
/// faction's beliefs once the day's sightings are learned (ADR-0002).
/// </para>
/// <para>
/// Before any of that, a character at risk who holds an item they can wear decides whether to put it on
/// (<see cref="Wearing"/>). Wearing it, they first try to slip away: their stealth with the item's bonus against the
/// best perception among the enemy's active characters. Slipping away, they escape; failing, they make the contests above.
/// </para>
/// <para>
/// A character takes part in at most one encounter a day: once the characters of two companies who act have met in
/// one, any other encounter that would involve one of them that day does not happen, so a company that spotted more
/// than one enemy falls upon the first of them in the order of the sightings. A character who made a risk contest at a
/// battle or in an overrun that day (<see cref="BattleRisk"/>) counts as having met in one already. The contests draw from the streams
/// "encounter", "encounter capture" and "encounter slip" at (the character's id, the tick, the enemy company's id), so
/// no draw depends on the order of companies in a scenario.
/// </para>
/// </remarks>
internal static class Encounters
{
    /// <summary>How many points of prowess each point of leadership difference is worth. A tuning value (design §16).</summary>
    public const double LeadershipBonus = 0.5;

    private static readonly RandomStream EscapeStream = RandomStream.Named("encounter");
    private static readonly RandomStream CaptureStream = RandomStream.Named("encounter capture");
    private static readonly RandomStream SlipStream = RandomStream.Named("encounter slip");

    /// <summary>
    /// Settles the encounters that <paramref name="detections"/>, the day's, bring about. They change the
    /// companies, where they stand at the end of the tick, and who holds each item, as the winners take what those they
    /// overcame carried; holders weigh the cost of wearing an item against their wills.
    /// </summary>
    /// <param name="inBattle">
    /// The characters who made a risk contest at a battle or in an overrun today (<see cref="BattleRisk"/>), who, as if
    /// they had met in an encounter already, take part in none.
    /// </param>
    public static List<Encounter> OneTick(List<CompanyDetected> detections, TickContext context, IReadOnlySet<string> inBattle)
    {
        var (states, companies) = (context.States, context.Companies);
        DecisionContext? decisions = null;
        var encounters = new List<Encounter>();
        HashSet<string>? engaged = null;
        for (int i = 0; i < detections.Count; i++)
        {
            // Each pair of companies once, in the order of its first detection.
            var detection = detections[i];
            int other = IndexOfMutual(detections, detection);
            if (other >= 0 && other < i)
            {
                continue;
            }

            // Most enemies are only seen from afar. Those at the same place, or on the same route, meet.
            if (companies.WithId(detection.Searcher, detection.SearcherAt) is not { } a
                || companies.WithId(detection.Spotted, detection.SpottedAt) is not { } b
                || !Spots.AreSame(a.Position, b.Position) || !AreEnemies(a, b, states)
                || AnyIn(a, inBattle, engaged) || AnyIn(b, inBattle, engaged))
            {
                continue;
            }

            // What anyone believes and which goals they have stay as they are while encounters are settled.
            decisions ??= context.DecisionsToFallUpon;
            bool aFallsUponB = CompanyDecisions.FallsUpon(a, b, decisions);
            bool bFallsUponA = other >= 0 && CompanyDecisions.FallsUpon(b, a, decisions);
            if (!aFallsUponB && !bFallsUponA)
            {
                continue;
            }

            engaged ??= new HashSet<string>(StringComparer.Ordinal);
            engaged.UnionWith(a.Members.Concat(b.Members).Where(states.Acts));
            encounters.Add(Settle(a, b, aFallsUponB, bFallsUponA, context));
        }

        return encounters;
    }

    /// <summary>Settles the encounter of <paramref name="a"/> and <paramref name="b"/>, one of which, or each, falls upon the other.</summary>
    private static Encounter Settle(Company a, Company b, bool aFallsUponB, bool bFallsUponA, TickContext context)
    {
        var (scenario, states, items, companies) = (context.Scenario, context.States, context.Items, context.Companies);
        var (searcher, spotted) = aFallsUponB ? (a, b) : (b, a);
        var atRisk = new List<(string Character, Company Own, Company Enemy)>();
        if (aFallsUponB)
        {
            atRisk.AddRange(b.Members.Where(states.Acts).Select(c => (c, b, a)));
        }

        if (bFallsUponA)
        {
            atRisk.AddRange(a.Members.Where(states.Acts).Select(c => (c, a, b)));
        }

        var knownTo = scenario.InFactionOrder(
            [.. states.FactionsOf(searcher), .. states.FactionsOf(spotted)]);
        var putOns = new List<PutOn>();
        var outcomes = new List<(string Character, CharacterState Outcome, string By)>();
        foreach (var (character, own, enemy) in atRisk)
        {
            double escape = scenario.ContestCurve.Chance(Prowess(character, scenario), BestProwess(enemy, context), Bonus(own, enemy, context));
            string? item = Wearing.ToEscape(character, enemy, escape, context);
            var worn = item is null ? null : Wearing.EffectOf(scenario.Item(item));
            if (item is not null && items.Wear(item, context.Tick) is { } use)
            {
                putOns.Add(new PutOn(use, own, scenario.InFactionOrder([.. states.FactionsOf(own), worn!.SignalTo])));
            }

            outcomes.Add((character, Outcome(character, own, enemy, worn, context), enemy.Id));
        }

        var changes = new List<StateChange>();
        foreach (var (character, outcome, by) in outcomes)
        {
            if (outcome != CharacterState.Active && states.Change(character, outcome, context.Tick, companies, by) is { } change)
            {
                changes.Add(change);
            }
        }

        var transfers = changes
            .SelectMany(change => items.TakeFrom(change, atRisk.First(r => r.Character == change.Character).Own.Members, companies, states, context.Tick))
            .ToList();
        return new Encounter(searcher, spotted, changes, knownTo, transfers) { PutOns = putOns };
    }

    /// <summary>
    /// What becomes of <paramref name="character"/> of <paramref name="own"/>, fallen upon by <paramref name="enemy"/>,
    /// wearing the item whose effect is <paramref name="worn"/>, if any.
    /// </summary>
    private static CharacterState Outcome(string character, Company own, Company enemy, Worn? worn, TickContext context)
    {
        var (scenario, random) = (context.Scenario, context.Random);
        if (worn is not null)
        {
            var slip = new DrawKey(SlipStream, random.KeyOf(character), (ulong)context.Tick, random.KeyOf(enemy.Id));
            var (perception, hidden) = Wearing.SharpestEyes(enemy, worn, context);
            if (scenario.ContestCurve.Succeeds(random, slip, scenario.Character(character).Ratings.Stealth, perception, hidden))
            {
                return CharacterState.Active;
            }
        }

        int prowess = Prowess(character, scenario);
        int enemyProwess = BestProwess(enemy, context);
        double bonus = Bonus(own, enemy, context);

        var escape = new DrawKey(EscapeStream, random.KeyOf(character), (ulong)context.Tick, random.KeyOf(enemy.Id));
        if (scenario.ContestCurve.Succeeds(random, escape, prowess, enemyProwess, bonus))
        {
            return CharacterState.Active;
        }

        var capture = new DrawKey(CaptureStream, random.KeyOf(character), (ulong)context.Tick, random.KeyOf(enemy.Id));
        return scenario.ContestCurve.Succeeds(random, capture, enemyProwess, prowess, -bonus) ? CharacterState.Subdued : CharacterState.Killed;
    }

    private static int Prowess(string character, Scenario scenario) => scenario.Character(character).Ratings.Prowess;

    private static int BestProwess(Company company, TickContext context) =>
        context.States.ActingIn(company).Ratings.Prowess;

    /// <summary>The leadership bonus of <paramref name="own"/> against <paramref name="enemy"/>.</summary>
    private static double Bonus(Company own, Company enemy, TickContext context) =>
        LeadershipBonus * (BestLeadership(own, context) - BestLeadership(enemy, context));

    private static int BestLeadership(Company company, TickContext context) =>
        context.States.ActingIn(company).Ratings.Leadership;

    private static bool AreEnemies(Company a, Company b, CharacterStates states) =>
        states.AreAnyHostile(states.ActingIn(a).Sides, states.ActingIn(b).Sides);

    /// <summary>Where the detection of <paramref name="detection"/>'s searcher by the company it spotted is, or -1 if it wasn't spotted itself.</summary>
    private static int IndexOfMutual(List<CompanyDetected> detections, in CompanyDetected detection)
    {
        for (int i = 0; i < detections.Count; i++)
        {
            if (detections[i].IsMutualWith(detection))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Whether a member of <paramref name="company"/> is in one of the two sets.</summary>
    private static bool AnyIn(Company company, IReadOnlySet<string> inBattle, HashSet<string>? engaged)
    {
        for (int i = 0; i < company.Members.Count; i++)
        {
            if (inBattle.Contains(company.Members[i]) || engaged?.Contains(company.Members[i]) == true)
            {
                return true;
            }
        }

        return false;
    }
}
