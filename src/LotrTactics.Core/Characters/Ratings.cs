namespace LotrTactics.Core.Characters;

/// <summary>
/// A character's five mostly fixed measures of ability (design §5), each from <see cref="Lowest"/> to
/// <see cref="Highest"/>. Contests set one rating against another (design §9).
/// </summary>
/// <param name="Prowess">Fighting and duels.</param>
/// <param name="Stealth">Avoiding detection.</param>
/// <param name="Perception">Detecting others.</param>
/// <param name="Leadership">Army morale, battle bonuses and holding a company together.</param>
/// <param name="Persuasion">Swaying neutrals as an envoy.</param>
public sealed record Ratings(int Prowess, int Stealth, int Perception, int Leadership, int Persuasion)
{
    public const int Lowest = 1;

    public const int Highest = 10;

    /// <summary>The rating a character has where scenario data gives none.</summary>
    public const int Unrated = 5;

    /// <summary>Every rating at <see cref="Unrated"/>.</summary>
    public static Ratings Default { get; } = new(Unrated, Unrated, Unrated, Unrated, Unrated);
}
