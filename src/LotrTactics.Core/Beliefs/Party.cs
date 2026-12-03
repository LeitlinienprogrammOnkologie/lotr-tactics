using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;
using LotrTactics.Core.Runs;

namespace LotrTactics.Core.Beliefs;

/// <summary>
/// A company or an army, as detection sees it: the factions it searches for, or whose enemies it hides from, the side each of
/// them is on, and how well it searches and hides. An army has no ratings of its own (<see cref="ArmyDetection"/>). One of
/// <see cref="Company"/> and <see cref="Army"/> is null.
/// </summary>
internal sealed class Party
{
    private readonly ActingCompany? _acting;
    private readonly FactionDispositions _sides;
    private Side[]? _sidesNow;

    public Party(Company company, TickContext context)
    {
        Id = company.Id;
        Company = company;
        _acting = context.States.ActingIn(company);
        _sides = context.Dispositions;
        Factions = _acting.Factions;
    }

    public Party(Army army, TickContext context)
    {
        Id = army.Id;
        Army = army;
        _sides = context.Dispositions;
        Factions = [army.Faction];
    }

    public string Id { get; }

    public Company? Company { get; }

    public Army? Army { get; }

    public IReadOnlyList<string> Factions { get; }

    /// <summary>The side each of <see cref="Factions"/> is on now, in the same order.</summary>
    public ReadOnlySpan<Side> Sides => _sidesNow ??= [.. Factions.Select(_sides.SideOf)];

    public int Perception => _acting?.Ratings.Perception ?? Ratings.Unrated;

    public int Stealth => _acting?.Ratings.Stealth ?? Ratings.Unrated;
}
