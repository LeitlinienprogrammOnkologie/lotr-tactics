using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Items;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The pools of every character in a run (design §5), and <see cref="Adjust"/>, the one way any of them changes. Every
/// character starts with the pools the scenario gives them. Whatever drains or restores a pool (an item's drain, an
/// anchor, later a belief) goes through <see cref="Adjust"/>, which keeps each pool from 0 to 100. What a spent pool
/// brings about is settled once a day, after the item effects (<see cref="ItemEffects"/>).
/// </summary>
/// <remarks>
/// Whatever can spend a will names the side it corrupts to (spec "Corruption to a named side"), and the pools remember,
/// for each character, the side named by the last thing that lowered their will (<see cref="WillLastLoweredToward"/>). A
/// will that starts spent counts as lowered by the item its holder holds when the run starts that corrupts most strongly.
/// </remarks>
internal sealed class CharacterPools
{
    private readonly Dictionary<string, Pools> _pools = new(StringComparer.Ordinal);

    private readonly Dictionary<string, Side> _willLoweredToward = new(StringComparer.Ordinal);
    private readonly HashSet<string> _spent = new(StringComparer.Ordinal);

    public CharacterPools(Scenario scenario)
    {
        foreach (var character in scenario.Characters)
        {
            _pools.Add(character.Id, character.Pools);
            NoteSpent(character.Id, character.Pools);
            if (character.Pools.IsSpent(Pool.Will)
                && Item.StrongestCorrupting(scenario.Items.Where(i => string.Equals(i.Holder, character.Id, StringComparison.Ordinal))) is { CorruptsTo: { } side })
            {
                _willLoweredToward.Add(character.Id, side);
            }
        }
    }

    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public Pools Of(string character) =>
        _pools.TryGetValue(character, out var pools) ? pools : throw new KeyNotFoundException($"The scenario has no character '{character}'.");

    /// <summary>
    /// Moves <paramref name="character"/>'s <paramref name="pool"/> by <paramref name="by"/>: up if it is more than 0, down
    /// if less, and never below <see cref="Pools.Lowest"/> or above <see cref="Pools.Highest"/>.
    /// </summary>
    /// <param name="corruptsTo">
    /// For a change that lowers a will, the side named by what lowers it, which is remembered as the side it was last
    /// lowered toward; null for any other change.
    /// </param>
    public void Adjust(string character, Pool pool, double by, Side? corruptsTo = null)
    {
        var after = Of(character).Adjust(pool, by);
        _pools[character] = after;
        NoteSpent(character, after);
        if (corruptsTo is not null && pool == Pool.Will && by < 0)
        {
            _willLoweredToward[character] = corruptsTo;
        }
    }

    /// <summary>The characters with a pool that is spent, in no order anything may follow from.</summary>
    public IReadOnlyCollection<string> Spent => _spent;

    private void NoteSpent(string character, Pools pools)
    {
        if (pools.IsSpent(Pool.Will) || pools.IsSpent(Pool.Hope))
        {
            _spent.Add(character);
        }
        else
        {
            _spent.Remove(character);
        }
    }

    /// <summary>
    /// The side named by the last thing that lowered <paramref name="character"/>'s will (an item's drain, an item worn,
    /// an anchor), or null if nothing that names a side has.
    /// </summary>
    public Side? WillLastLoweredToward(string character) => _willLoweredToward.GetValueOrDefault(character);

    /// <summary>
    /// Moves <paramref name="character"/>'s <paramref name="pool"/> by <paramref name="by"/>, as <see cref="Adjust"/> does,
    /// but never lowers it below <paramref name="floor"/>: one already below it is not lowered further.
    /// </summary>
    public void Nudge(string character, Pool pool, double by, double floor)
    {
        double now = Of(character).Of(pool);
        double to = by < 0 ? Math.Min(now, Math.Max(now + by, floor)) : now + by;
        Adjust(character, pool, to - now);
    }
}
