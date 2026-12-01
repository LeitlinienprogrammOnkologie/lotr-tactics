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
}
