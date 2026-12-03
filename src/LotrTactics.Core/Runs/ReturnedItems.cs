using LotrTactics.Core.Beliefs;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Items;

namespace LotrTactics.Core.Runs;

/// <summary>An item came back to its maker for the first time, and the armies of their faction gained by it.</summary>
/// <param name="KnownTo">
/// The maker's faction, and those of the active characters in the company they are in, themselves included, in the
/// scenario's faction order.
/// </param>
internal sealed record ItemReturned(ItemReturn Return, IReadOnlyList<string> KnownTo) : EffectOutcome;

/// <summary>
/// What an item does once it has come back to its maker (design §5, spec "Items"). It has when the maker holds it and it
/// passed to them during the run. One they have held since the start has not come back, and does nothing until they have
/// lost it and hold it again. A killed maker holds nothing here, as their items drain no one.
/// </summary>
internal static class ReturnedItems
{
    /// <summary>
    /// Settles the items that have come back to their makers for the first time, in the scenario's order of items: every
    /// army in the run of the faction the maker is in now gains the strength and morale the item gives. It happens once
    /// in a run for an item, however often it changes hands after that.
    /// </summary>
    public static List<ItemReturned> Settle(TickContext context)
    {
        var (scenario, armies, states) = (context.Scenario, context.Armies, context.States);
        var returned = new List<ItemReturned>();
        foreach (var item in scenario.Items)
        {
            var effects = item.Effects.OfType<ReturnedToMaker>().ToList();
            if (effects.Count == 0 || !IsBack(item, context) || context.Items.Return(item.Id, context.Tick) is not { } comesBack)
            {
                continue;
            }

            string? faction = states.FactionOf(comesBack.Maker);
            for (int i = 0; i < armies.Count; i++)
            {
                if (string.Equals(armies[i].Faction, faction, StringComparison.Ordinal))
                {
                    armies[i] = armies[i].Adjust(effects.Sum(e => e.StrengthBy), effects.Sum(e => e.MoraleBy));
                }
            }

            var company = context.Companies.CompanyOf(comesBack.Maker)!;
            returned.Add(new ItemReturned(
                comesBack, scenario.InFactionOrder([.. states.FactionsOf(company), .. faction is null ? Array.Empty<string>() : [faction]])));
        }

        return returned;
    }

    /// <summary>
    /// Lowers the hope of every character on a side hostile to a maker's by the rate of each item they have back, in the
    /// scenario's order of items: the side each is on and the hostility between sides are read as they stand. It reaches
    /// them wherever and in whatever state they are, unless they are killed or gone for good.
    /// </summary>
    public static void DrainHope(TickContext context)
    {
        var states = context.States;
        foreach (var item in context.Scenario.Items)
        {
            double perDay = item.Effects.OfType<ReturnedToMaker>().Sum(e => e.HopeDrainPerDay);
            if (perDay == 0 || !IsBack(item, context))
            {
                continue;
            }

            var side = states.SideOf(item.Maker!);
            foreach (var character in context.Scenario.Characters)
            {
                context.Work.CheckedCharacter();
                if (states.AreHostile(states.SideOf(character.Id), side) && !states.IsPermanent(character.Id))
                {
                    context.Pools.Adjust(character.Id, Pool.Hope, -perDay);
                }
            }
        }
    }

    private static bool IsBack(Item item, TickContext context) =>
        item.Maker is { } maker && context.Items.HasComeBackTo(item.Id, maker) && context.States.Of(maker) != CharacterState.Killed;
}
