using LotrTactics.Core.Characters;
using LotrTactics.Core.Factions;

namespace LotrTactics.Core.Runs;

/// <summary>
/// The ratings a company has as one (design §9): the best <paramref name="Perception"/>, <paramref name="Prowess"/> and
/// <paramref name="Leadership"/> among its members who act, each 0 where no one does, and the weakest
/// <paramref name="Stealth"/> among them, or among everyone in a company where no one acts.
/// </summary>
internal sealed record CompanyRatings(int Perception, int Prowess, int Leadership, int Stealth);

/// <summary>
/// What the members of a company who act (<see cref="StateRules.Acts"/>) are together, for as long as they are the same and
/// as they were (<see cref="CharacterStates.ActingIn"/>): the factions they are in, in the scenario's faction order, the
/// sides they are on, and the company's ratings, the last two worked out when someone first asks.
/// </summary>
/// <param name="members">The company's members, those who don't act among them.</param>
/// <param name="sidesAsOf">How many changes of a faction's side there had been (<see cref="FactionDispositions.Changes"/>).</param>
/// <param name="before">The same members in the same states before the last of those changes, if known, who had the same ratings.</param>
internal sealed class ActingCompany(IReadOnlyList<string> members, IReadOnlyList<string> factions, CharacterStates states, int sidesAsOf, ActingCompany? before)
{
    private CompanyRatings? _ratings = before?._ratings;
    private IReadOnlyList<Side>? _sides;

    public IReadOnlyList<string> Members => members;

    public IReadOnlyList<string> Factions => factions;

    public int SidesAsOf => sidesAsOf;

    /// <summary>The sides they are on, each once.</summary>
    public IReadOnlyList<Side> Sides => _sides ??= [.. members.Where(states.Acts).Select(states.SideOf).Distinct()];

    public CompanyRatings Ratings => _ratings ??= states.RatingsOf(members);
}
