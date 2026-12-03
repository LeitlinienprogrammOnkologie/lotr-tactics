namespace LotrTactics.Core.Characters;

/// <summary>
/// The ratings a company has as one (design §9): the best <paramref name="Perception"/>, <paramref name="Prowess"/> and
/// <paramref name="Leadership"/> among its members who act, each 0 where no one does, and the weakest
/// <paramref name="Stealth"/> among them, or among everyone in a company where no one acts.
/// </summary>
internal sealed record CompanyRatings(int Perception, int Prowess, int Leadership, int Stealth);

/// <summary>
/// What the members of a company who act (<see cref="StateRules.Acts"/>) are together, for as long as they are the same and
/// as they were: the factions they are in, in the scenario's faction order, and the company's ratings, worked out when
/// someone first asks.
/// </summary>
/// <param name="members">The company's members, those who don't act among them.</param>
/// <param name="ratingsOf">Works out the ratings of a company with these members.</param>
internal sealed class ActingCompany(
    IReadOnlyList<string> members, IReadOnlyList<string> factions, Func<IReadOnlyList<string>, CompanyRatings> ratingsOf)
{
    private CompanyRatings? _ratings;

    public IReadOnlyList<string> Members => members;

    public IReadOnlyList<string> Factions => factions;

    public CompanyRatings Ratings => _ratings ??= ratingsOf(members);
}
