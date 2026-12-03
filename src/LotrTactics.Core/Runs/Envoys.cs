using LotrTactics.Core.Decisions;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Randomness;

namespace LotrTactics.Core.Runs;

/// <summary>
/// <paramref name="Envoy"/> won a persuasion contest with the leader of <paramref name="Faction"/> on
/// <paramref name="Tick"/>, moving the faction towards <paramref name="Toward"/>, the envoy's side.
/// </summary>
internal sealed record EnvoyWin(int Tick, string Envoy, string Faction, Side Toward);

/// <summary>
/// Envoys' persuasion contests (design §8). At the end of each day, every envoy who acts (active, or corrupted for the side
/// they switched to) and is on a side, standing at the place where the leader of a faction they strive to sway
/// (<see cref="SwayFactionGoal"/>) stands, makes one persuasion contest for that faction: their persuasion against the
/// best persuasion among the characters there who act and are on a side hostile to theirs, or, with no such rival
/// there, against the faction's resistance (<see cref="Factions.Faction.Resistance"/>). A neutral envoy argues for no
/// side and makes no contest, and an envoy on a route, or at another place, makes none. A faction with no leader, or one
/// whose leader is in no company, can't be argued with.
/// </summary>
/// <remarks>
/// Every contest of the day is settled on the run as it stands when the sway phase begins (<see cref="Run"/>'s
/// <c>SettleSway</c>), before any of the day's sway moves a disposition, so a change of side the phase brings changes whom
/// envoys argue for or against only from the next day. Envoys contest in the scenario's order of characters,
/// and each for the factions they would sway in the order of their goals, each faction once. Each contest draws from the
/// stream "persuasion" at (the envoy's id, the tick, the faction's id).
/// </remarks>
internal static class Envoys
{
    private static readonly RandomStream Stream = RandomStream.Named("persuasion");

    /// <summary>The envoys' won contests of the tick, in the order they were made.</summary>
    public static List<EnvoyWin> OneTick(TickContext context)
    {
        var (scenario, states, companies) = (context.Scenario, context.States, context.Companies);
        var wins = new List<EnvoyWin>();
        for (int i = 0; i < context.Goals.Envoys.Count; i++)
        {
            context.Work.CheckedCharacter();
            var envoy = scenario.Character(context.Goals.Envoys[i]);
            if (!states.Acts(envoy.Id) || companies.CompanyOf(envoy.Id) is not { Position: AtPlace here })
            {
                continue;
            }

            var side = states.SideOf(envoy.Id);
            if (side.IsNeutral)
            {
                continue;
            }

            var goals = context.Goals.Of(envoy.Id);
            for (int j = 0; j < goals.Count; j++)
            {
                if (goals[j] is not SwayFactionGoal { Faction: var faction }
                    || context.Leaders.Of(faction) is not { } leader
                    || companies.CompanyOf(leader) is not { Position: AtPlace there }
                    || !string.Equals(here.Place, there.Place, StringComparison.Ordinal)
                    || IsSwayedAlready(faction, goals, j))
                {
                    continue;
                }

                int opposing = BestRival(here.Place, side, context) ?? scenario.Faction(faction).Resistance;
                var key = new DrawKey(Stream, context.Random.KeyOf(envoy.Id), (ulong)context.Tick, context.Random.KeyOf(faction));
                if (scenario.ContestCurve.Succeeds(context.Random, key, envoy.Ratings.Persuasion, opposing))
                {
                    wins.Add(new EnvoyWin(context.Tick, envoy.Id, faction, side));
                }
            }
        }

        return wins;
    }

    /// <summary>Whether one of the first <paramref name="count"/> of <paramref name="goals"/> is to sway <paramref name="faction"/>.</summary>
    private static bool IsSwayedAlready(string faction, IReadOnlyList<Goal> goals, int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (goals[i] is SwayFactionGoal earlier && string.Equals(earlier.Faction, faction, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The best persuasion among the characters at <paramref name="place"/> who act and are on a side hostile to
    /// <paramref name="side"/>, or null if there are none.
    /// </summary>
    private static int? BestRival(string place, Side side, TickContext context)
    {
        int? best = null;
        foreach (var company in context.Companies.At(place))
        {
            for (int i = 0; i < company.Members.Count; i++)
            {
                string member = company.Members[i];
                if (context.States.Acts(member)
                    && context.Scenario.Character(member).Ratings.Persuasion is var persuasion
                    && !(persuasion <= best)
                    && context.Dispositions.AreHostile(context.States.SideOf(member), side))
                {
                    best = persuasion;
                }
            }
        }

        return best;
    }
}
