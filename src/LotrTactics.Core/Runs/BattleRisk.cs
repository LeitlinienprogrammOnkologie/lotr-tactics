using LotrTactics.Core.Armies;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// What a day at a battle, or an overrun, came to for <paramref name="Character"/> at <paramref name="Place"/>:
/// <paramref name="Outcome"/> is active if they came through, or subdued or killed.
/// </summary>
/// <param name="Enemy">
/// The enemy's army the chronicle names: the one whose side takes them if they are taken, otherwise the first of the
/// enemy's armies at the place.
/// </param>
/// <param name="Captor">
/// Who holds them if they are taken: the id of the company of the leader of <paramref name="Enemy"/> if it is led, or
/// otherwise the id of <paramref name="Enemy"/> itself, which holds them where it stands.
/// </param>
/// <param name="Companions">The members of the character's company before the day's battles.</param>
internal sealed record Peril(string Place, string Character, CharacterState Outcome, Army Enemy, string Captor, IReadOnlyList<string> Companions);

/// <summary>
/// Characters at risk in battle, and overruns (spec "Battles"; design §9). Each day, every active character at a place
/// where armies of a side hostile to theirs stand, and where an army of their side or an ally's stands too (a side not
/// hostile to theirs that is hostile to one of those armies' sides, so it would fight them), makes a risk contest of
/// their prowess against the battle danger (<see cref="BattleRules.BattleDanger"/>), scaled by the enemy's strength
/// advantage: twice the hostile share of the effective strength there (strength scaled by morale), counting the hostile
/// sides' armies against their own side's and their allies', and no neutral's nor that of a side at peace with them
/// all, so the danger itself in an even battle and twice it against an enemy with nothing to face it. Winning, they
/// come through. Losing, the scaled danger is set against their prowess in a second contest: if it wins, they are taken
/// alive by the enemy, otherwise killed. So, as in an encounter, an outmatched character is mostly taken and an even
/// contest is the deadliest. The walls of a fortified place shelter its garrison's characters as they shelter its
/// armies: for characters of the side that owns the place, in a battle there, the danger is divided by 1 plus
/// <see cref="BattleRules.FortificationsFactor"/> times the place's fortifications. Besiegers, and a company overrun
/// with no friendly army there, get no such shelter.
/// </summary>
/// <remarks>
/// <para>
/// A company at a place where an army of a side hostile to its members' stands, and where no army of their side or an
/// ally's does, is overrun. Before anything else it tries to slip away: its weakest stealth among those who act against the army's
/// perception, which, an army having no ratings, is <see cref="Ratings.Unrated"/>. Slipping away, it is left alone that
/// day. Failing, each of its active characters on that side makes the risk contest above, against twice the danger.
/// </para>
/// <para>
/// One taken is held by the first of the enemy's armies at the place, in the order they stand, whose leader leads it,
/// and travels in that leader's company; with no such army, by the first of the enemy's armies, and stays a captive at
/// the place while it stands there (<see cref="Captivity"/>). Each character is in one company at one place, so they
/// make at most one risk contest a day.
/// </para>
/// <para>
/// Places go in map order, and at each the companies in the order they stand, with their members in theirs. Everything
/// is settled against the armies and companies as they stand before the day's rounds. The risk contests draw from the
/// streams "battle risk" and "battle capture" at (the character's id, the tick, the place's id), and the slip away from
/// "overrun slip" at (the company's id, the tick, the place's id), so no draw depends on the order of armies or
/// companies in a scenario.
/// </para>
/// </remarks>
internal static class BattleRisk
{
    private static readonly RandomStream RiskStream = RandomStream.Named("battle risk");
    private static readonly RandomStream CaptureStream = RandomStream.Named("battle capture");
    private static readonly RandomStream SlipStream = RandomStream.Named("overrun slip");

    /// <summary>
    /// Settles the day's risk contests, without applying them: what becomes of every character at risk at a battle or
    /// in an overrun, place by place in map order. Those whose company slipped away are not among them.
    /// </summary>
    /// <param name="parties">What the members of each company who act are together.</param>
    public static List<Peril> OneTick(TickContext context, Parties parties)
    {
        List<Peril> perils = [];
        var (armies, companies) = (context.Armies, context.Companies);
        foreach (int place in armies.Places)
        {
            context.Work.CheckedPlace();
            List<Army>? present = null;
            for (int i = companies.Spots.First(place); i != Spots.NoOne; i = companies.Spots.After(i))
            {
                context.Work.LookedAtOne();
                if (context.Dispositions.AreAnyHostile(armies.SidesAt(place), parties.At(i).Acting!.Sides))
                {
                    string id = context.Scenario.Map.Places[place].Id;
                    Settle(companies[i], id, present ??= [.. armies.At(id)], context, perils);
                }
            }
        }

        return perils;
    }

    /// <summary>
    /// Settles the risk contests of <paramref name="company"/>, some of whose members are on sides hostile to some of
    /// <paramref name="present"/>, the armies at <paramref name="place"/>.
    /// </summary>
    private static void Settle(Company company, string place, List<Army> present, TickContext context, List<Peril> perils)
    {
        var (scenario, states, companies, random, tick) = (context.Scenario, context.States, context.Companies, context.Random, context.Tick);

        foreach (var side in context.Dispositions.Declared)
        {
            var atRisk = company.Members.Where(m => states.Acts(m) && states.SideOf(m) == side).ToList();
            if (atRisk.Count == 0)
            {
                continue;
            }

            var enemies = present.Where(a => context.Dispositions.AreHostile(context.Dispositions.SideOf(a), side)).ToList();
            if (enemies.Count == 0)
            {
                continue;
            }

            var friends = present.Where(a => IsFriend(context.Dispositions.SideOf(a), side, enemies, context.Dispositions)).ToList();
            var slip = new DrawKey(SlipStream, context.Random.KeyOf(company.Id), (ulong)tick, context.Random.KeyOf(place));
            if (friends.Count == 0
                && scenario.ContestCurve.Succeeds(random, slip, states.ActingIn(company).Ratings.Stealth, Ratings.Unrated))
            {
                continue;
            }

            double danger = scenario.Battles.BattleDanger * 2 * EnemyShare(Battles.EffectiveStrength(enemies), Battles.EffectiveStrength(friends))
                / (friends.Count > 0 ? Battles.ProtectionOf(place, side, context.Owners, scenario) : 1);
            bool IsLed(Army army) => ArmyLeaders.IsLed(army, context.Armies, companies, states);
            var taker = enemies.FirstOrDefault(IsLed) ?? enemies[0];
            string captor = IsLed(taker) ? companies.CompanyOf(taker.Leader!)!.Id : taker.Id;
            foreach (string character in atRisk)
            {
                var outcome = Outcome(character, place, danger, context);
                perils.Add(new Peril(place, character, outcome, outcome == CharacterState.Subdued ? taker : enemies[0], captor, company.Members));
            }
        }
    }

    /// <summary>What becomes of <paramref name="character"/> at <paramref name="place"/>, facing <paramref name="danger"/>.</summary>
    private static CharacterState Outcome(string character, string place, double danger, TickContext context)
    {
        var (scenario, random) = (context.Scenario, context.Random);
        int prowess = scenario.Character(character).Ratings.Prowess;
        var risk = new DrawKey(RiskStream, context.Random.KeyOf(character), (ulong)context.Tick, context.Random.KeyOf(place));
        if (scenario.ContestCurve.Succeeds(random, risk, prowess, 0, -danger))
        {
            return CharacterState.Active;
        }

        var capture = new DrawKey(CaptureStream, context.Random.KeyOf(character), (ulong)context.Tick, context.Random.KeyOf(place));
        return scenario.ContestCurve.Succeeds(random, capture, 0, prowess, danger) ? CharacterState.Subdued : CharacterState.Killed;
    }

    /// <summary>
    /// Whether an army of the side <paramref name="army"/> stands with characters of <paramref name="side"/> against
    /// <paramref name="enemies"/>, the armies there of sides hostile to theirs: it isn't hostile to them, and is hostile to
    /// one of the enemies' sides, as their own side is. An army at peace with them all, and a neutral one, stands with no one.
    /// </summary>
    private static bool IsFriend(Side army, Side side, IReadOnlyList<Army> enemies, FactionDispositions sides) =>
        !sides.AreHostile(army, side) && enemies.Any(e => sides.AreHostile(army, sides.SideOf(e)));

    /// <summary>The enemy's share of the effective strength at a place, against their friends': a half if neither has any.</summary>
    private static double EnemyShare(double enemy, double friends) => enemy + friends > 0 ? enemy / (enemy + friends) : 0.5;
}
