using LotrTactics.Core.Armies;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Scenarios;

namespace LotrTactics.Core.Runs;

/// <summary>
/// Each faction's disposition and side in a run (design §5): at first, the scenario's, each faction on the side its
/// disposition gives (<see cref="Dispositions.SideOf"/>). This is the one place a faction's disposition moves
/// (<see cref="Shift"/>), and the one place its side is read from: everything in a run that depends on a faction's side,
/// its members', its armies' or its places', reads it here as it is now, so a change of side takes effect everywhere at
/// once (spec "What a change of side does"). A fixed faction's never moves.
/// </summary>
internal sealed class FactionDispositions
{
    private readonly Dictionary<string, Standing> _factions = new(StringComparer.Ordinal);
    private readonly List<SideChange> _changes = [];

    public FactionDispositions(Scenario scenario)
    {
        foreach (var faction in scenario.Factions)
        {
            _factions[faction.Id] = new Standing(faction.Disposition, faction.StartingSide, faction.Fixed);
        }
    }

    /// <summary>Every change of a faction's side so far, in the order they happened.</summary>
    public IReadOnlyList<SideChange> Changes => _changes;

    /// <summary>The disposition <paramref name="faction"/> has now, from -100 (evil) to +100 (good).</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public int DispositionOf(string faction) => Of(faction).Disposition;

    /// <summary>The side <paramref name="faction"/> is on now.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public Side SideOf(string faction) => Of(faction).Side;

    /// <summary>The side <paramref name="army"/> fights for now: its faction's.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with the army's faction's id.</exception>
    public Side SideOf(Army army) => SideOf(army.Faction);

    /// <summary>Whether <paramref name="faction"/>'s disposition is fixed, so that nothing moves it.</summary>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public bool IsFixed(string faction) => Of(faction).Fixed;

    /// <summary>
    /// Moves <paramref name="faction"/>'s disposition by <paramref name="by"/>, up for more than 0 and down for less,
    /// staying from -100 to +100, and its side follows (<see cref="Dispositions.SideAfter"/>). A fixed faction's
    /// disposition stays as it is.
    /// </summary>
    /// <returns>The change of side this brought on <paramref name="tick"/>, or null if the faction stays on its side.</returns>
    /// <exception cref="KeyNotFoundException">The scenario has no faction with this id.</exception>
    public SideChange? Shift(string faction, int by, int tick)
    {
        var standing = Of(faction);
        if (standing.Fixed)
        {
            return null;
        }

        int disposition = Math.Clamp(standing.Disposition + by, Dispositions.Lowest, Dispositions.Highest);
        var side = Dispositions.SideAfter(standing.Side, disposition);
        _factions[faction] = standing with { Disposition = disposition, Side = side };
        if (side == standing.Side)
        {
            return null;
        }

        var change = new SideChange(tick, faction, standing.Side, side);
        _changes.Add(change);
        return change;
    }

    private Standing Of(string faction) =>
        _factions.TryGetValue(faction, out var standing)
            ? standing
            : throw new KeyNotFoundException($"The scenario has no faction '{faction}'.");

    private sealed record Standing(int Disposition, Side Side, bool Fixed);
}
