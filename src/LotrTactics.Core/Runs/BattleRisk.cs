using LotrTactics.Core.Armies;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// What a day at a battle, or an overrun, came to for <paramref name="Character"/> at <paramref name="Place"/>, who didn't
/// come through it: <paramref name="Outcome"/> is subdued or killed.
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
    /// Settles the day's risk contests, without applying them: what becomes of every character who doesn't come through one, at
    /// a battle or in an overrun, place by place in map order.
    /// </summary>
    /// <param name="companiesAndArmies">What the members of each company who act are together.</param>
    /// <param name="atRisk">Takes every character who makes a contest, whatever comes of it. Those whose company slips away make none.</param>
    public static List<Peril> OneTick(TickContext context, CompaniesAndArmies companiesAndArmies, HashSet<string> atRisk)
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
                var acting = companiesAndArmies.At(i).Acting!;
                if (context.Dispositions.AreAnyHostile(armies.SidesAt(place), acting.Sides))
                {
                    string id = context.Scenario.Map.Places[place].Id;
                    Settle(companies[i], acting, id, present ??= [.. armies.At(id)], context, perils, atRisk);
                }
            }
        }

        return perils;
    }

    /// <summary>
    /// Settles the risk contests of <paramref name="company"/>, some of whose members are on sides hostile to some of
    /// <paramref name="present"/>, the armies at <paramref name="place"/>.
    /// </summary>
    /// <param name="acting">What the members of the company who act are together.</param>
    private static void Settle(
        Company company, ActingCompany acting, string place, List<Army> present, TickContext context, List<Peril> perils, HashSet<string> atRisk)
    {
        var (scenario, sides) = (context.Scenario, context.Dispositions);
        var standing = context.Armies.SidesAt(place);
        for (int s = 0; s < sides.Declared.Count; s++)
        {
            var side = sides.Declared[s];
            if (!acting.Sides.Contains(side))
            {
                continue;
            }

            List<Side> hostile = [];
            for (int i = 0; i < standing.Count; i++)
            {
                if (sides.AreHostile(standing[i], side))
                {
                    hostile.Add(standing[i]);
                }
            }

            if (hostile.Count == 0)
            {
                continue;
            }

            // The enemies are the armies of those sides, and the friends those who stand against them with the company.
            double enemies = 0;
            double friends = 0;
            bool isOverrun = true;
            foreach (var army in present)
            {
                var its = sides.SideOf(army);
                if (hostile.Contains(its))
                {
                    enemies += Battles.EffectiveStrength(army);
                }
                else if (IsFriend(its, side, hostile, sides))
                {
                    friends += Battles.EffectiveStrength(army);
                    isOverrun = false;
                }
            }

            var slip = new DrawKey(SlipStream, context.Random.KeyOf(company.Id), (ulong)context.Tick, context.Random.KeyOf(place));
            if (isOverrun && scenario.ContestCurve.Succeeds(context.Random, slip, acting.Ratings.Stealth, Ratings.Unrated))
            {
                continue;
            }

            double danger = scenario.Battles.BattleDanger * 2 * EnemyShare(enemies, friends)
                / (isOverrun ? 1 : Battles.ProtectionOf(place, side, context.Owners, scenario));
            for (int m = 0; m < company.Members.Count; m++)
            {
                string character = company.Members[m];
                if (context.States.Acts(character) && context.States.SideOf(character) == side)
                {
                    atRisk.Add(character);
                    var outcome = Outcome(character, place, danger, context);
                    if (outcome != CharacterState.Active)
                    {
                        perils.Add(PerilOf(character, outcome, place, company, present, hostile, context));
                    }
                }
            }
        }
    }

    /// <summary>
    /// What <paramref name="character"/> of <paramref name="company"/>, who didn't come through facing the armies of
    /// <paramref name="hostile"/> among those <paramref name="present"/>, came to.
    /// </summary>
    private static Peril PerilOf(
        string character, CharacterState outcome, string place, Company company, List<Army> present, List<Side> hostile, TickContext context)
    {
        var enemies = present.FindAll(a => hostile.Contains(context.Dispositions.SideOf(a)));
        bool IsLed(Army army) => ArmyLeaders.IsLed(army, context.Armies, context.Companies, context.States);
        var led = enemies.Find(IsLed);
        string captor = led is null ? enemies[0].Id : context.Companies.CompanyOf(led.Leader!)!.Id;
        return new Peril(place, character, outcome, outcome == CharacterState.Subdued ? led ?? enemies[0] : enemies[0], captor, company.Members);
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
    /// Whether an army of the side <paramref name="army"/>, which isn't hostile to <paramref name="side"/>, stands with
    /// characters of that side against the armies there of <paramref name="hostile"/>, the sides hostile to theirs: it is
    /// hostile to one of them too, as their own side is. An army at peace with them all, and a neutral one, stands with no one.
    /// </summary>
    private static bool IsFriend(Side army, Side side, List<Side> hostile, FactionDispositions sides) =>
        army == side || sides.AreAnyHostile([army], hostile);

    /// <summary>The enemy's share of the effective strength at a place, against their friends': a half if neither has any.</summary>
    private static double EnemyShare(double enemy, double friends) => enemy + friends > 0 ? enemy / (enemy + friends) : 0.5;
}
