using LotrTactics.Core.Armies;
using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Runs;

/// <summary>A character bound to <paramref name="Item"/> was killed as it was destroyed, and a companion took up what they carried.</summary>
/// <param name="KnownTo">
/// The factions of the active characters in the company they were in, themselves included, in the scenario's faction
/// order: those who travel with them see it happen.
/// </param>
internal sealed record BoundKilled(string Item, StateChange Change, IReadOnlyList<ItemTransfer> Taken, IReadOnlyList<string> KnownTo) : EffectOutcome;

/// <summary><paramref name="Army"/>, of a faction bound to <paramref name="Item"/>, lost morale as it was destroyed.</summary>
internal sealed record BoundMoraleLost(string Item, Army Army) : EffectOutcome;

/// <summary>
/// What the destruction of an item brings down with it (design §5, spec "Items"): the characters bound to it are killed,
/// and the armies of the factions bound to it lose morale.
/// </summary>
internal static class BoundToItems
{
    /// <summary>Brings down what is bound to <paramref name="item"/>, which has just been destroyed.</summary>
    /// <returns>What came of it: the characters' deaths, then the armies' losses, each in order.</returns>
    public static List<EffectOutcome> Fall(string item, TickContext context)
    {
        var bound = context.Scenario.Item(item).Effects.OfType<Bound>().ToList();
        return [.. Kill(item, bound, context), .. Dishearten(item, bound, context)];
    }

    /// <summary>
    /// Kills the characters bound to <paramref name="item"/> wherever they are, in the scenario's order of characters,
    /// whatever order the item names them in, except those killed already or gone for good. No one is on the other side,
    /// so what each carried is taken up by a companion, as after any death (<see cref="ItemHolders.TakeFrom"/>), though
    /// not by one who dies with them.
    /// </summary>
    private static List<BoundKilled> Kill(string item, List<Bound> bound, TickContext context)
    {
        var (scenario, companies, states, tick) = (context.Scenario, context.Companies, context.States, context.Tick);
        var dying = scenario.Characters.Select(c => c.Id).Where(c => bound.Exists(b => b.Characters.Contains(c, StringComparer.Ordinal))).ToList();
        var killed = new List<BoundKilled>();
        foreach (string character in dying)
        {
            var company = companies.CompanyOf(character);
            List<string> knownTo = company is null ? [] : Detection.FactionsOf(company, scenario, states);
            if (states.Change(character, CharacterState.Killed, tick, companies) is { } change)
            {
                var companions = company!.Members.Except(dying, StringComparer.Ordinal).ToList();
                killed.Add(new BoundKilled(item, change, context.Items.TakeFrom(change, companions, companies, states, tick), knownTo));
            }
        }

        return killed;
    }

    /// <summary>
    /// Takes morale from every army in the run of a faction bound to <paramref name="item"/>, in the order they stand, at a
    /// battle or not (<see cref="Army.Adjust"/>). Nothing happens to one that has none left.
    /// </summary>
    private static List<BoundMoraleLost> Dishearten(string item, List<Bound> bound, TickContext context)
    {
        var armies = context.Armies;
        var lost = new List<BoundMoraleLost>();
        for (int i = 0; i < armies.Count; i++)
        {
            double loss = bound.Where(b => b.Factions.Contains(armies[i].Faction, StringComparer.Ordinal)).Sum(b => b.MoraleLoss);
            if (loss > 0 && armies[i].Morale > Army.LowestMorale)
            {
                armies[i] = armies[i].Adjust(strengthBy: 0, moraleBy: -loss);
                lost.Add(new BoundMoraleLost(item, armies[i]));
            }
        }

        return lost;
    }
}
