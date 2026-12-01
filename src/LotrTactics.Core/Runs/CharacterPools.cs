using LotrTactics.Core.Characters;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The pools of every character in a run (design §5), and <see cref="Adjust"/>, the one way any of them changes. Every
/// character starts with the pools the scenario gives them. Whatever drains or restores a pool (an item's drain, an
/// anchor, later a belief) goes through <see cref="Adjust"/>, which keeps each pool from 0 to 100. What a spent pool
/// brings about is settled once a day, after the item effects (<see cref="ItemEffects"/>).
/// </summary>
internal sealed class CharacterPools
{
    private readonly Dictionary<string, Pools> _pools = new(StringComparer.Ordinal);

    public CharacterPools(Scenario scenario)
    {
        foreach (var character in scenario.Characters)
        {
            _pools.Add(character.Id, character.Pools);
        }
    }

    /// <exception cref="KeyNotFoundException">The scenario has no character with this id.</exception>
    public Pools Of(string character) =>
        _pools.TryGetValue(character, out var pools) ? pools : throw new KeyNotFoundException($"The scenario has no character '{character}'.");

    /// <summary>
    /// Moves <paramref name="character"/>'s <paramref name="pool"/> by <paramref name="by"/>: up if it is more than 0, down
    /// if less, and never below <see cref="Pools.Lowest"/> or above <see cref="Pools.Highest"/>.
    /// </summary>
    public void Adjust(string character, Pool pool, double by) => _pools[character] = Of(character).Adjust(pool, by);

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
