using LotrTactics.Core.Armies;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A subdued character got away from their captors: <paramref name="HeldBy"/> is the name of the company or army that
/// held them, and <paramref name="KnownTo"/> the factions that know of it, in the scenario's faction order.
/// </summary>
internal sealed record Escape(StateChange Change, string HeldBy, IReadOnlyList<string> KnownTo);

/// <summary>
/// Subdued characters held by a company or an army (design §5). A company's captives travel in it, and their captors are
/// those in it who act for a side hostile to the captive's, each side as it is now. At the end of each day after the
/// one they were subdued on, a subdued character makes an escape contest of their stealth against their captors' best
/// perception, and if they win it, they get away: active again, or corrupted again if they were corrupted when taken
/// (<see cref="CharacterStates.Freed"/>), in a company of one where their captors stand. A character who has no captors
/// left gets away without a contest: their captors are all gone, subdued or killed themselves, or no longer of a side
/// hostile to theirs, since a faction, theirs or the captors', changed side (spec "What a change of side does") or the two
/// sides made peace (spec "When it takes effect").
/// </summary>
/// <remarks>
/// <para>
/// A character taken in battle by an army with no leader (<see cref="BattleRisk"/>) is held by the army where they were
/// taken. While the army stands at that place, and is of a side hostile to theirs, they make the escape contest against
/// its perception, which, an army having no ratings, is <see cref="Ratings.Unrated"/>. Once it has marched away, is gone,
/// or is no longer of a side hostile to theirs, they get away without a contest.
/// Such an escape is known to the escaper's faction and the army's; one from a company, to the factions of those in it.
/// </para>
/// <para>
/// A dominated character makes no escape contest, and doesn't walk free for want of captors of a hostile side: they go
/// free as <see cref="Domination"/> says.
/// </para>
/// <para>
/// Characters try in the scenario's order. Each contest draws from the stream "escape" at (the character's id, the tick,
/// the holding company's or army's id).
/// </para>
/// </remarks>
internal static class Captivity
{
    private static readonly RandomStream Stream = RandomStream.Named("escape");

    /// <summary>The escapes of the tick, which change the companies where they stand at its end.</summary>
    public static List<Escape> OneTick(TickContext context)
    {
        var (scenario, states, companies, tick) = (context.Scenario, context.States, context.Companies, context.Tick);
        var escapes = new List<Escape>();
        foreach (var character in scenario.Characters.Where(c => states.DominatorOf(c.Id) is null))
        {
            context.Work.CheckedCharacter();
            if (states.Of(character.Id) != CharacterState.Subdued || states.Since(character.Id) >= tick
                || companies.CompanyOf(character.Id) is not { } holding)
            {
                continue;
            }

            var side = states.SideOf(character.Id);
            if (HoldingArmy(character.Id, holding, context) is { } army)
            {
                var armyKey = new DrawKey(Stream, context.Random.KeyOf(character.Id), (ulong)tick, context.Random.KeyOf(army.Id));
                if (Guards(army, holding, context) && context.Dispositions.AreHostile(context.Dispositions.SideOf(army), side)
                    && !scenario.ContestCurve.Succeeds(context.Random, armyKey, character.Ratings.Stealth, Ratings.Unrated))
                {
                    continue;
                }

                var freed = states.Change(character.Id, states.Freed(character.Id), tick, companies, army.Id)!;
                escapes.Add(new Escape(freed, army.Name, scenario.InFactionOrder([.. FactionOf(character.Id, states), army.Faction])));
                continue;
            }

            bool IsCaptor(string member) => states.Acts(member) && states.AreHostile(states.SideOf(member), side);
            var key = new DrawKey(Stream, context.Random.KeyOf(character.Id), (ulong)tick, context.Random.KeyOf(holding.Id));
            if (holding.Members.Any(IsCaptor)
                && !scenario.ContestCurve.Succeeds(context.Random, key, character.Ratings.Stealth, ActingMembers.Best(holding, scenario, IsCaptor, r => r.Perception)))
            {
                continue;
            }

            var change = states.Change(character.Id, states.Freed(character.Id), tick, companies, holding.Id)!;
            escapes.Add(new Escape(change, holding.Name, states.FactionsOf(holding)));
        }

        return escapes;
    }

    /// <summary>
    /// The army, as the scenario fields it, that holds <paramref name="character"/>, who is in <paramref name="holding"/>,
    /// or null if a company holds them or no one does.
    /// </summary>
    private static Army? HoldingArmy(string character, Company holding, TickContext context) =>
        context.States.HeldBy(character) is { } by && !string.Equals(by, holding.Id, StringComparison.Ordinal)
            ? context.Scenario.FieldedArmyOrNull(by)
            : null;

    /// <summary>Whether <paramref name="army"/> is in the run and stands where <paramref name="holding"/>, its captive's company, does.</summary>
    private static bool Guards(Army army, Company holding, TickContext context) =>
        context.Armies.IndexWithId(army.Id) is var i and >= 0
        && context.Armies[i].Position is AtPlace at
        && holding.Position is AtPlace here
        && string.Equals(at.Place, here.Place, StringComparison.Ordinal);

    private static string[] FactionOf(string character, CharacterStates states) =>
        states.FactionOf(character) is { } faction ? [faction] : [];
}
