using LotrTactics.Core.Armies;
using LotrTactics.Core.Characters;

namespace LotrTactics.Core.Incidents;

/// <summary>
/// What an incident does to the subject that meets it, from the light set of design §4.1. None of them names a
/// character: each acts on whoever meets the incident (ADR-0005), and none can change a character's state (ADR-0007).
/// </summary>
public abstract record IncidentEffect
{
    /// <summary>Whether the effect picks one member of the subject, whom the <c>{character}</c> slot then names.</summary>
    internal virtual bool PicksAMember => false;

    /// <summary>
    /// The only kind of subject the effect can act on, or null if it acts on either. On a subject of the other kind it does
    /// nothing.
    /// </summary>
    internal virtual SubjectKind? ActsOnlyOn => null;
}

/// <summary>Which members of a company an incident's effect acts on.</summary>
public enum IncidentMembers
{
    /// <summary>Every member who acts.</summary>
    All,

    /// <summary>One member who acts, drawn at random. Every such effect of one incident acts on the same member.</summary>
    One,
}

/// <summary>
/// Moves <paramref name="Pool"/> by <paramref name="By"/> for <paramref name="Who"/> of the company's members who act. An
/// incident never takes a pool below <see cref="Floor"/>, so it cannot by itself make anyone give up or be corrupted.
/// </summary>
public sealed record AdjustCompanyPool(Pool Pool, double By, IncidentMembers Who) : IncidentEffect
{
    /// <summary>The lowest an incident takes a pool. One already lower is not lowered further.</summary>
    public const double Floor = 1;

    internal override bool PicksAMember => Who == IncidentMembers.One;

    internal override SubjectKind? ActsOnlyOn => SubjectKind.Company;
}

/// <summary>
/// Moves an army's strength by <paramref name="StrengthBy"/>, a fraction of itself, and its morale by
/// <paramref name="MoraleBy"/>, an amount. An incident never takes strength below <see cref="LowestStrength"/> or morale
/// below the scenario's break threshold, so it can neither destroy nor break an army by itself.
/// </summary>
/// <param name="StrengthBy">From -<see cref="MostStrengthBy"/> to <see cref="MostStrengthBy"/>; 0 leaves strength be.</param>
/// <param name="MoraleBy">0 leaves morale be.</param>
public sealed record AdjustArmyBy(double StrengthBy, double MoraleBy) : IncidentEffect
{
    /// <summary>The largest fraction of its strength an incident moves an army's strength by, either way.</summary>
    public const double MostStrengthBy = 0.1;

    /// <summary>The lowest an incident takes an army's strength.</summary>
    public const int LowestStrength = 1;

    internal override SubjectKind? ActsOnlyOn => SubjectKind.Army;

    /// <summary>
    /// <paramref name="army"/> once moved: its strength by the fraction, rounded to the nearest whole number (halves away
    /// from 0), and its morale by the amount, up to the highest morale, and down to <paramref name="breakThreshold"/> at
    /// the least, though a morale already below it is not lowered further.
    /// </summary>
    internal Army Applied(Army army, double breakThreshold)
    {
        int strength = army.Strength + (int)Math.Round(army.Strength * StrengthBy, MidpointRounding.AwayFromZero);
        double morale = MoraleBy < 0
            ? Math.Min(army.Morale, Math.Max(army.Morale + MoraleBy, breakThreshold))
            : Math.Min(army.Morale + MoraleBy, Army.HighestMorale);
        return army with { Strength = Math.Max(LowestStrength, strength), Morale = morale };
    }
}
