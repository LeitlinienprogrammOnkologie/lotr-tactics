using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A dominated character went free of <paramref name="Dominator"/>'s hold: <paramref name="Change"/> took them from
/// subdued back to active, where they stand.
/// </summary>
/// <param name="Dominator">The id of the character who had dominated them.</param>
internal sealed record Freeing(StateChange Change, string Dominator);

/// <summary>An anchor's change-state effect made a dominated character active, freeing them (<see cref="Freeing"/>).</summary>
internal sealed record DominationEnded(Freeing Freeing) : EffectOutcome;

/// <summary>
/// Dominated characters (design §5, spec "Domination"): subdued, each held by a named character, their dominator, at the
/// same place (<see cref="CharacterStates.DominatorOf"/>). Like anyone subdued, a dominated character doesn't act. They
/// make no escape contest (<see cref="Captivity"/>), and they stay where they are: when their company sets out from their
/// place, on its own way or with an army, they stay behind (<see cref="LeaveBehind"/>). They go free, active again where
/// they stand, at the end of a day their dominator is no longer at their place (<see cref="OneTick"/>), or when an
/// anchor's change-state effect makes them active (<see cref="Free"/>).
/// </summary>
internal static class Domination
{
    /// <summary>
    /// Frees, in the scenario's order, every dominated character whose dominator isn't at their place at the end of the
    /// day, for whatever reason: gone on their way or moved off, killed, or taken. The dominator is at the place as an
    /// anchor's presence test sees it (<see cref="Whereabouts.IsAt(string, string, IReadOnlyList{Company}, Func{string, bool})"/>):
    /// their company stands there, and they act. So a dominator who is subdued, has given up or is killed holds no one,
    /// even where they stand.
    /// </summary>
    /// <returns>The freeings of the day, in the scenario's order.</returns>
    public static List<Freeing> OneTick(TickContext context)
    {
        var (states, companies) = (context.States, context.Companies);
        var freeings = new List<Freeing>();
        foreach (var character in context.Scenario.Characters)
        {
            if (states.DominatorOf(character.Id) is not { } dominator
                || (companies.CompanyOf(character.Id)?.Position is AtPlace at && Whereabouts.IsAt(dominator, at.Place, companies, states.Acts)))
            {
                continue;
            }

            freeings.Add(Free(character.Id, context.Tick, companies, states));
        }

        return freeings;
    }

    /// <summary>
    /// Frees the dominated <paramref name="character"/> on <paramref name="tick"/>: active again, where they stand, in the
    /// company they are in (<see cref="CharacterStates.Change"/>).
    /// </summary>
    public static Freeing Free(string character, int tick, List<Company> companies, CharacterStates states)
    {
        string dominator = states.DominatorOf(character)!;
        return new Freeing(states.Change(character, CharacterState.Active, tick, companies)!, dominator);
    }

    /// <summary>
    /// Leaves the dominated members of the company with the id <paramref name="company"/>, which is about to move on from
    /// where it stands, behind there, each as a company of one named after them (<see cref="CompanyChanges.Leave"/>), in
    /// the order the company lists them.
    /// </summary>
    public static void LeaveBehind(List<Company> companies, string company, CharacterStates states, Scenario scenario)
    {
        foreach (string member in companies.WithId(company)!.Members.Where(m => states.DominatorOf(m) is not null).ToList())
        {
            CompanyChanges.Leave(companies, member, scenario.Character(member).Name);
        }
    }
}
