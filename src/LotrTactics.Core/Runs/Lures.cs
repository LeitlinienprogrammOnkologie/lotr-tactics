using LotrTactics.Core.Characters;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Decisions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Maps;
using LotrTactics.Core.Randomness;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>A character tried to take an item from a companion, and took it with <paramref name="Transfer"/> or failed.</summary>
/// <param name="KnownTo">
/// The factions of the active characters in their company, in the scenario's faction order: those who travel with them
/// see it happen.
/// </param>
internal sealed record TakingAttempt(LureAttempt Attempt, ItemTransfer? Transfer, IReadOnlyList<string> KnownTo);

/// <summary>
/// The lure of items (design §5): characters near an item feel a pull to take it, the item's power against their will,
/// and that pull is a goal to acquire the item in their utility AI (design §7). A companion of its holder in whom the
/// lure wins tries to take it. Anyone else it pulls is drawn, in where their company goes, towards where their faction
/// believes the holder is (<see cref="Decisions.CompanyDecisions"/>), never where the holder truly is (ADR-0002).
/// </summary>
/// <remarks>
/// <para>
/// Each character who acts (<see cref="StateRules.Acts"/>), other than the item's holder, feels each of its lures if
/// their company stands within the lure's range of the holder's, counted in travel days along the map's routes from
/// where each company stands, part way along a route or not. Companions always do. The pull is
/// <see cref="Lure.PullOn"/> their will, and a character who feels none, with a full will, gets no goal. An item whose
/// holder is in no company, being killed, lures no one, and nor does a destroyed item. The lure acts on true positions
/// and wills, as a drain does: it is something the item does, not something anyone decides.
/// </para>
/// <para>
/// Once a day, after encounters and escapes and before the daily item effects, each lured companion of the holder
/// decides whether to try to take the item (<see cref="Attempts"/>). Their utility AI has two actions. Taking the item
/// serves their goals to acquire it, as far as they can expect to win the taking: the weight of those goals times the
/// chance of the contest. Keeping faith serves all their own goals as they stand (<see cref="CharacterGoals"/>: the
/// scenario's, unless an anchor has rewritten them), which taking the item from a companion would set them against. The
/// lure wins when taking scores higher; a tie keeps faith. So a character
/// with no goals of their own tries as soon as they feel a pull, and one with goals only when the pull, discounted by the
/// chance, outweighs them all.
/// </para>
/// <para>
/// The taking is a contest of their prowess against the holder's, drawn from the stream "lure" at (the character's id,
/// the tick, the item's id). Winning it, they take the item by force (<see cref="ItemHolders.Take"/>), so a claim does
/// not stop them. Losing it, the holder keeps the item. Either way they stay in the company.
/// </para>
/// </remarks>
internal static class Lures
{
    private static readonly RandomStream Stream = RandomStream.Named("lure");

    /// <summary>
    /// Settles the day's attempts to take items from companions. Items go in the scenario's order, and the characters
    /// who feel each one's lure in the scenario's order of characters, each deciding and trying in turn against whoever
    /// holds the item by then.
    /// </summary>
    /// <returns>The attempts, in the order they were made. Who holds each item changes as characters take them.</returns>
    public static List<TakingAttempt> Attempts(TickContext context)
    {
        var (scenario, companies, items, tick) = (context.Scenario, context.Companies, context.Items, context.Tick);
        var attempts = new List<TakingAttempt>();
        foreach (var item in scenario.Items)
        {
            foreach (var (character, pull) in PullsOnCompanions(item, context))
            {
                string holder = items.HolderOf(item.Id);
                int prowess = scenario.Character(character).Ratings.Prowess;
                int holdersProwess = scenario.Character(holder).Ratings.Prowess;
                double taking = pull * scenario.ContestCurve.Chance(prowess, holdersProwess);
                double keepingFaith = context.Goals.Of(character).Sum(g => g.Weight);
                if (!(taking > keepingFaith))
                {
                    continue;
                }

                var key = new DrawKey(Stream, context.Random.KeyOf(character), (ulong)tick, context.Random.KeyOf(item.Id));
                var transfer = scenario.ContestCurve.Succeeds(context.Random, key, prowess, holdersProwess) ? items.Take(item.Id, character, tick) : null;
                attempts.Add(new TakingAttempt(
                    new LureAttempt(tick, item.Id, character, holder, Took: transfer is not null),
                    transfer,
                    context.States.FactionsOf(companies.CompanyOf(character)!)));
            }
        }

        return attempts;
    }

    /// <summary>
    /// The goals the lures of the items give characters as things stand now, for each character who feels a pull: in the
    /// scenario's order of items, then of each item's lures.
    /// </summary>
    public static Dictionary<string, List<Goal>> Pulls(TickContext context)
    {
        var pulls = new Dictionary<string, List<Goal>>(StringComparer.Ordinal);
        foreach (var item in context.Scenario.Items)
        {
            if (CompanyLuringWith(item, context) is not { } held)
            {
                continue;
            }

            string holder = context.Items.HolderOf(item.Id);
            foreach (var lure in item.Effects.OfType<Lure>())
            {
                foreach (string character in context.Companies.Within(lure.Range, held.Position).SelectMany(c => c.Members))
                {
                    if (!string.Equals(character, holder, StringComparison.Ordinal) && PullOn(character, lure, context) is var pull and > 0)
                    {
                        if (!pulls.TryGetValue(character, out var goals))
                        {
                            pulls.Add(character, goals = []);
                        }

                        goals.Add(new AcquireItemGoal(item.Id, pull));
                    }
                }
            }
        }

        return pulls;
    }

    /// <summary>The goals that <see cref="Pulls"/> gives <paramref name="character"/>, or null if it gives them none.</summary>
    public static List<Goal>? PullsOn(string character, TickContext context)
    {
        List<Goal>? pulls = null;
        foreach (var item in context.Scenario.Items)
        {
            if (CompanyLuringWith(item, context) is not { } held
                || string.Equals(character, context.Items.HolderOf(item.Id), StringComparison.Ordinal)
                || context.Companies.CompanyOf(character) is not { } company)
            {
                continue;
            }

            foreach (var lure in item.Effects.OfType<Lure>())
            {
                if (context.Scenario.Map.TravelDaysBetween(company.Position, held.Position) <= lure.Range && PullOn(character, lure, context) is var pull and > 0)
                {
                    (pulls ??= []).Add(new AcquireItemGoal(item.Id, pull));
                }
            }
        }

        return pulls;
    }

    /// <summary>The holder's companions who feel a pull of <paramref name="item"/>'s lures, in the scenario's order of characters, each with all they feel.</summary>
    private static List<(string Character, double Pull)> PullsOnCompanions(Item item, TickContext context)
    {
        var pulls = new List<(string Character, double Pull)>();
        if (CompanyLuringWith(item, context) is not { Members.Count: > 1 } held)
        {
            return pulls;
        }

        string holder = context.Items.HolderOf(item.Id);
        var lures = item.Effects.OfType<Lure>().ToList();
        foreach (string companion in held.Members)
        {
            if (!string.Equals(companion, holder, StringComparison.Ordinal) && lures.Sum(lure => PullOn(companion, lure, context)) is var pull and > 0)
            {
                pulls.Add((companion, pull));
            }
        }

        pulls.Sort((a, b) => context.Scenario.IndexOfCharacter(a.Character).CompareTo(context.Scenario.IndexOfCharacter(b.Character)));
        return pulls;
    }

    /// <summary>
    /// The company <paramref name="item"/>'s holder is in, around whom it lures, or null if it lures no one: it is destroyed, or
    /// its holder is killed and in no company.
    /// </summary>
    private static Company? CompanyLuringWith(Item item, TickContext context) =>
        context.Items.IsDestroyed(item.Id) ? null : context.Companies.CompanyOf(context.Items.HolderOf(item.Id));

    /// <summary>The pull of <paramref name="lure"/> on <paramref name="character"/>, who is within its range: none on one who doesn't act.</summary>
    private static double PullOn(string character, Lure lure, TickContext context)
    {
        double pull = lure.PullOn(context.Pools.Of(character).Will);
        if (pull <= 0 || !context.States.Acts(character))
        {
            return 0;
        }

        context.Work.WeighedLure();
        return pull;
    }
}
