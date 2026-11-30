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

    /// <summary>The escapes of the tick, which change the companies where they stand at its end.</summary>
    public static List<Escape> OneTick(TickContext context)
    {
        var (scenario, states, companies, tick) = (context.Scenario, context.States, context.Companies, context.Tick);
        var escapes = new List<Escape>();
        foreach (var character in scenario.Characters)
        {
            if (states.Of(character.Id) != CharacterState.Subdued || states.Since(character.Id) >= tick
                || companies.CompanyOf(character.Id) is not { } holding)
            {
                continue;
            }

            var key = new DrawKey(Stream, EntityKey.Of(character.Id), (ulong)tick, EntityKey.Of(holding.Id));
            if (holding.Members.Any(states.Acts)
                && !scenario.ContestCurve.Succeeds(context.Random, key, character.Ratings.Stealth, ActingMembers.Best(holding, scenario, states.Acts, r => r.Perception)))
            {
                continue;
            }

            escapes.Add(new Escape(states.Change(character.Id, states.Freed(character.Id), tick, companies, holding.Id)!, holding));
        }

        return escapes;
    }
}
