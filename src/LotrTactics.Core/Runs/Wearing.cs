using LotrTactics.Core.Characters;
using LotrTactics.Core.Contests;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Knowledge;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// A holder put on an item they can wear in an encounter: <paramref name="Worn"/>.
/// </summary>
/// <param name="Company">The holder's company as it stood when they put the item on: the signal tells where it is.</param>
/// <param name="KnownTo">
/// The factions of the active characters in <paramref name="Company"/>, who see it happen, and the faction the signal
/// goes to, in the scenario's faction order.
/// </param>
internal sealed record PutOn(ItemWorn Worn, Company Company, IReadOnlyList<string> KnownTo);

/// <summary>
/// When a holder puts on an item they can wear (design §5): their utility AI (ADR-0002) weighs what wearing it is worth
/// against what it costs. So far the only use is getting away from an encounter: fallen upon, a holder puts on the
/// item that is worth most to them, if any is worth more than it costs.
/// </summary>
/// <remarks>
/// <para>
/// What it is worth is the chance of escaping it adds: worn, the holder first tries to slip away, their stealth against
/// the enemy's sharpest eyes (<see cref="SharpestEyes"/>), and only if that fails do they fight their way out as they
/// would have anyway. So the gain is the chance of slipping away times the chance of not fighting free, large in a
/// losing encounter and small in a winning one, or before the eyes of the faction the signal goes to, which see the
/// wearer better.
/// </para>
/// <para>
/// What it costs is the signal and the extra drain. The signal costs <see cref="SignalCost"/> when it tells an enemy
/// faction something it doesn't know: the faction is on the side opposing the holder's, and has no one in the company
/// falling upon them, which has just seen where they are. The extra drain costs the share it would spend of the will the
/// holder has left before the item claims them, so a holder near breaking will not put it on.
/// </para>
/// <para>An item the holder wears already that day is worth its gain, at no further cost.</para>
/// </remarks>
internal static class Wearing
{
    /// <summary>
    /// How much chance of escaping a holder gives up rather than tell an enemy faction where they are. A tuning value
    /// (design §16).
    /// </summary>
    public const double SignalCost = 0.5;

    /// <summary>The worn effect of <paramref name="item"/>, or null if it cannot be worn.</summary>
    public static Worn? EffectOf(Item item) => item.Effects.OfType<Worn>().FirstOrDefault();

    /// <summary>
    /// The item <paramref name="character"/>, fallen upon by <paramref name="enemy"/>, puts on to get away, or null if
    /// none is worth it. Of several worth it, the one worth most; of equals, the first in the scenario's order.
    /// </summary>
    /// <param name="escapeChance">Their chance of fighting free as they are.</param>
    public static string? ToEscape(
        string character,
        Company enemy,
        double escapeChance,
        Scenario scenario,
        CharacterStates states,
        CharacterPools pools,
        ItemHolders items,
        int tick)
    {
        string? best = null;
        double bestWorth = 0;
        foreach (string item in items.HeldBy(character))
        {
            if (EffectOf(scenario.Item(item)) is not { } worn)
            {
                continue;
            }

            double gain = SlipChance(character, enemy, worn, scenario, states) * (1 - escapeChance);
            double worth = items.IsWorn(item, tick)
                ? gain
                : gain - SignalCostOf(character, enemy, worn, scenario, states) - WillCostOf(character, scenario.Item(item), worn, pools);
            if (worth > bestWorth)
            {
                (best, bestWorth) = (item, worth);
            }
        }

        return best;
    }

    /// <summary>The chance that <paramref name="character"/>, wearing <paramref name="worn"/>'s item, slips away from <paramref name="enemy"/>.</summary>
    public static double SlipChance(string character, Company enemy, Worn worn, Scenario scenario, CharacterStates states)
    {
        var (perception, bonus) = SharpestEyes(enemy, worn, scenario, states);
        return Contest.Chance(scenario.Character(character).Ratings.Stealth, perception, bonus);
    }

    /// <summary>
    /// The eyes among <paramref name="enemy"/>'s active characters that see the wearer of <paramref name="worn"/>'s item
    /// best: their perception, and the bonus the wearer's stealth gets against them (<see cref="Worn.BonusAgainst"/>).
    /// Ordinary eyes lose the wearer, but the eyes of the faction the signal goes to see them better.
    /// </summary>
    public static (int Perception, double Bonus) SharpestEyes(Company enemy, Worn worn, Scenario scenario, CharacterStates states) =>
        enemy.Members.Where(states.Acts)
            .Select(m => (Perception: scenario.Character(m).Ratings.Perception, Bonus: worn.BonusAgainst(scenario.FactionOf(m))))
            .MaxBy(eyes => eyes.Perception - eyes.Bonus);

    private static double SignalCostOf(string character, Company enemy, Worn worn, Scenario scenario, CharacterStates states)
    {
        var faction = scenario.Factions.First(f => string.Equals(f.Id, worn.SignalTo, StringComparison.Ordinal));
        bool isEnemy = Dispositions.SideOf(faction.Disposition).Opposes(states.SideOf(character));
        bool knows = Detection.FactionsOf(enemy, scenario, states.Acts).Contains(faction.Id, StringComparer.Ordinal);
        return isEnemy && !knows ? SignalCost : 0;
    }

    private static double WillCostOf(string character, Item item, Worn worn, CharacterPools pools)
    {
        double claimedAt = item.Effects.OfType<Claim>().Select(c => c.WillAtMost).DefaultIfEmpty(Pools.Lowest).Max();
        double left = pools.Of(character).Will - claimedAt;
        return worn.ExtraDrain == 0 ? 0 : left <= 0 ? double.PositiveInfinity : worn.ExtraDrain / left;
    }
}
