using LotrTactics.Core.Characters;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>A subdued character got away from <paramref name="HeldBy"/>, the company that held them, as it stood before.</summary>
internal sealed record Escape(StateChange Change, Company HeldBy);

/// <summary>
/// Subdued characters held by a company (design §5). Their captors are the company's active characters. At the end of
/// each day after the one they were subdued on, a subdued character makes an escape contest of their stealth against
/// their captors' best perception, and if they win it, they get away: active again, or corrupted again if they were
/// corrupted when taken (<see cref="CharacterStates.Freed"/>), in a company of one where their captors stand. A
/// character whose captors are all gone, subdued or killed themselves, gets away without a contest.
/// </summary>
/// <remarks>
/// Characters try in the scenario's order. Each contest draws from the stream "escape" at (the character's id, the tick,
/// the holding company's id).
/// </remarks>
internal static class Captivity
{
    private static readonly RandomStream Stream = RandomStream.Named("escape");

    /// <param name="companies">The companies where they stand at the end of the tick, which escapes change.</param>
    public static List<Escape> OneTick(List<Company> companies, CharacterStates states, Scenario scenario, KeyedRandom random, int tick)
    {
        var escapes = new List<Escape>();
        foreach (var character in scenario.Characters)
        {
            if (states.Of(character.Id) != CharacterState.Subdued || states.Since(character.Id) >= tick
                || companies.Find(c => c.Members.Contains(character.Id, StringComparer.Ordinal)) is not { } holding)
            {
                continue;
            }

            var captors = holding.Members.Where(states.Acts).ToList();
            var key = new DrawKey(Stream, EntityKey.Of(character.Id), (ulong)tick, EntityKey.Of(holding.Id));
            if (captors.Count > 0
                && !Contest.Succeeds(random, key, character.Ratings.Stealth, captors.Max(c => scenario.Character(c).Ratings.Perception)))
            {
                continue;
            }

            escapes.Add(new Escape(states.Change(character.Id, states.Freed(character.Id), tick, companies, holding.Id)!, holding));
        }

        return escapes;
    }
}
